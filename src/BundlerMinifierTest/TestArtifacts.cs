using System;
using System.IO;

namespace BundlerMinifierTest
{
    internal sealed class TestArtifacts : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "BundlerMinifierTest", Guid.NewGuid().ToString("N"));

        public TestArtifacts()
        {
            string source = Path.Combine(AppContext.BaseDirectory, "artifacts");
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string destination = GetPath(file.Substring(source.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination);
            }
        }

        public string GetPath(string relativePath)
        {
            return Path.Combine(_directory, relativePath);
        }

        public void Dispose()
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
