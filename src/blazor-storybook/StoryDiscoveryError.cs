namespace BlazorStorybook;

/// <summary>
/// A candidate story type that <see cref="StoryCatalog.Discover(System.Reflection.Assembly[])"/> skipped, and why.
/// </summary>
/// <param name="StoryType">The skipped type.</param>
/// <param name="Message">Reason the type was skipped; names the type.</param>
/// <param name="Exception">
/// The exception that caused the skip, or <see langword="null"/> when the type was rejected without one
/// (for example, a blank <c>Id</c> or a <see langword="null"/> <c>ComponentType</c>).
/// </param>
public sealed record StoryDiscoveryError(Type StoryType, string Message, Exception? Exception);
