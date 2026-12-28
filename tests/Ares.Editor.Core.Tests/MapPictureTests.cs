using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Ares.Editor.Core.GameData;
using Ares.Editor.Core.Geometry;

namespace Ares.Editor.Core.Tests;

/// <summary>The picture of a map from above, drawn from the hand-written collision file: a slope at the origin and a 2 m box standing 2 m up.</summary>
public sealed class MapPictureTests
{
    private const int Pixels = 240;
    private const double Centimetres = 2400;

    [Fact]
    public void Ground_objects_and_emptiness_look_different()
    {
        byte[] picture = Draw([]);

        (byte Red, byte Green, byte Blue, byte Opacity) ground = At(picture, 300, 300);
        (byte Red, byte Green, byte Blue, byte Opacity) box = At(picture, 1000, 2000);
        Assert.Equal(255, ground.Opacity);
        Assert.True(ground.Green > ground.Blue);
        Assert.Equal(255, box.Opacity);
        Assert.True(box.Blue > box.Green);
        Assert.Equal(0, At(picture, 2000, 500).Opacity);
    }

    [Fact]
    public void Looking_inside_cuts_objects_open_and_keeps_the_ground()
    {
        byte[] picture = Draw([new WorldVector(1000, 2000, 50), new WorldVector(300, 300, -1000)]);

        Assert.Equal((34, 38, 46, 255), At(picture, 1000, 2000));
        Assert.Equal(At(Draw([]), 300, 300), At(picture, 300, 300));
    }

    private static byte[] Draw(IReadOnlyCollection<WorldVector> inside)
    {
        using MemoryStream file = new(SyntheticCollision.Bytes());
        MapGeometry geometry = MapGeometry.Build(MapCollisionReader.Read(file, "test.collision"), SyntheticCollision.BuildId, TimeSpan.Zero, CancellationToken.None);
        return Decode(MapPicture.Draw(geometry, 0, 0, Centimetres, Pixels, inside, CancellationToken.None));
    }

    private static (byte Red, byte Green, byte Blue, byte Opacity) At(byte[] colors, double x, double y)
    {
        int at = (((int)(y / Centimetres * Pixels) * Pixels) + (int)(x / Centimetres * Pixels)) * PngFile.Channels;
        return (colors[at], colors[at + 1], colors[at + 2], colors[at + 3]);
    }

    // The pixels of a PNG file whose every row is stored as its difference from the row above.
    private static byte[] Decode(byte[] file)
    {
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], file[..8]);
        using MemoryStream packed = new();
        for (int at = 8; at < file.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
            if (Encoding.ASCII.GetString(file, at + 4, 4) == "IDAT")
            {
                packed.Write(file, at + 8, length);
            }

            at += length + 12;
        }

        packed.Position = 0;
        using ZLibStream zip = new(packed, CompressionMode.Decompress);
        const int Stride = Pixels * PngFile.Channels;
        byte[] colors = new byte[Pixels * Stride];
        byte[] line = new byte[Stride + 1];
        for (int row = 0; row < Pixels; row++)
        {
            zip.ReadExactly(line);
            Assert.Equal(2, line[0]);
            for (int index = 0; index < Stride; index++)
            {
                colors[(row * Stride) + index] = (byte)(line[index + 1] + (row > 0 ? colors[((row - 1) * Stride) + index] : 0));
            }
        }

        return colors;
    }
}
