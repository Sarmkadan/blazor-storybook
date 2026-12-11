using System.Reflection;
using Microsoft.AspNetCore.Components;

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
/// Names are matched case-insensitively, as <c>ParameterView.FromDictionary</c> does when rendering.
/// For each parameter it reports:
/// <list type="bullet">
/// <item><description>no public settable instance property with that name, unless the component (an <see cref="IComponent"/>) has a
/// <c>[Parameter(CaptureUnmatchedValues = true)]</c> property, which accepts any unmatched name;</description></item>
/// <item><description>for an <see cref="IComponent"/>, a matching property that is not marked with <see cref="ParameterAttribute"/>;</description></item>
/// <item><description>for an <see cref="IComponent"/>, a name that differs from an earlier name only by case (Blazor throws for such duplicates);</description></item>
/// <item><description>a <see langword="null"/> value for a non-nullable value-type property;</description></item>
/// <item><description>a non-<see langword="null"/> value that is not an instance of the property type.</description></item>
/// </list>
/// The <see cref="ParameterAttribute"/> and duplicate-name rules apply only when <see cref="IStory.ComponentType"/> implements
/// <see cref="IComponent"/>; plain classes are checked for a matching public settable property, a null or a type mismatch only.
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
        var isComponent = typeof(IComponent).IsAssignableFrom(story.ComponentType);

        // Map each name to its first spelling; later names that differ only by case are duplicates.
        var firstSpelling = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var duplicateOf = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var name in story.Parameters.Keys)
        {
            if (firstSpelling.TryGetValue(name, out var first))
            {
                duplicateOf[name] = first;
            }
            else
            {
                firstSpelling[name] = name;
            }
        }

        foreach (var (parameterName, value) in story.Parameters)
        {
            if (isComponent && duplicateOf.TryGetValue(parameterName, out var firstName))
            {
                issues.Add(new StoryParameterIssue(
                    story.Id,
                    parameterName,
                    $"Parameter '{parameterName}' duplicates '{firstName}' (names are case-insensitive)."));
                continue;
            }

            var property = FindSettableProperty(story.ComponentType, parameterName);

            if (property is null)
            {
                if (!(isComponent && HasCaptureUnmatchedValues(story.ComponentType)))
                {
                    issues.Add(new StoryParameterIssue(
                        story.Id,
                        parameterName,
                        $"Component '{story.ComponentType.Name}' has no public settable instance property '{parameterName}'."));
                }

                continue;
            }

            if (isComponent && property.GetCustomAttribute<ParameterAttribute>(inherit: true) is null)
            {
                issues.Add(new StoryParameterIssue(
                    story.Id,
                    parameterName,
                    $"Property '{property.Name}' on component '{story.ComponentType.Name}' is not marked with [Parameter]."));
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
    /// <param name="name">The property name, compared case-insensitively.</param>
    /// <returns>The matching property, preferring one declared on <paramref name="componentType"/> itself; otherwise <see langword="null"/>.</returns>
    private static PropertyInfo? FindSettableProperty(Type componentType, string name)
    {
        var candidates = componentType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
                && p.SetMethod is { IsPublic: true });

        return candidates.FirstOrDefault(p => p.DeclaringType == componentType)
            ?? candidates.FirstOrDefault();
    }

    /// <summary>
    /// Determines whether a component has a public settable parameter that captures unmatched names.
    /// </summary>
    /// <param name="componentType">The component type to search.</param>
    /// <returns><see langword="true"/> when a property is marked with <c>[Parameter(CaptureUnmatchedValues = true)]</c>; otherwise <see langword="false"/>.</returns>
    private static bool HasCaptureUnmatchedValues(Type componentType) =>
        componentType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Any(p => p.SetMethod is { IsPublic: true }
                && p.GetCustomAttribute<ParameterAttribute>(inherit: true) is { CaptureUnmatchedValues: true });
}
