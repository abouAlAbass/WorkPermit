using Shouldly;
using WorkPermit.Domain.Common;
using Xunit;

namespace WorkPermit.Domain.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldHaveNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Failure_WithTypedError_ShouldExposeErrorDetails()
    {
        var error = Error.Conflict("User.DuplicateEmail", "Email already exists.");
        var result = Result.Failure<Guid>(error);

        result.IsFailure.ShouldBeTrue();
        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe(ErrorCode.Conflict);
        result.Error.ErrorKey.ShouldBe("User.DuplicateEmail");
        Should.Throw<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Entity_ShouldGenerateVersion7GuidByDefault()
    {
        var entity = new TestEntity();

        entity.Id.ShouldNotBe(Guid.Empty);
        entity.Id.Version.ShouldBe(7);
    }

    private sealed class TestEntity : SoftDeletableEntity;
}
