using System.Reflection;
using System.Xml.Linq;
using FluentValidation;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NetArchTest.Rules;
using Shouldly;
using WorkPermit.Application;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Infrastructure;
using Xunit;

namespace WorkPermit.Architecture.Tests;

public sealed class ArchitectureTests
{
    private static readonly Assembly DomainAssembly = typeof(Entity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(WorkPermit.Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(WorkPermit.Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly WebAssembly = typeof(Program).Assembly;

    private static readonly string[] ForbiddenPackages =
    [
        "MassTransit",
        "MediatR",
        "AutoMapper",
        "Mapster",
        "Riok.Mapperly",
        "FluentAssertions"
    ];

    [Fact]
    public void Domain_ShouldNotDependOnAnyOtherLayerOrFramework()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "WorkPermit.Application",
                "WorkPermit.Infrastructure",
                "WorkPermit.Web",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "FluentValidation",
                "Serilog")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain layer must have zero external dependencies. Failing types: {FormatTypes(result.FailingTypes)}");
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrWeb()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "WorkPermit.Infrastructure",
                "WorkPermit.Web",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore.Identity")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Application layer must depend only on Domain. Failing types: {FormatTypes(result.FailingTypes)}");
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnWeb()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("WorkPermit.Web")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Infrastructure must not depend on Web. Failing types: {FormatTypes(result.FailingTypes)}");
    }

