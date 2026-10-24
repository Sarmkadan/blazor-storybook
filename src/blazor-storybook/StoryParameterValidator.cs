using System.Reflection;

namespace BlazorStorybook;

/// <summary>
/// A problem found in one parameter of a story, relative to the story's component type.
/// </summary>
/// <param name="StoryId">Identifier of the story the parameter belongs to.</param>
/// <param name="ParameterName">Name of the offending parameter (the key in <see cref="IStory.Parameters"/>).</param>
/// <param name="Message">Human-readable description of the problem.</param>
public sealed record StoryParameterIssue(string StoryId, string ParameterName, string Message);

/// <summary>
/// Checks that every entry in a story's <see cref="IStory.Parameters"/> maps onto a public, settable
/// instance property of <see cref="IStory.ComponentType"/> and carries a compatible value.
/// </summary>
/// <remarks>
/// The check is purely reflection-based and does not depend on any Blazor package. For each parameter it reports:
/// <list type="bullet">
/// <item><description>no public settable instance property with that name (ordinal, case-sensitive comparison);</description></item>
/// <item><description>a <see langword="null"/> value for a non-nullable value-type property;</description></item>
/// <item><description>a non-<see langword="null"/> value that is not an instance of the property type.</description></item>
/// </list>
/// For <see cref="Nullable{T}"/> properties the check uses <c>T</c>, and <see langword="null"/> is accepted.
/// </remarks>
public static class StoryParameterValidator
{
    /// <summary>
    /// Validates the parameters of a single story against its component type.
    /// </summary>
    /// <param name="story">The story to validate.</param>
    /// <returns>An empty list when every parameter is valid; otherwise one issue per problem, in parameter order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="story"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<StoryParameterIssue> Validate(IStory story)
    {
        ArgumentNullException.ThrowIfNull(story);

        var issues = new List<StoryParameterIssue>();

        foreach (var (parameterName, value) in story.Parameters)
        {
            var property = FindSettableProperty(story.ComponentType, parameterName);

            if (property is null)
            {
                issues.Add(new StoryParameterIssue(
                    story.Id,
                    parameterName,
                    $"Component '{story.ComponentType.Name}' has no public settable instance property '{parameterName}'."));
                continue;
            }

            var propertyType = property.PropertyType;
            var underlyingType = Nullable.GetUnderlyingType(propertyType);

            if (value is null)
            {
                if (propertyType.IsValueType && underlyingType is null)
                {
                    issues.Add(new StoryParameterIssue(
                        story.Id,
                        parameterName,
                        $"Parameter '{parameterName}' is null, but property '{property.Name}' is non-nullable value type '{propertyType.Name}'."));
                }

                continue;
            }

            var targetType = underlyingType ?? propertyType;

            if (!targetType.IsInstanceOfType(value))
            {
                issues.Add(new StoryParameterIssue(
                    story.Id,
                    parameterName,
                    $"Parameter '{parameterName}' has value of type '{value.GetType().Name}', which is not assignable to property '{property.Name}' of type '{propertyType.Name}'."));
            }
        }

        return issues;
    }

    /// <summary>
    /// Validates the parameters of every story in the sequence.
    /// </summary>
    /// <param name="stories">The stories to validate.</param>
    /// <returns>An empty list when every story is valid; otherwise all issues, grouped by story in enumeration order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stories"/> is <see langword="null"/>, or it contains a <see langword="null"/> story.</exception>
    public static IReadOnlyList<StoryParameterIssue> Validate(IEnumerable<IStory> stories)
    {
        ArgumentNullException.ThrowIfNull(stories);

        var issues = new List<StoryParameterIssue>();

        foreach (var story in stories)
        {
            issues.AddRange(Validate(story));
        }

        return issues;
    }

    /// <summary>
    /// Finds a public instance property with the given name whose setter is public.
    /// </summary>
    /// <param name="componentType">The type to search.</param>
    /// <param name="name">The property name, compared ordinally.</param>
    /// <returns>The matching property, preferring one declared on <paramref name="componentType"/> itself; otherwise <see langword="null"/>.</returns>
    private static PropertyInfo? FindSettableProperty(Type componentType, string name)
    {
        var candidates = componentType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => string.Equals(p.Name, name, StringComparison.Ordinal)
                && p.SetMethod is { IsPublic: true });

        return candidates.FirstOrDefault(p => p.DeclaringType == componentType)
            ?? candidates.FirstOrDefault();
    }
}
