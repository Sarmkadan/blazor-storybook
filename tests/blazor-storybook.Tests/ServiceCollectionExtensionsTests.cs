using BlazorStorybook;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BlazorStorybook.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBlazorStorybook_ResolvesIStoryCatalog_AsSameInstanceAsStoryCatalog()
    {
        using ServiceProvider provider = new ServiceCollection()
            .AddBlazorStorybook()
            .BuildServiceProvider();

        IStoryCatalog catalog = provider.GetRequiredService<IStoryCatalog>();
        StoryCatalog concrete = provider.GetRequiredService<StoryCatalog>();

        Assert.Same(concrete, catalog);
        Assert.Same(catalog, provider.GetRequiredService<IStoryCatalog>());
    }

    [Fact]
    public void AddBlazorStorybook_AppliesConfigureDelegate()
    {
        using ServiceProvider provider = new ServiceCollection()
            .AddBlazorStorybook(options => options.BasePath = "/ui")
            .BuildServiceProvider();

        StorybookOptions options = provider.GetRequiredService<StorybookOptions>();

        Assert.Equal("/ui", options.BasePath);
        Assert.Equal("/ui", provider.GetRequiredService<IOptions<StorybookOptions>>().Value.BasePath);
    }

    [Fact]
    public void AddBlazorStorybook_CalledTwice_DoesNotDuplicateIStoryCatalogRegistration()
    {
        var services = new ServiceCollection();

        services.AddBlazorStorybook();
        services.AddBlazorStorybook();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IStoryCatalog));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(StoryCatalog));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(StorybookOptions));

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Same(provider.GetRequiredService<StoryCatalog>(), provider.GetRequiredService<IStoryCatalog>());
    }

    [Fact]
    public void AddBlazorStorybook_ReturnsSameServiceCollection()
    {
        var services = new ServiceCollection();

        IServiceCollection result = services.AddBlazorStorybook();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBlazorStorybook_NullServices_Throws()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBlazorStorybook());
    }
}
