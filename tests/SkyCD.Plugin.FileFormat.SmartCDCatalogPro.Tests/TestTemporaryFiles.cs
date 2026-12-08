using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Services;

internal sealed class TestTemporaryFiles : IPluginTemporaryFileService
{
    internal static TestTemporaryFiles Instance { get; } = new();

    public IPluginTemporaryDirectoryLease CreateDirectory(string? parentDirectory = null) =>
        new DirectoryLease(Directory.CreateTempSubdirectory());

    public IPluginTemporaryFileLease Create(string fileName) => throw new System.NotSupportedException();

    public Task<IPluginTemporaryFileLease> CopyFromAsync(
        Stream source, string fileName, CancellationToken cancellationToken = default) =>
        throw new System.NotSupportedException();

    private sealed class DirectoryLease(DirectoryInfo directory) : IPluginTemporaryDirectoryLease
    {
        public string Path => directory.FullName;

        public string GetFilePath(string relativePath) => System.IO.Path.Combine(Path, relativePath);

        public Stream CreateFile(string relativePath) => File.Open(GetFilePath(relativePath), FileMode.CreateNew);

        public string CreateSubdirectory(string relativePath) => Directory.CreateDirectory(GetFilePath(relativePath)).FullName;

        public void Dispose() => directory.Delete(recursive: true);
    }
}
