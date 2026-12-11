using BlazorStorybook;
using Microsoft.AspNetCore.Components;

namespace BlazorStorybook.Tests;

public sealed class StoryParameterValidatorTests
{
    [Fact]
    public void ValidStory_NoIssues()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["Text"] = "a", ["Count"] = 1, ["Max"] = null });

        Assert.Empty(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void NameMatch_IsCaseInsensitive()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["text"] = "Save" });

        Assert.Empty(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void PropertyWithoutParameterAttribute_IsReported()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["NotAParameter"] = "x" });

        var issue = Assert.Single(StoryParameterValidator.Validate(story));

        Assert.Contains("[Parameter]", issue.Message);
    }

    [Fact]
    public void UnknownName_IsReported()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["Nope"] = "x" });

        var issue = Assert.Single(StoryParameterValidator.Validate(story));

        Assert.Contains("no public settable instance property 'Nope'", issue.Message);
    }

    [Fact]
    public void UnknownName_WithCaptureUnmatchedValues_IsAccepted()
    {
        var story = Create<Splat>(new Dictionary<string, object?> { ["class"] = "btn", ["data-id"] = "7" });

        Assert.Empty(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void NullForNonNullableValueType_IsReported()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["Count"] = null });

        var issue = Assert.Single(StoryParameterValidator.Validate(story));

        Assert.Contains("non-nullable value type 'Int32'", issue.Message);
    }

    [Fact]
    public void WrongType_IsReported()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["Count"] = "x" });

        Assert.Single(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void WrongNumericType_IsReported()
    {
        // Blazor does not convert long to int, so the story would fail at render time.
        var story = Create<Button>(new Dictionary<string, object?> { ["Count"] = 1L });

        Assert.Single(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void NullableProperty_AcceptsUnderlyingValue()
    {
        var story = Create<Button>(new Dictionary<string, object?> { ["Max"] = 5 });

        Assert.Empty(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void CaseDuplicateKeys_AreReported()
    {
        var story = Create<Button>(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["Text"] = "a",
            ["text"] = "b",
        });

        var issue = Assert.Single(StoryParameterValidator.Validate(story));

        Assert.Equal("text", issue.ParameterName);
        Assert.Contains("duplicates 'Text'", issue.Message);
    }

    [Fact]
    public void PlainClass_DoesNotRequireParameterAttribute()
    {
        var story = Create<Person>(new Dictionary<string, object?> { ["Name"] = "Ada" });

        Assert.Empty(StoryParameterValidator.Validate(story));
    }

    [Fact]
    public void Validate_Many_ConcatenatesInOrder()
    {
        var first = Create<Button>(new Dictionary<string, object?> { ["Nope"] = 1 });
        var second = Create<Button>(new Dictionary<string, object?> { ["NotAParameter"] = 2 });

        var issues = StoryParameterValidator.Validate(new[] { first, second });

        Assert.Collection(
            issues,
            issue => Assert.Equal(first.Id, issue.StoryId),
            issue => Assert.Equal(second.Id, issue.StoryId));
    }

    [Fact]
    public void Validate_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => StoryParameterValidator.Validate((IStory)null!));
        Assert.Throws<ArgumentNullException>(() => StoryParameterValidator.Validate((IEnumerable<IStory>)null!));
    }

    private static Story Create<TComponent>(IReadOnlyDictionary<string, object?> parameters) =>
        new("validator/" + typeof(TComponent).Name.ToLowerInvariant(), typeof(TComponent).Name, typeof(TComponent), parameters);

    /// <summary>Component with parameters of different kinds and one public property that is not a parameter.</summary>
    public sealed class Button : ComponentBase
    {
        [Parameter]
        public string? Text { get; set; }

        [Parameter]
        public int Count { get; set; }

        [Parameter]
        public int? Max { get; set; }

        public string? NotAParameter { get; set; }
    }

    /// <summary>Component that accepts any unmatched attribute-style name.</summary>
    public sealed class Splat : ComponentBase
    {
        [Parameter(CaptureUnmatchedValues = true)]
        public IDictionary<string, object>? Extra { get; set; }
    }

    /// <summary>Plain class that is not a Blazor component.</summary>
    public sealed class Person
    {
        public string? Name { get; set; }
    }
}
