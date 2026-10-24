using BlazorStorybook;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BlazorStorybook.Tests;

public sealed class StaticStoryRendererTests
{
    [Fact]
    public async Task RenderHtmlAsync_RendersComponentMarkup()
    {
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        var loggerFactory = services.GetRequiredService<ILoggerFactory>();
        var renderer = new StaticStoryRenderer(services, loggerFactory);
        var story = new Story("hello", "Hello", typeof(HelloComponent));

        var html = await renderer.RenderHtmlAsync(story);

        Assert.Contains("<p>hello</p>", html);
    }

    /// <summary>Trivial component that emits a single paragraph.</summary>
    public sealed class HelloComponent : ComponentBase
    {
        /// <inheritdoc />
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "hello");
            builder.CloseElement();
        }
    }
}
