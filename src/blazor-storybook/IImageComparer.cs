namespace BlazorStorybook;

/// <summary>
/// Compares two PNG-encoded screenshots and reports how much they differ.
/// </summary>
/// <remarks>
/// Decoding PNG data is left to implementations, so the visual regression pipeline does not depend on
/// a particular imaging library.
/// </remarks>
public interface IImageComparer
{
    /// <summary>
    /// Measures the fraction of differing pixels between two PNG images.
    /// </summary>
    /// <param name="expectedPng">PNG bytes of the approved baseline.</param>
    /// <param name="actualPng">PNG bytes of the newly rendered screenshot.</param>
    /// <param name="diffPng">
    /// When the images differ, receives a PNG visualization of the differences; otherwise <see langword="null"/>.
    /// Implementations may leave it <see langword="null"/> even when the images differ.
    /// </param>
    /// <returns>The fraction of differing pixels, in the range 0..1.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="expectedPng"/> or <paramref name="actualPng"/> is not a valid PNG image.
    /// </exception>
    double CompareRatio(ReadOnlySpan<byte> expectedPng, ReadOnlySpan<byte> actualPng, out byte[]? diffPng);
}
