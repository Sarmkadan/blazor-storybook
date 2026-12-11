using BlazorStorybook;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BlazorStorybook.Tests;

public sealed class StaticStoryRendererTests
{
    private const string GuidPattern = @"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}";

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

    [Fact]
    public async Task RenderHtmlAsync_ScopedService_WorksWithScopeValidation()
    {
        using var services = BuildServices(validateScopes: true);
        var renderer = CreateRenderer(services);
        var story = new Story("state", "State", typeof(StateComponent));

        var html = await renderer.RenderHtmlAsync(story);

        Assert.Matches(GuidPattern, html);
    }

    [Fact]
    public async Task RenderHtmlAsync_EachRenderGetsFreshScopedInstance()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("state", "State", typeof(StateComponent));
        var log = services.GetRequiredService<StateLog>();

        var first = await renderer.RenderHtmlAsync(story);
        var second = await renderer.RenderHtmlAsync(story);

        Assert.Equal(2, log.Instances.Count);
        Assert.NotEqual(log.Instances[0].Id, log.Instances[1].Id);
        Assert.Contains(log.Instances[0].Id.ToString(), first);
        Assert.Contains(log.Instances[1].Id.ToString(), second);
    }

    [Fact]
    public async Task RenderHtmlAsync_DisposesScopedServicesAfterRender()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("state", "State", typeof(StateComponent));
        var log = services.GetRequiredService<StateLog>();

        await renderer.RenderHtmlAsync(story);
        await renderer.RenderHtmlAsync(story);

        Assert.Equal(2, log.Instances.Count);
        Assert.All(log.Instances, instance => Assert.True(instance.Disposed));
    }

    [Fact]
    public async Task RenderHtmlAsync_PassesParameters()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("greeting", "Greeting", typeof(GreetingComponent), new Dictionary<string, object?> { ["Name"] = "Ann" });

        var html = await renderer.RenderHtmlAsync(story);

        Assert.Contains("<p>Hi Ann</p>", html);
    }

    [Fact]
    public async Task RenderHtmlAsync_EncodesParameterValues()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("greeting", "Greeting", typeof(GreetingComponent), new Dictionary<string, object?> { ["Name"] = "<b>" });

        var html = await renderer.RenderHtmlAsync(story);

        Assert.Contains("&lt;b&gt;", html);
    }

    [Fact]
    public async Task RenderHtmlAsync_NonComponentType_ThrowsArgumentExceptionNamingStory()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("x/y", "Broken", typeof(object));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => renderer.RenderHtmlAsync(story));

        Assert.Contains("x/y", ex.Message);
    }

    [Fact]
    public async Task RenderHtmlAsync_NullStory_Throws()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);

        await Assert.ThrowsAsync<ArgumentNullException>(() => renderer.RenderHtmlAsync(null!));
    }

    [Fact]
    public async Task RenderHtmlAsync_CancelledToken_Throws()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("hello", "Hello", typeof(HelloComponent));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => renderer.RenderHtmlAsync(story, cts.Token));
    }

    [Fact]
    public async Task CaptureScreenshotAsync_ThrowsNotSupported()
    {
        using var services = BuildServices();
        var renderer = CreateRenderer(services);
        var story = new Story("hello", "Hello", typeof(HelloComponent));

        await Assert.ThrowsAsync<NotSupportedException>(() => renderer.CaptureScreenshotAsync(story, Viewport.Desktop));
    }

    [Fact]
    public void Ctor_NullArguments_Throw()
    {
        using var services = BuildServices();

        Assert.Throws<ArgumentNullException>(() => new StaticStoryRenderer(null!, NullLoggerFactory.Instance));
        Assert.Throws<ArgumentNullException>(() => new StaticStoryRenderer(services, null!));
    }

    private static ServiceProvider BuildServices(bool validateScopes = false) =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<StateLog>()
            .AddScoped<ScopedState>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = validateScopes });

    private static StaticStoryRenderer CreateRenderer(IServiceProvider services) =>
        new(services, services.GetRequiredService<ILoggerFactory>());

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

    /// <summary>Records every <see cref="ScopedState"/> created, so tests can inspect them after rendering.</summary>
    public sealed class StateLog
    {
        /// <summary>All instances created so far, in creation order.</summary>
        public List<ScopedState> Instances { get; } = new();
    }

    /// <summary>Scoped service that registers itself with <see cref="StateLog"/> on creation.</summary>
    public sealed class ScopedState : IDisposable
    {
        /// <summary>Creates the state and records it in <paramref name="log"/>.</summary>
        public ScopedState(StateLog log)
        {
            log.Instances.Add(this);
        }

        /// <summary>Identifies this instance in rendered output.</summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary>True once the owning scope has disposed this instance.</summary>
        public bool Disposed { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Disposed = true;
    }

    /// <summary>Renders the id of an injected scoped <see cref="ScopedState"/>.</summary>
    public sealed class StateComponent : ComponentBase
    {
        [Inject]
        public ScopedState State { get; set; } = default!;

        /// <inheritdoc />
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, State.Id);
            builder.CloseElement();
        }
    }

    /// <summary>Renders a greeting for <see cref="Name"/>.</summary>
    public sealed class GreetingComponent : ComponentBase
    {
        [Parameter]
        public string? Name { get; set; }

        /// <inheritdoc />
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "p");
            builder.AddContent(1, "Hi ");
            builder.AddContent(2, Name);
            builder.CloseElement();
        }
    }
}
