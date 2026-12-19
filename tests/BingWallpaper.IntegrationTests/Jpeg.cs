using System.Buffers.Binary;

namespace BingWallpaper.IntegrationTests;

internal static class Jpeg
{
    public static (int Width, int Height) ReadSize(string path)
    {
        ReadOnlySpan<byte> bytes = File.ReadAllBytes(path);
        Assert.Equal([0xFF, 0xD8], bytes[..2].ToArray());
        Assert.Equal([0xFF, 0xD9], bytes[^2..].ToArray());

        var position = 2;
        while (bytes[position] == 0xFF)
        {
            var marker = bytes[position + 1];
            if (marker is >= 0xC0 and <= 0xC3)
            {
                return (BinaryPrimitives.ReadUInt16BigEndian(bytes[(position + 7)..]),
                    BinaryPrimitives.ReadUInt16BigEndian(bytes[(position + 5)..]));
            }

            position += 2 + BinaryPrimitives.ReadUInt16BigEndian(bytes[(position + 2)..]);
        }

        throw new InvalidDataException($"No frame header in {path}.");
    }
}
