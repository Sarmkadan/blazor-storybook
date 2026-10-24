using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class PixelDifferTests
{
    private readonly PixelDiffer _differ = new();

    private static RawImage Solid(int w, int h, byte r, byte g, byte b, byte a = 255)
    {
        var bytes = new byte[w * h * 4];

        for (var i = 0; i < bytes.Length; i += 4)
        {
            bytes[i] = r;
            bytes[i + 1] = g;
            bytes[i + 2] = b;
            bytes[i + 3] = a;
        }

        return new RawImage(w, h, bytes);
    }

    [Fact]
    public void Compare_IdenticalImages_ZeroRatio()
    {
        var expected = Solid(4, 4, 10, 20, 30);
        var actual = Solid(4, 4, 10, 20, 30);

        var result = _differ.Compare(expected, actual);

        Assert.Equal(0.0, result.DiffRatio);
        Assert.Equal(0, result.DifferingPixels);
        Assert.Equal(16, result.TotalPixels);
        Assert.Null(result.DiffMask);
    }

    [Fact]
    public void Compare_OnePixelDifferent_RatioIsOneOverTotal()
    {
        var expected = Solid(4, 4, 10, 20, 30);
        var bytes = Solid(4, 4, 10, 20, 30).Rgba.ToArray();
        bytes[(5 * 4) + 0] = 200;
        var actual = new RawImage(4, 4, bytes);

        var result = _differ.Compare(expected, actual);

        Assert.Equal(1.0 / 16.0, result.DiffRatio);
        Assert.Equal(1, result.DifferingPixels);
        Assert.Equal(16, result.TotalPixels);
    }

    [Fact]
    public void Compare_WithinTolerance_NotCounted()
    {
        var expected = Solid(2, 2, 100, 100, 100);
        var actual = Solid(2, 2, 103, 100, 100);

        var result = _differ.Compare(expected, actual, channelTolerance: 5);

        Assert.Equal(0, result.DifferingPixels);
        Assert.Equal(0.0, result.DiffRatio);
    }

    [Fact]
    public void Compare_DifferentDimensions_OutsideOverlapCountsAsDiff()
    {
        var expected = Solid(2, 2, 50, 60, 70);
        var actual = Solid(3, 3, 50, 60, 70);

        var result = _differ.Compare(expected, actual);

        Assert.Equal(5, result.DifferingPixels);
        Assert.Equal(9, result.TotalPixels);
        Assert.Equal(5.0 / 9.0, result.DiffRatio);
    }

    [Fact]
    public void Compare_ProduceMask_PaintsDifferingPixelsRed()
    {
        var expected = Solid(2, 2, 10, 20, 30);
        var bytes = Solid(2, 2, 10, 20, 30).Rgba.ToArray();
        bytes[(3 * 4) + 1] = 99;
        var actual = new RawImage(2, 2, bytes);

        var result = _differ.Compare(expected, actual, produceMask: true);

        Assert.NotNull(result.DiffMask);
        var mask = result.DiffMask.Value.Rgba.ToArray();

        for (var pixel = 0; pixel < 4; pixel++)
        {
            var offset = pixel * 4;

            if (pixel == 3)
            {
                Assert.Equal(new byte[] { 255, 0, 0, 255 }, mask[offset..(offset + 4)]);
            }
            else
            {
                Assert.Equal(new byte[] { 0, 0, 0, 0 }, mask[offset..(offset + 4)]);
            }
        }
    }

    [Fact]
    public void RawImage_LengthMismatch_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RawImage(2, 2, new byte[15]));
    }
}
