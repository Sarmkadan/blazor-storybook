using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace BlazorStorybook;

/// <summary>
/// Extension methods for registering the storybook services with an <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="StorybookOptions"/>, <see cref="StoryCatalog"/> and <see cref="IStoryCatalog"/> as singletons.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <paramref name="configure"/> is applied through the options pattern, so <see cref="StorybookOptions"/> can also be
    /// resolved directly and is the same values as <c>IOptions&lt;StorybookOptions&gt;.Value</c>.
    /// </para>
    /// <para>
    /// Registrations use <c>TryAdd</c>, so calling this method more than once does not duplicate services.
    /// Each call still appends its <paramref name="configure"/> delegate to the options, in call order.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to register the storybook services with.</param>
    /// <param name="configure">An optional delegate that configures <see cref="StorybookOptions"/>.</param>
    /// <returns>The same <paramref name="services"/> instance, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddBlazorStorybook(this IServiceCollection services, Action<StorybookOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        OptionsBuilder<StorybookOptions> optionsBuilder = services.AddOptions<StorybookOptions>();

        if (configure is not null)
        {
            optionsBuilder.Configure(configure);
        }

        services.TryAddSingleton<StorybookOptions>(sp => sp.GetRequiredService<IOptions<StorybookOptions>>().Value);
        services.TryAddSingleton<StoryCatalog>();
        services.TryAddSingleton<IStoryCatalog>(sp => sp.GetRequiredService<StoryCatalog>());

        return services;
    }
}
