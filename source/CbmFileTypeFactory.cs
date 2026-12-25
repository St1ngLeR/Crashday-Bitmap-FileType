using PaintDotNet.FileTypes;

namespace CBMFileType;

public sealed class CbmFileTypeFactory : IFileTypeFactory
{
    public IFileType[] CreateFileTypes(IFileTypeHost host) => [new CbmFileTypePlugin(host)];
}
