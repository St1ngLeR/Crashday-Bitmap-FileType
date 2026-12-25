using PaintDotNet;
using System.Runtime.InteropServices;
using PaintDotNet.ComponentModel;
using PaintDotNet.FileTypes;
using PaintDotNet.Imaging;
using PaintDotNet.IO;
using PaintDotNet.Rendering;

namespace CBMFileType;

public sealed class CbmFileTypePlugin : FileType
{
    public CbmFileTypePlugin(IFileTypeHost host)
        : base(host, "Crashday Bitmap", FileTypeOptions.Create() with
        {
            LoadExtensions = [".cbm"],
            SaveExtensions = [".cbm"]
        })
    {
    }

    protected override IFileTypeLoader OnCreateLoader() => new Loader(this);
    protected override IFileTypeSaver OnCreateSaver() => new Saver(this);

    private sealed class Loader(CbmFileTypePlugin fileType) : FileTypeLoader(fileType)
    {
        protected override IFileTypeDocument OnLoad(IFileTypeLoadContext context)
        {
            CbmFile file = CbmFile.Read(context.Input);
            IFileTypeDocument<ColorBgra32> document =
                context.Factory.CreateDocumentBgra32(file.Width, file.Height);

            int imageCount = file.Kind == CbmKind.Texture ? 1 : file.Images.Count;
            for (int imageIndex = 0; imageIndex < imageCount; imageIndex++)
            {
                CbmImage image = file.Images[imageIndex];
                IFileTypeBitmapLayer<ColorBgra32> layer = document.CreateBitmapLayer();

                using (IFileTypeBitmapSink<ColorBgra32> sink = layer.GetBitmap())
                using (IFileTypeBitmapLock<ColorBgra32> bitmapLock = sink.Lock())
                {
                    RegionPtr<ColorBgra32> region = bitmapLock.AsRegionPtr();
                    for (int y = 0; y < image.Height; y++)
                    {
                        Span<byte> row = MemoryMarshal.AsBytes(region.Rows[y].Span);
                        int offset = 0;
                        for (int x = 0; x < image.Width; x++)
                        {
                            CbmColor color = image.Pixels[y * image.Width + x];
                            row[offset++] = color.B;
                            row[offset++] = color.G;
                            row[offset++] = color.R;
                            row[offset++] = color.A;
                        }
                    }
                }

                document.Layers.Add(layer);
            }

            return document;
        }
    }

    private sealed class Saver(CbmFileTypePlugin fileType) : FileTypeSaver(fileType)
    {
        protected override void OnSave(IFileTypeSaveContext context)
        {
            IReadOnlyFileTypeDocument source = context.Document;
            if (source.Layers.Count == 0)
                throw new InvalidDataException("The document has no bitmap layers.");

            IReadOnlyFileTypeDocument<ColorBgra32> document =
                source.CreateRef<IReadOnlyFileTypeDocument<ColorBgra32>>();

            int width = document.Size.Width;
            int height = document.Size.Height;
            bool texture = document.Layers.Count == 1 && CbmEncoder.IsTextureSize(width, height);
            CbmKind kind = texture ? CbmKind.Texture : CbmKind.Picture;

            var frames = new List<CbmFrame>();
            int layerCount = texture ? 1 : document.Layers.Count;
            for (int layerIndex = 0; layerIndex < layerCount; layerIndex++)
            {
                IReadOnlyFileTypeLayer<ColorBgra32> layer = document.Layers[layerIndex];
                using IFileTypeBitmapSource<ColorBgra32> bitmap = layer.GetBitmap();
                using IFileTypeBitmapLock<ColorBgra32> bitmapLock = bitmap.Lock();

                RegionPtr<ColorBgra32> region = bitmapLock.AsRegionPtr();
                var pixels = new CbmColor[checked(width * height)];
                for (int y = 0; y < height; y++)
                {
                    ReadOnlySpan<byte> row = MemoryMarshal.AsBytes(region.Rows[y].Span);
                    for (int x = 0; x < width; x++)
                    {
                        int p = x * 4;
                        pixels[y * width + x] = new CbmColor(row[p + 2], row[p + 1], row[p], row[p + 3]);
                    }
                }
                frames.Add(new CbmFrame(width, height, pixels));
            }

            CbmEncoder.Write(context.Output, kind, frames);
        }
    }
}
