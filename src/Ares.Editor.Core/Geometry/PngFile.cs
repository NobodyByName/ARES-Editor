using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Ares.Editor.Core.Geometry;

/// <summary>Writes pictures as PNG files.</summary>
internal static class PngFile
{
    /// <summary>Bytes of a pixel: red, green, blue and opacity.</summary>
    public const int Channels = 4;

    private const byte FilterUp = 2;

    private static readonly uint[] s_checksums = [.. Enumerable.Range(0, 256).Select(value => ChecksumOf((uint)value))];

    /// <summary>Writes a picture.</summary>
    /// <param name="width">Its width in pixels.</param>
    /// <param name="height">Its height in pixels.</param>
    /// <param name="colors">Its pixels, row by row, <see cref="Channels"/> bytes each.</param>
    /// <returns>The file.</returns>
    public static byte[] Write(int width, int height, ReadOnlySpan<byte> colors)
    {
        using MemoryStream file = new();
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', (byte)'\r', (byte)'\n', 0x1A, (byte)'\n']);
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // Bits per channel.
        header[9] = 6; // Red, green, blue and opacity.
        AddPart(file, "IHDR", header);

        using MemoryStream packed = new();
        using (ZLibStream zip = new(packed, CompressionLevel.Fastest, leaveOpen: true))
        {
            int stride = width * Channels;
            byte[] line = new byte[stride + 1];
            line[0] = FilterUp;
            for (int row = 0; row < height; row++)
            {
                ReadOnlySpan<byte> now = colors.Slice(row * stride, stride);
                for (int index = 0; index < stride; index++)
                {
                    line[index + 1] = (byte)(now[index] - (row > 0 ? colors[((row - 1) * stride) + index] : 0));
                }

                zip.Write(line);
            }
        }

        AddPart(file, "IDAT", packed.GetBuffer().AsSpan(0, (int)packed.Length));
        AddPart(file, "IEND", []);
        return file.ToArray();
    }

    // Length, name, data, and the checksum of the last two.
    private static void AddPart(MemoryStream file, string name, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[sizeof(uint)];
        byte[] title = Encoding.ASCII.GetBytes(name);
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(title);
        file.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~Checksum(Checksum(uint.MaxValue, title), data));
        file.Write(number);
    }

    // CRC-32 as PNG uses it.
    private static uint Checksum(uint sum, ReadOnlySpan<byte> data)
    {
        foreach (byte value in data)
        {
            sum = s_checksums[(byte)(sum ^ value)] ^ (sum >> 8);
        }

        return sum;
    }

    private static uint ChecksumOf(uint value)
    {
        for (int bit = 0; bit < 8; bit++)
        {
            value = (value & 1) != 0 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
        }

        return value;
    }
}
