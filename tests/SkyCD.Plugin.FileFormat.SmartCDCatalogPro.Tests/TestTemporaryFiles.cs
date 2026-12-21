using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.FileSystem.Temporary;

internal sealed class TestTemporaryFiles : ITemporaryFileService
{
    internal static TestTemporaryFiles Instance { get; } = new();

    public ITemporaryDirectoryLease CreateDirectory(string? parentDirectory = null) =>
        new DirectoryLease(Directory.CreateTempSubdirectory());

    public ITemporaryFileLease Create(string fileName) => throw new System.NotSupportedException();

    public Task<ITemporaryFileLease> CopyFromAsync(
        Stream source, string fileName, CancellationToken cancellationToken = default) =>
        throw new System.NotSupportedException();

    private sealed class DirectoryLease(DirectoryInfo directory) : ITemporaryDirectoryLease
    {
        public string Path => directory.FullName;

        public string GetFilePath(string relativePath) => System.IO.Path.Combine(Path, relativePath);

        public Stream CreateFile(string relativePath) => File.Open(GetFilePath(relativePath), FileMode.CreateNew);

        public string CreateSubdirectory(string relativePath) => Directory.CreateDirectory(GetFilePath(relativePath)).FullName;

        public void Dispose() => directory.Delete(recursive: true);
    }
}
