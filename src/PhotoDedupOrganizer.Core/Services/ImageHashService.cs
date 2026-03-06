using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace PhotoDedupOrganizer.Core.Services;

public sealed class ImageHashService : IImageHashService
{
    public async Task<ulong> ComputeDHashAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        using var image = await Image.LoadAsync<Rgba32>(stream, cancellationToken);

        image.Mutate(ctx => ctx.Resize(new ResizeOptions
        {
            Size = new Size(9, 8),
            Sampler = KnownResamplers.Bicubic,
            Mode = ResizeMode.Stretch
        }).Grayscale());

        ulong hash = 0;
        var bitIndex = 0;

        var frame = image.Frames.RootFrame;
        for (var y = 0; y < 8; y++)
        {
            for (var x = 0; x < 8; x++)
            {
                var left = frame[x, y].R;
                var right = frame[x + 1, y].R;
                if (left > right)
                {
                    hash |= 1UL << bitIndex;
                }

                bitIndex++;
            }
        }

        return hash;
    }

    public int HammingDistance(ulong left, ulong right)
    {
        var value = left ^ right;
        var count = 0;

        while (value != 0)
        {
            value &= value - 1;
            count++;
        }

        return count;
    }
}
