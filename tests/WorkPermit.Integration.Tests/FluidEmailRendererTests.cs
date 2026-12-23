using Shouldly;
using WorkPermit.Infrastructure.Email;
using Xunit;

namespace WorkPermit.Integration.Tests;

public sealed class FluidEmailRendererTests
{
    [Fact]
    public void Render_EscapesHtmlAndRejectsDisallowedVariables()
    {
        var renderer = new FluidEmailRenderer();

        var okResult = renderer.Render(
            "Hello {{ name }}",
            "<p>Hello {{ name }}</p>",
            "Hello {{ name }}",
            ["name"],
            new Dictionary<string, string> { ["name"] = "<script>alert(1)</script>" });

        okResult.IsSuccess.ShouldBeTrue();
        okResult.Value.HtmlBody.ShouldNotContain("<script>");
        okResult.Value.HtmlBody.ShouldContain("&lt;script&gt;");

        var badResult = renderer.Render(
            "Hello {{ name }}",
            "<p>{{ name }}</p>",
            "{{ name }}",
            ["name"],
            new Dictionary<string, string> { ["evil"] = "nope" });

        badResult.IsFailure.ShouldBeTrue();
    }
}
