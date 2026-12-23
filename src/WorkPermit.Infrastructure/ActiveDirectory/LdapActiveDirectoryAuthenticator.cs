using System.DirectoryServices.Protocols;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Infrastructure.Options;

namespace WorkPermit.Infrastructure.ActiveDirectory;

public sealed class LdapActiveDirectoryAuthenticator(
    IOptions<ActiveDirectoryOptions> options,
    ILogger<LdapActiveDirectoryAuthenticator> logger) : IActiveDirectoryAuthenticator
{
    public Task<ActiveDirectoryUserDto?> AuthenticateAsync(
        string userNameOrEmail,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.BaseDn))
        {
            return Task.FromResult<ActiveDirectoryUserDto?>(null);
        }

        return Task.Run(() => AuthenticateCore(userNameOrEmail.Trim(), password, settings), cancellationToken);
    }

    private ActiveDirectoryUserDto? AuthenticateCore(
        string userNameOrEmail,
        string password,
        ActiveDirectoryOptions settings)
    {
        try
        {
            var identifier = new LdapDirectoryIdentifier(settings.Host, settings.Port, fullyQualifiedDnsHostName: true, connectionless: false);
            var bindUser = userNameOrEmail.Contains('@', StringComparison.Ordinal) || string.IsNullOrWhiteSpace(settings.Domain)
                ? userNameOrEmail
                : $"{userNameOrEmail}@{settings.Domain}";

            using var connection = new LdapConnection(identifier, new NetworkCredential(bindUser, password), AuthType.Basic);
            connection.SessionOptions.ProtocolVersion = 3;
            connection.SessionOptions.SecureSocketLayer = settings.UseSsl;
            connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
            connection.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);

            connection.Bind();

            var escaped = EscapeLdapFilterValue(userNameOrEmail);
            var filter = $"(&(objectClass=user)(|(userPrincipalName={escaped})(sAMAccountName={escaped})(mail={escaped})))";
            var attributes = new[] { "objectGUID", "sAMAccountName", "mail", "userPrincipalName", "givenName", "sn", "displayName", "memberOf" };

            var searchRequest = new SearchRequest(settings.BaseDn, filter, SearchScope.Subtree, attributes);
            var response = (SearchResponse)connection.SendRequest(searchRequest);
            if (response.Entries.Count == 0)
            {
                return null;
            }

            var entry = response.Entries[0];
            var subjectId = ExtractGuid(entry) ?? entry.DistinguishedName;
            var samAccount = GetStringAttribute(entry, "sAMAccountName") ?? userNameOrEmail;
            var email = GetStringAttribute(entry, "mail") ?? GetStringAttribute(entry, "userPrincipalName") ?? bindUser;
            var firstName = GetStringAttribute(entry, "givenName") ?? samAccount;
            var lastName = GetStringAttribute(entry, "sn") ?? string.Empty;
            var displayName = GetStringAttribute(entry, "displayName") ?? $"{firstName} {lastName}".Trim();

            var groups = GetMultiStringAttribute(entry, "memberOf");
            var mappedRoles = MapGroupsToRoles(groups, settings.GroupRoleMappings, settings.DefaultRole);

            return new ActiveDirectoryUserDto(
                subjectId,
                samAccount,
                email,
                firstName,
                lastName,
                displayName,
                mappedRoles);
        }
        catch (LdapException ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("LDAPS authentication failed for '{User}': {ErrorCode}", userNameOrEmail, ex.ErrorCode);
            }
            return null;
        }
    }

    public static string EscapeLdapFilterValue(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            switch (ch)
            {
                case '\\': sb.Append("\\5c"); break;
                case '*': sb.Append("\\2a"); break;
                case '(': sb.Append("\\28"); break;
                case ')': sb.Append("\\29"); break;
                case '\0': sb.Append("\\00"); break;
                default: sb.Append(ch); break;
            }
        }

        return sb.ToString();
    }

    public static IReadOnlyList<string> MapGroupsToRoles(
        IEnumerable<string> memberOfDns,
        IReadOnlyDictionary<string, string> mappings,
        string defaultRole)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var dn in memberOfDns)
        {
            if (mappings.TryGetValue(dn, out var mappedRole))
            {
                roles.Add(mappedRole);
                continue;
            }

            var cn = ExtractCommonName(dn);
            if (!string.IsNullOrWhiteSpace(cn) && mappings.TryGetValue(cn, out var cnRole))
            {
                roles.Add(cnRole);
            }
        }

        if (roles.Count == 0 && !string.IsNullOrWhiteSpace(defaultRole))
        {
            roles.Add(defaultRole);
        }

        return roles.OrderBy(r => r, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string? ExtractCommonName(string dn)
    {
        if (!dn.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var commaIndex = dn.IndexOf(',', StringComparison.Ordinal);
        return commaIndex > 3 ? dn[3..commaIndex] : dn[3..];
    }

    private static string? ExtractGuid(SearchResultEntry entry)
    {
        if (!entry.Attributes.Contains("objectGUID"))
        {
            return null;
        }

        var bytes = entry.Attributes["objectGUID"][0] as byte[];
        return bytes is { Length: 16 } ? new Guid(bytes).ToString("D") : null;
    }

    private static string? GetStringAttribute(SearchResultEntry entry, string name)
    {
        return entry.Attributes.Contains(name) && entry.Attributes[name].Count > 0
            ? entry.Attributes[name][0]?.ToString()
            : null;
    }

    private static string[] GetMultiStringAttribute(SearchResultEntry entry, string name)
    {
        if (!entry.Attributes.Contains(name))
        {
            return [];
        }

        var attr = entry.Attributes[name];
        var result = new List<string>(attr.Count);
        for (var i = 0; i < attr.Count; i++)
        {
            if (attr[i]?.ToString() is { Length: > 0 } val)
            {
                result.Add(val);
            }
        }

        return [.. result];
    }
}
