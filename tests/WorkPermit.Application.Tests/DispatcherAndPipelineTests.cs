using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using WorkPermit.Application.Common.Behaviors;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using Xunit;

namespace WorkPermit.Application.Tests;

public sealed class DispatcherAndPipelineTests
{
    [Fact]
    public async Task SendAsync_TransactionalCommand_Success_CommitsTransaction()
    {
        var (sp, uow, tx, _, _) = BuildServices(isAuthenticated: true, permissions: ["Test.Run"]);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.SendAsync(new SampleCommand("valid"), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("ok:valid");
        await uow.Received(1).ExecuteAsync(
            Arg.Any<Func<CancellationToken, Task<Result<string>>>>(),
            Arg.Any<CancellationToken>());
        await uow.Received(1).BeginTransactionAsync(Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await tx.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        await tx.DidNotReceive().RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_TransactionalCommand_Failure_RollsBackTransaction()
    {
        var (sp, uow, tx, _, _) = BuildServices(isAuthenticated: true, permissions: ["Test.Run"]);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.SendAsync(new SampleCommand("fail"), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Conflict);
        await uow.Received(1).BeginTransactionAsync(Arg.Any<CancellationToken>());
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await tx.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await tx.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_TransactionalCommand_Exception_RollsBackAndPreservesExceptionType()
    {
        var (sp, uow, tx, _, _) = BuildServices(isAuthenticated: true, permissions: ["Test.Run"]);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var ex = await Should.ThrowAsync<InvalidOperationException>(
            () => dispatcher.SendAsync(new SampleCommand("throw"), CancellationToken.None));

        ex.Message.ShouldBe("Unexpected failure");
        await tx.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await tx.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_TransactionalCommand_ExceptionWithRollbackFailure_PreservesOriginalException()
    {
        var (sp, _, tx, _, _) = BuildServices(isAuthenticated: true, permissions: ["Test.Run"]);
        tx.RollbackAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException(new TimeoutException("Connection lost during rollback")));
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var ex = await Should.ThrowAsync<InvalidOperationException>(
            () => dispatcher.SendAsync(new SampleCommand("throw"), CancellationToken.None));

        ex.Message.ShouldBe("Unexpected failure");
        await tx.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await tx.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_NonTransactionalCommand_DoesNotOpenTransaction()
    {
        var (sp, uow, _, _, _) = BuildServices(isAuthenticated: true, permissions: []);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.SendAsync(new NonTxCommand("ping"), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        await uow.DidNotReceive().ExecuteAsync(
            Arg.Any<Func<CancellationToken, Task<Result>>>(),
            Arg.Any<CancellationToken>());
        await uow.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_UnauthorizedUser_ReturnsForbiddenWithoutRunningTransaction()
    {
        var (sp, uow, _, _, _) = BuildServices(isAuthenticated: true, permissions: []);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.SendAsync(new SampleCommand("valid"), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Forbidden);
        await uow.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendAsync_InvalidCommand_ReturnsValidationErrorWithoutRunningTransaction()
    {
        var (sp, uow, _, _, _) = BuildServices(isAuthenticated: true, permissions: ["Test.Run"]);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.SendAsync(new SampleCommand(string.Empty), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Validation);
        result.Error.ValidationErrors.ShouldNotBeNull();
        result.Error.ValidationErrors.ShouldContain(e => e.Field == nameof(SampleCommand.Name));
        await uow.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task QueryAsync_DoesNotOpenTransaction()
    {
        var (sp, uow, _, _, _) = BuildServices(isAuthenticated: true, permissions: []);
        var dispatcher = sp.GetRequiredService<IDispatcher>();

        var result = await dispatcher.QueryAsync(new SampleQuery("hello"), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("echo:hello");
        await uow.DidNotReceive().BeginTransactionAsync(Arg.Any<CancellationToken>());
    }

    private static (ServiceProvider Sp, IUnitOfWork Uow, ITransactionScope Tx, ICurrentUserService User, ICorrelationContext Corr)
        BuildServices(bool isAuthenticated, string[] permissions)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var tx = Substitute.For<ITransactionScope>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.ExecuteAsync(
                Arg.Any<Func<CancellationToken, Task<Result<string>>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<Result<string>>>>()(ci.Arg<CancellationToken>()));
        uow.ExecuteAsync(
                Arg.Any<Func<CancellationToken, Task<Result>>>(),
                Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<Result>>>()(ci.Arg<CancellationToken>()));
        uow.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(tx);

        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(isAuthenticated);
        currentUser.UserId.Returns(isAuthenticated ? Guid.CreateVersion7() : null);
        currentUser.Permissions.Returns(permissions);
        currentUser.HasPermission(Arg.Any<string>()).Returns(ci => permissions.Contains(ci.Arg<string>()));

        var correlation = Substitute.For<ICorrelationContext>();
        correlation.CorrelationId.Returns("corr-123");

        services.AddSingleton(uow);
        services.AddSingleton(currentUser);
        services.AddSingleton(correlation);

        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<ICommandHandler<SampleCommand, Result<string>>, SampleCommandHandler>();
        services.AddScoped<IValidator<SampleCommand>, SampleCommandValidator>();
        services.AddScoped<ICommandHandler<NonTxCommand, Result>, NonTxCommandHandler>();
        services.AddScoped<IValidator<NonTxCommand>, NonTxCommandValidator>();
        services.AddScoped<IQueryHandler<SampleQuery, Result<string>>, SampleQueryHandler>();
        services.AddScoped<IValidator<SampleQuery>, SampleQueryValidator>();

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ExceptionHandlingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        return (services.BuildServiceProvider(), uow, tx, currentUser, correlation);
    }

    public sealed record SampleCommand(string Name) : ICommand<Result<string>>, IAuthorizedRequest
    {
        public string RequiredPermission => "Test.Run";
    }

    private sealed class SampleCommandValidator : AbstractValidator<SampleCommand>
    {
        public SampleCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }

    private sealed class SampleCommandHandler : ICommandHandler<SampleCommand, Result<string>>
    {
        public Task<Result<string>> HandleAsync(SampleCommand command, CancellationToken cancellationToken)
        {
            if (command.Name == "fail")
            {
                return Task.FromResult(Result.Failure<string>(Error.Conflict("Sample.Fail", "Conflict occurred.")));
            }

            if (command.Name == "throw")
            {
                throw new InvalidOperationException("Unexpected failure");
            }

            return Task.FromResult(Result.Success($"ok:{command.Name}"));
        }
    }

    public sealed record NonTxCommand(string Payload) : ICommand<Result>, INonTransactionalCommand;

    private sealed class NonTxCommandValidator : AbstractValidator<NonTxCommand>
    {
        public NonTxCommandValidator() => RuleFor(x => x.Payload).NotEmpty();
    }

    private sealed class NonTxCommandHandler : ICommandHandler<NonTxCommand, Result>
    {
        public Task<Result> HandleAsync(NonTxCommand command, CancellationToken cancellationToken)
            => Task.FromResult(Result.Success());
    }

    public sealed record SampleQuery(string Term) : IQuery<Result<string>>;

    private sealed class SampleQueryValidator : AbstractValidator<SampleQuery>
    {
        public SampleQueryValidator() => RuleFor(x => x.Term).NotEmpty();
    }

    private sealed class SampleQueryHandler : IQueryHandler<SampleQuery, Result<string>>
    {
        public Task<Result<string>> HandleAsync(SampleQuery query, CancellationToken cancellationToken)
            => Task.FromResult(Result.Success($"echo:{query.Term}"));
    }
}
