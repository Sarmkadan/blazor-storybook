using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BlazorStorybook;

/// <summary>
/// Renders stories to static HTML with <see cref="HtmlRenderer"/>, without a browser.
/// </summary>
/// <remarks>
/// <para>
/// Each call renders inside its own DI scope, which is disposed when the call completes, so scoped services are not shared between renders.
/// The component is rendered on the renderer's dispatcher, as the Blazor renderer requires.
/// </para>
/// <para>
/// This renderer cannot capture screenshots: <see cref="CaptureScreenshotAsync"/> throws
/// <see cref="NotSupportedException"/>. Use a browser-backed <see cref="IStoryRenderer"/> for visual regression.
/// </para>
/// </remarks>
public sealed class StaticStoryRenderer : IStoryRenderer
{
    private readonly IServiceProvider _services;
    private readonly ILoggerFactory _loggerFactory;

    /// <summary>
    /// Initializes a new <see cref="StaticStoryRenderer"/>.
    /// </summary>
    /// <param name="services">The service provider used to resolve components and their dependencies.</param>
    /// <param name="loggerFactory">The logger factory passed to each <see cref="HtmlRenderer"/>.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public StaticStoryRenderer(IServiceProvider services, ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        _services = services;
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="story"/> is <see langword="null"/>.</exception>
    public async Task<string> RenderHtmlAsync(IStory story, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(story);
        cancellationToken.ThrowIfCancellationRequested();

        if (!typeof(IComponent).IsAssignableFrom(story.ComponentType))
        {
            throw new ArgumentException($"Story '{story.Id}' has component type '{story.ComponentType.FullName}', which does not implement IComponent.", nameof(story));
        }

        var parameters = new Dictionary<string, object?>(story.Parameters, StringComparer.Ordinal);

        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        await using var renderer = new HtmlRenderer(scope.ServiceProvider, _loggerFactory);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync(story.ComponentType, ParameterView.FromDictionary(parameters));
            return root.ToHtmlString();
        }).WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="story"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">Always thrown: screenshots need a browser-backed renderer.</exception>
    public Task<byte[]> CaptureScreenshotAsync(IStory story, Viewport viewport, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(story);

        throw new NotSupportedException("Screenshot capture requires a browser-backed IStoryRenderer.");
    }
}
