using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;
using WorkPermit.Infrastructure.Identity;
using WorkPermit.Infrastructure.Options;

namespace WorkPermit.Infrastructure.Persistence.Seeding;

public sealed class DatabaseSeeder(
    ApplicationDbContext dbContext,
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<AuthenticationOptions> authOptions,
    IDateTimeProvider dateTimeProvider,
    ILogger<DatabaseSeeder> logger)
{
    public const string AdministratorRoleName = "Administrator";
    public const string StandardUserRoleName = "User";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedOrganizationSettingsAsync(cancellationToken);
        await SeedRolesAndPermissionsAsync(cancellationToken);
        await SeedEmailTemplatesAsync(cancellationToken);
        await SeedInitialAdminAsync(cancellationToken);
    }

    private async Task SeedOrganizationSettingsAsync(CancellationToken cancellationToken)
    {
        var exists = await dbContext.OrganizationSettings
            .AnyAsync(s => s.Id == OrganizationSettings.SingletonId, cancellationToken);

        if (!exists)
        {
            dbContext.OrganizationSettings.Add(OrganizationSettings.CreateDefault(dateTimeProvider.UtcNow));
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedRolesAndPermissionsAsync(CancellationToken cancellationToken)
    {
        var adminRole = await EnsureRoleAsync(
            AdministratorRoleName,
            "Full system administration role.",
            isSystemRole: true);

        await EnsureRoleAsync(
            StandardUserRoleName,
            "Standard authenticated user role.",
            isSystemRole: true);

        var existingPermissions = await dbContext.RolePermissions
            .Where(rp => rp.RoleId == adminRole.Id)
            .Select(rp => rp.PermissionCode)
            .ToHashSetAsync(StringComparer.Ordinal, cancellationToken);

        var missingPermissions = Permissions.All
            .Select(p => p.Code)
            .Where(code => !existingPermissions.Contains(code))
            .ToArray();

        if (missingPermissions.Length > 0)
        {
            foreach (var code in missingPermissions)
            {
                dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.Id,
                    PermissionCode = code
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<ApplicationRole> EnsureRoleAsync(string name, string description, bool isSystemRole)
    {
        var role = await roleManager.FindByNameAsync(name);
        if (role is not null)
        {
            return role;
        }

        role = new ApplicationRole(name)
        {
            Description = description,
            IsSystemRole = isSystemRole
        };

        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed role '{name}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        return role;
    }

    private async Task SeedEmailTemplatesAsync(CancellationToken cancellationToken)
    {
        var defaults = new[]
        {
            EmailTemplate.Create(
                code: "user-invitation",
                language: "fr",
                name: "Invitation utilisateur",
                subjectTemplate: "Invitation à rejoindre {{ app_name }}",
                htmlBodyTemplate: "<p>Bonjour {{ display_name }},</p><p>Un compte a été créé pour vous sur {{ app_name }}.</p><p>Cliquez sur le lien suivant pour définir votre mot de passe (lien valable {{ expiry_minutes }} minutes) :</p><p><a href=\"{{ action_url }}\">Activer mon compte</a></p>",
                textBodyTemplate: "Bonjour {{ display_name }},\n\nUn compte a été créé pour vous sur {{ app_name }}.\nLien d'activation (valable {{ expiry_minutes }} minutes) : {{ action_url }}",
                allowedVariablesJson: "[\"app_name\",\"display_name\",\"action_url\",\"expiry_minutes\"]",
                containsSensitiveContent: true,
                isSystem: true),
            EmailTemplate.Create(
                code: "password-reset",
                language: "fr",
                name: "Réinitialisation de mot de passe",
                subjectTemplate: "Réinitialisation de votre mot de passe {{ app_name }}",
                htmlBodyTemplate: "<p>Bonjour {{ display_name }},</p><p>Vous avez demandé la réinitialisation de votre mot de passe.</p><p>Utilisez ce lien à usage unique (valable {{ expiry_minutes }} minutes) :</p><p><a href=\"{{ action_url }}\">Réinitialiser mon mot de passe</a></p><p>Si vous n'êtes pas à l'origine de cette demande, ignorez cet e-mail.</p>",
                textBodyTemplate: "Bonjour {{ display_name }},\n\nUtilisez ce lien à usage unique (valable {{ expiry_minutes }} minutes) : {{ action_url }}",
                allowedVariablesJson: "[\"app_name\",\"display_name\",\"action_url\",\"expiry_minutes\"]",
                containsSensitiveContent: true,
                isSystem: true),
            EmailTemplate.Create(
                code: "password-changed",
                language: "fr",
                name: "Mot de passe modifié",
                subjectTemplate: "Votre mot de passe {{ app_name }} a été modifié",
                htmlBodyTemplate: "<p>Bonjour {{ display_name }},</p><p>Votre mot de passe a été modifié le {{ changed_at }}.</p><p>Si vous n'êtes pas à l'origine de cette modification, contactez immédiatement un administrateur.</p>",
                textBodyTemplate: "Bonjour {{ display_name }},\n\nVotre mot de passe a été modifié le {{ changed_at }}.",
                allowedVariablesJson: "[\"app_name\",\"display_name\",\"changed_at\"]",
                containsSensitiveContent: false,
                isSystem: true),
            EmailTemplate.Create(
                code: "account-locked",
                language: "fr",
                name: "Compte temporairement verrouillé",
                subjectTemplate: "Alerte de sécurité : compte verrouillé sur {{ app_name }}",
                htmlBodyTemplate: "<p>Bonjour {{ display_name }},</p><p>Votre compte a été temporairement verrouillé après plusieurs tentatives de connexion infructueuses. Il sera déverrouillé automatiquement après {{ lockout_minutes }} minutes ou par un administrateur.</p>",
                textBodyTemplate: "Bonjour {{ display_name }},\n\nVotre compte a été temporairement verrouillé pour {{ lockout_minutes }} minutes suite à plusieurs échecs de connexion.",
                allowedVariablesJson: "[\"app_name\",\"display_name\",\"lockout_minutes\"]",
                containsSensitiveContent: false,
                isSystem: true)
        };

        var existingCodes = await dbContext.EmailTemplates
            .AsNoTracking()
            .Select(t => t.Code + "|" + t.Language)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var added = false;
        foreach (var template in defaults)
        {
            if (!existingCodes.Contains(template.Code + "|" + template.Language))
            {
                dbContext.EmailTemplates.Add(template);
                added = true;
            }
        }

        if (added)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedInitialAdminAsync(CancellationToken cancellationToken)
    {
        var seed = authOptions.Value.SeedAdmin;
        if (!seed.Enabled || string.IsNullOrWhiteSpace(seed.Email) || string.IsNullOrWhiteSpace(seed.Password))
        {
            return;
        }

        var existing = await userManager.FindByEmailAsync(seed.Email);
        if (existing is not null)
        {
            return;
        }

        var adminUser = new ApplicationUser
        {
            UserName = seed.Email,
            Email = seed.Email,
            EmailConfirmed = true,
            FirstName = seed.FirstName,
            LastName = seed.LastName,
            DisplayName = $"{seed.FirstName} {seed.LastName}".Trim(),
            IsActive = true,
            AuthenticationSource = AuthenticationSource.Local,
            MustChangePassword = true,
            CreatedAtUtc = dateTimeProvider.UtcNow
        };

        var createResult = await userManager.CreateAsync(adminUser, seed.Password);
        if (!createResult.Succeeded)
        {
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(
                    "Failed to create initial administrator user: {Errors}",
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
            return;
        }

        await userManager.AddToRoleAsync(adminUser, AdministratorRoleName);
    }
}
