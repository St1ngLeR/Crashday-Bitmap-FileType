using System.Buffers.Binary;
using System.Text;

namespace CBMFileType;

internal enum CbmKind { Picture, Texture }

internal sealed record CbmImage(int Width, int Height, CbmColor[] Pixels);

internal sealed class CbmFile
{
    private const int PaletteSize = 256 * 3;
    private static readonly HashSet<int> TextureDimensions = [4, 8, 16, 32, 64, 128, 256, 512];

    public CbmKind Kind { get; }
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<CbmImage> Images { get; }

    private CbmFile(CbmKind kind, int width, int height, IReadOnlyList<CbmImage> images)
    {
        Kind = kind;
        Width = width;
        Height = height;
        Images = images;
    }

    public static CbmFile Read(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var reader = new BinaryReader(input, Encoding.ASCII, leaveOpen: true);

        RequireTag(reader, "CBM");
        var version = reader.ReadByte();
        if (version != 1)
            throw new InvalidDataException($"Unsupported CBM version: {version}");

        var kind = ReadTag(reader, 3) switch
        {
            "PIC" => CbmKind.Picture,
            "TEX" => CbmKind.Texture,
            _ => throw new InvalidDataException("Invalid CBM kind.")
        };

        int count = reader.ReadByte();
        int width = ReadUInt16(reader);
        int height = ReadUInt16(reader);
        _ = reader.ReadByte(); // reserved
        bool hasAlpha = reader.ReadByte() != 0;
        byte transparentIndex = reader.ReadByte();

        if (count == 0 || width == 0 || height == 0)
            throw new InvalidDataException("Invalid CBM dimensions or image count.");
        if (kind == CbmKind.Texture &&
            (count != 5 || !TextureDimensions.Contains(width) || !TextureDimensions.Contains(height)))
            throw new InvalidDataException("Invalid CBM texture mip chain.");

        string pixelFormat = ReadTag(reader, 3);
        byte[]? palette = null;
        if (pixelFormat == "PAL")
        {
            var sourcePalette = ReadBytes(reader, PaletteSize);
            palette = new byte[PaletteSize];
            for (int i = 0; i < PaletteSize; i++)
                palette[i] = (byte)Math.Min(255, sourcePalette[i] << 2);
        }
        else if (pixelFormat != "RGB")
        {
            throw new InvalidDataException($"Unsupported CBM pixel format: {pixelFormat}");
        }

        var images = new List<CbmImage>(count);
        for (int level = 0; level < count; level++)
        {
            string marker = ReadTag(reader, 4);
            string expected = kind == CbmKind.Picture ? "PIC" : "TEX";
            if (!marker.StartsWith(expected, StringComparison.Ordinal))
                throw new InvalidDataException($"Invalid CBM image marker at image {level}.");

            int imageWidth = kind == CbmKind.Picture ? width : width >> level;
            int imageHeight = kind == CbmKind.Picture ? height : height >> level;
            if (imageWidth <= 0 || imageHeight <= 0)
                throw new InvalidDataException("Invalid CBM mip dimensions.");

            int pixelCount = checked(imageWidth * imageHeight);
            var pixels = new CbmColor[pixelCount];

            if (pixelFormat == "RGB")
            {
                byte[] rgb = ReadBytes(reader, checked(pixelCount * 3));
                for (int i = 0, p = 0; i < pixelCount; i++, p += 3)
                    pixels[i] = new CbmColor(rgb[p], rgb[p + 1], rgb[p + 2], 255);
            }
            else
            {
                byte[] indices = ReadBytes(reader, pixelCount);
                for (int i = 0; i < pixelCount; i++)
                {
                    int paletteOffset = indices[i] * 3;
                    byte alpha = hasAlpha && indices[i] == transparentIndex ? (byte)0 : (byte)255;
                    pixels[i] = new CbmColor(
                        palette![paletteOffset],
                        palette[paletteOffset + 1],
                        palette[paletteOffset + 2],
                        alpha);
                }
            }
            images.Add(new CbmImage(imageWidth, imageHeight, pixels));
        }

        // Trailing bytes are tolerated because some producers append private metadata.
        return new CbmFile(kind, width, height, images);
    }

    private static ushort ReadUInt16(BinaryReader reader)
    {
        Span<byte> bytes = stackalloc byte[2];
        ReadExactly(reader, bytes);
        return BinaryPrimitives.ReadUInt16LittleEndian(bytes);
    }

    private static void RequireTag(BinaryReader reader, string expected)
    {
        if (ReadTag(reader, expected.Length) != expected)
            throw new InvalidDataException("Invalid CBM signature.");
    }

    private static string ReadTag(BinaryReader reader, int length) =>
        Encoding.ASCII.GetString(ReadBytes(reader, length));

    private static byte[] ReadBytes(BinaryReader reader, int count)
    {
        if (count < 0)
            throw new InvalidDataException("Invalid CBM data length.");
        var bytes = reader.ReadBytes(count);
        if (bytes.Length != count)
            throw new EndOfStreamException("Unexpected end of CBM file.");
        return bytes;
    }

    private static void ReadExactly(BinaryReader reader, Span<byte> destination)
    {
        int offset = 0;
        while (offset < destination.Length)
        {
            int read = reader.Read(destination[offset..]);
            if (read == 0)
                throw new EndOfStreamException("Unexpected end of CBM file.");
            offset += read;
        }
    }
}
