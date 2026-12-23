namespace WorkPermit.Application.Common.Interfaces;

public interface IActiveDirectoryAuthenticator
{
    Task<ActiveDirectoryUserDto?> AuthenticateAsync(
        string userNameOrEmail,
        string password,
        CancellationToken cancellationToken);
}

public sealed record ActiveDirectoryUserDto(
    string ExternalSubjectId,
    string UserName,
    string Email,
    string FirstName,
    string LastName,
    string DisplayName,
    IReadOnlyList<string> MappedRoles);