    [Fact]
    public void Solution_ShouldNeverReferenceForbiddenPackages()
    {
        var repoRoot = FindRepoRoot();
        var filesToInspect = Directory.GetFiles(repoRoot, "*.csproj", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(repoRoot, "Directory.Packages.props", SearchOption.TopDirectoryOnly))
            .ToArray();

        var violations = new List<string>();

        foreach (var file in filesToInspect)
        {
            var doc = XDocument.Load(file);
            var packageRefs = doc.Descendants()
                .Where(e => e.Name.LocalName is "PackageReference" or "PackageVersion")
                .Select(e => e.Attribute("Include")?.Value)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .ToArray();

            foreach (var pkg in packageRefs)
            {
                if (ForbiddenPackages.Any(f => pkg!.Equals(f, StringComparison.OrdinalIgnoreCase) ||
                                               pkg.StartsWith(f + ".", StringComparison.OrdinalIgnoreCase)))
                {
                    violations.Add($"{Path.GetRelativePath(repoRoot, file)} -> {pkg}");
                }
            }
        }

        violations.ShouldBeEmpty(
            $"Forbidden packages detected in solution:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void EveryCommandAndQuery_ShouldBeRecordWithProperSuffixAndNamespace()
    {
        var requests = GetApplicationRequestTypes();
        var violations = new List<string>();

        foreach (var type in requests)
        {
            var isCommand = ImplementsOpenGeneric(type, typeof(ICommand<>));
            var expectedSuffix = isCommand ? "Command" : "Query";

            if (!type.Name.EndsWith(expectedSuffix, StringComparison.Ordinal))
            {
                violations.Add($"{type.FullName}: expected suffix '{expectedSuffix}'.");
            }

            if (type.GetMethod("<Clone>$") is null)
            {
                violations.Add($"{type.FullName}: must be a record type.");
            }

            if (type.Namespace is null || !type.Namespace.StartsWith("WorkPermit.Application.Features.", StringComparison.Ordinal))
            {
                violations.Add($"{type.FullName}: must live under WorkPermit.Application.Features.* namespace.");
            }
        }

        violations.ShouldBeEmpty($"CQRS request convention violations:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void EveryCommandAndQuery_ShouldHaveExactlyOneSealedInternalHandler()
    {
        var requests = GetApplicationRequestTypes();
        var allTypes = ApplicationAssembly.GetTypes();
        var violations = new List<string>();

        foreach (var request in requests)
        {
            var isCommand = ImplementsOpenGeneric(request, typeof(ICommand<>));
            var handlerOpenInterface = isCommand ? typeof(ICommandHandler<,>) : typeof(IQueryHandler<,>);

            var handlers = allTypes
                .Where(t => t is { IsClass: true, IsAbstract: false } &&
                            t.GetInterfaces().Any(i =>
                                i.IsGenericType &&
                                i.GetGenericTypeDefinition() == handlerOpenInterface &&
                                i.GetGenericArguments()[0] == request))
                .ToArray();

            if (handlers.Length != 1)
            {
                violations.Add($"{request.FullName}: expected exactly 1 handler, found {handlers.Length}.");
                continue;
            }

            var handler = handlers[0];
            if (!handler.IsSealed)
            {
                violations.Add($"{handler.FullName}: handler must be sealed.");
            }

            if (!handler.IsNotPublic)
            {
                violations.Add($"{handler.FullName}: handler must be internal.");
            }

            if (!handler.Name.EndsWith("Handler", StringComparison.Ordinal))
            {
                violations.Add($"{handler.FullName}: handler must end with 'Handler'.");
            }
        }

        violations.ShouldBeEmpty($"Handler convention violations:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void EveryCommandAndParameterizedQuery_ShouldHaveExactlyOneValidator()
    {
        var requests = GetApplicationRequestTypes();
        var allTypes = ApplicationAssembly.GetTypes();
        var violations = new List<string>();

        foreach (var request in requests)
        {
            var isCommand = ImplementsOpenGeneric(request, typeof(ICommand<>));
            var publicProperties = request
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.Name != nameof(IAuthorizedRequest.RequiredPermission))
                .ToArray();

            if (!isCommand && publicProperties.Length == 0)
            {
                continue;
            }

            var expectedValidatorBase = typeof(AbstractValidator<>).MakeGenericType(request);
            var validators = allTypes
                .Where(t => t is { IsClass: true, IsAbstract: false } && expectedValidatorBase.IsAssignableFrom(t))
                .ToArray();

            if (validators.Length != 1)
            {
                violations.Add($"{request.FullName}: expected exactly 1 AbstractValidator<{request.Name}>, found {validators.Length}.");
                continue;
            }

            if (!validators[0].Name.EndsWith("Validator", StringComparison.Ordinal))
            {
                violations.Add($"{validators[0].FullName}: validator must end with 'Validator'.");
            }
        }

        violations.ShouldBeEmpty($"Validator convention violations:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void HandlerReturnTypes_ShouldNeverExposeDomainEntities()
    {
        var requests = GetApplicationRequestTypes();
        var violations = new List<string>();

        foreach (var request in requests)
        {
            var requestInterface = request.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>));
            var resultType = requestInterface.GetGenericArguments()[0];

            var visited = new HashSet<Type>();
            FindDomainEntities(resultType, visited, out var offendingEntity);
            if (offendingEntity is not null)
            {
                violations.Add($"{request.FullName} returns {resultType.Name} which exposes Domain entity {offendingEntity.FullName}.");
            }
        }

        violations.ShouldBeEmpty($"Domain entity leakage detected in handler return types:\n{string.Join("\n", violations)}");
    }

    [Fact]
    public void PageModels_ShouldNotDependOnEfCoreIdentityInfrastructureOrDomainEntities()
    {
        var pageModels = WebAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(PageModel).IsAssignableFrom(t))
            .ToArray();

        if (pageModels.Length == 0)
        {
            return;
        }

        var result = Types.InAssembly(WebAssembly)
            .That()
            .Inherit<PageModel>()
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore.Identity",
                "WorkPermit.Infrastructure",
                "WorkPermit.Domain.Entities")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"PageModels must only depend on IDispatcher and Application DTOs. Failing types: {FormatTypes(result.FailingTypes)}");
    }

    [Fact]
    public void QueryHandlers_ShouldNotDependOnWriteInterfaces()
    {
        var queryHandlers = ApplicationAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && ImplementsOpenGeneric(t, typeof(IQueryHandler<,>)))
            .ToArray();

        var violations = new List<string>();

        foreach (var handler in queryHandlers)
        {
            var ctorParams = handler.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType);

            foreach (var paramType in ctorParams)
            {
                if (paramType == typeof(IUnitOfWork) ||
                    paramType.Name.Contains("Write", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{handler.FullName} depends on write interface {paramType.FullName}.");
                }
            }
        }

        violations.ShouldBeEmpty($"Query handler write-dependency violations:\n{string.Join("\n", violations)}");
    }

    private static Type[] GetApplicationRequestTypes()
    {
        return ApplicationAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } &&
                        (ImplementsOpenGeneric(t, typeof(ICommand<>)) || ImplementsOpenGeneric(t, typeof(IQuery<>))))
            .ToArray();
    }

    private static bool ImplementsOpenGeneric(Type type, Type openGeneric)
    {
        return type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGeneric);
    }

    private static void FindDomainEntities(Type type, HashSet<Type> visited, out Type? offendingEntity)
    {
        offendingEntity = null;

        if (!visited.Add(type))
        {
            return;
        }

        if (typeof(Entity).IsAssignableFrom(type) && type != typeof(Entity))
        {
            offendingEntity = type;
            return;
        }

        if (type.IsPrimitive || type == typeof(string) || type == typeof(Guid) ||
            type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(decimal) ||
            type.IsEnum)
        {
            return;
        }

        if (type.IsArray && type.GetElementType() is { } elementType)
        {
            FindDomainEntities(elementType, visited, out offendingEntity);
            if (offendingEntity is not null)
            {
                return;
            }
        }

        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
            {
                FindDomainEntities(arg, visited, out offendingEntity);
                if (offendingEntity is not null)
                {
                    return;
                }
            }
        }

        if (type.Namespace?.StartsWith("WorkPermit.", StringComparison.Ordinal) == true)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                FindDomainEntities(prop.PropertyType, visited, out offendingEntity);
                if (offendingEntity is not null)
                {
                    return;
                }
            }
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "WorkPermit.slnx")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing WorkPermit.slnx.");
    }

    private static string FormatTypes(IEnumerable<IType>? types)
    {
        return types is null ? "(none)" : string.Join(", ", types.Select(t => t.FullName));
    }
}
