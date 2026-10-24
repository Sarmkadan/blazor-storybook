namespace BlazorStorybook;

/// <summary>
/// An uncompressed RGBA8 image: four bytes per pixel, row-major, no padding.
/// </summary>
public readonly record struct RawImage
{
    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>Pixel data in R, G, B, A byte order, row-major.</summary>
    public ReadOnlyMemory<byte> Rgba { get; }

    /// <summary>
    /// Initializes a new <see cref="RawImage"/> and validates that the pixel buffer matches the dimensions.
    /// </summary>
    /// <param name="Width">Width in pixels. Must not be negative.</param>
    /// <param name="Height">Height in pixels. Must not be negative.</param>
    /// <param name="Rgba">Pixel data. Its length must equal <c>Width * Height * 4</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="Width"/> or <paramref name="Height"/> is negative.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="Rgba"/> does not have exactly <c>Width * Height * 4</c> bytes.
    /// </exception>
    public RawImage(int Width, int Height, ReadOnlyMemory<byte> Rgba)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(Width);
        ArgumentOutOfRangeException.ThrowIfNegative(Height);

        if ((long)Width * Height * 4 != Rgba.Length)
        {
            throw new ArgumentException(
                $"Rgba must contain exactly Width * Height * 4 = {(long)Width * Height * 4} bytes, but has {Rgba.Length}.",
                nameof(Rgba));
        }

        this.Width = Width;
        this.Height = Height;
        this.Rgba = Rgba;
    }
}

/// <summary>
/// The result of comparing two images with <see cref="PixelDiffer.Compare"/>.
/// </summary>
/// <param name="DiffRatio">Fraction of pixels that differ, in [0, 1]. Zero when the total is zero.</param>
/// <param name="DifferingPixels">Number of pixels considered different.</param>
/// <param name="TotalPixels">Pixel count of the larger of the two images: <c>max(w1,w2) * max(h1,h2)</c>.</param>
/// <param name="DiffMask">
/// Visualization of the differences, sized to the larger dimensions: differing pixels are opaque red,
/// identical pixels are transparent. <c>null</c> unless a mask was requested.
/// </param>
public sealed record PixelDiff(double DiffRatio, int DifferingPixels, int TotalPixels, RawImage? DiffMask);

/// <summary>
/// Compares two <see cref="RawImage"/> instances pixel by pixel.
/// <para>
/// Two pixels differ when any of their R, G, B or A channels differ by more than the channel tolerance.
/// When the dimensions differ, the area outside the overlapping region (top-left corner, size of the
/// smaller image in each axis) counts as differing, and the total is measured over the larger dimensions.
/// </para>
/// </summary>
public sealed class PixelDiffer
{
    private const byte MaskRed = 255;
    private const byte MaskAlpha = 255;

    /// <summary>
    /// Compares <paramref name="expected"/> with <paramref name="actual"/>.
    /// </summary>
    /// <param name="expected">The baseline image.</param>
    /// <param name="actual">The newly rendered image.</param>
    /// <param name="channelTolerance">
    /// Largest per-channel difference still considered identical. Zero requires exact matches.
    /// </param>
    /// <param name="produceMask">When <c>true</c>, <see cref="PixelDiff.DiffMask"/> is populated.</param>
    /// <returns>The comparison result.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the larger dimensions would produce more pixels than fit in an <see cref="int"/>.
    /// </exception>
    public PixelDiff Compare(RawImage expected, RawImage actual, byte channelTolerance = 0, bool produceMask = false)
    {
        var overlapWidth = Math.Min(expected.Width, actual.Width);
        var overlapHeight = Math.Min(expected.Height, actual.Height);
        var maskWidth = Math.Max(expected.Width, actual.Width);
        var maskHeight = Math.Max(expected.Height, actual.Height);

        var totalPixels = (long)maskWidth * maskHeight;

        if (totalPixels > int.MaxValue)
        {
            throw new ArgumentException("The larger image dimensions exceed the maximum pixel count.");
        }

        var expectedBytes = expected.Rgba.Span;
        var actualBytes = actual.Rgba.Span;

        var maskBytes = produceMask ? new byte[totalPixels * 4] : [];
        Span<byte> mask = maskBytes;
        var differingPixels = 0;

        for (var y = 0; y < maskHeight; y++)
        {
            for (var x = 0; x < maskWidth; x++)
            {
                var differs = x >= overlapWidth
                    || y >= overlapHeight
                    || ChannelsDiffer(
                        expectedBytes.Slice(((y * expected.Width) + x) * 4, 4),
                        actualBytes.Slice(((y * actual.Width) + x) * 4, 4),
                        channelTolerance);

                if (!differs)
                {
                    continue;
                }

                differingPixels++;

                if (produceMask)
                {
                    var offset = ((y * maskWidth) + x) * 4;
                    mask[offset] = MaskRed;
                    mask[offset + 3] = MaskAlpha;
                }
            }
        }

        var diffRatio = totalPixels == 0 ? 0.0 : (double)differingPixels / totalPixels;

        return new PixelDiff(
            diffRatio,
            differingPixels,
            (int)totalPixels,
            produceMask ? new RawImage(maskWidth, maskHeight, maskBytes) : null);
    }

    /// <summary>
    /// Determines whether two 4-byte RGBA pixels differ by more than <paramref name="tolerance"/> on any channel.
    /// </summary>
    /// <param name="left">The first pixel (4 bytes).</param>
    /// <param name="right">The second pixel (4 bytes).</param>
    /// <param name="tolerance">The per-channel tolerance.</param>
    /// <returns><c>true</c> when any channel differs by more than <paramref name="tolerance"/>.</returns>
    private static bool ChannelsDiffer(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right, byte tolerance)
    {
        for (var channel = 0; channel < 4; channel++)
        {
            if (Math.Abs(left[channel] - right[channel]) > tolerance)
            {
                return true;
            }
        }

        return false;
    }
}
