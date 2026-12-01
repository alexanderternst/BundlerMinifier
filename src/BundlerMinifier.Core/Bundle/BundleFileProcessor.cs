using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;

namespace BundlerMinifier
{
    public class BundleFileProcessor
    {
        private static string[] _supported = new[] { ".JS", ".CSS", ".HTML", ".HTM" };

        public static bool IsSupported(params string[] files)
        {
            files = files.Where(f => !string.IsNullOrEmpty(f)).ToArray();

            if (!files.Any()) return false;

            string ext = Path.GetExtension(files.First()).ToUpperInvariant();

            foreach (string file in files)
            {
                string fileExt = Path.GetExtension(file).ToUpperInvariant();

                if (!_supported.Contains(fileExt) || !fileExt.Equals(ext, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        public bool Process(string fileName, IEnumerable<Bundle> bundles = null)
        {
            FileInfo info = new FileInfo(fileName);
            bundles = bundles ?? BundleHandler.GetBundles(fileName);
            bool result = false;

            foreach (Bundle bundle in bundles)
            {
                result |= ProcessBundle(info.Directory.FullName, bundle);
            }

            return result;
        }

        public void Clean(string fileName, IEnumerable<Bundle> bundles = null)
        {
            FileInfo info = new FileInfo(fileName);
            bundles = bundles ?? BundleHandler.GetBundles(fileName);

            foreach (Bundle bundle in bundles)
            {
                CleanBundle(info.Directory.FullName, bundle);
            }
        }

        public void SourceFileChanged(string bundleFile, string sourceFile)
        {
            var bundles = BundleHandler.GetBundles(bundleFile);
            string bundleFileFolder = Path.GetDirectoryName(bundleFile),
                   sourceFileFolder = Path.GetDirectoryName(sourceFile);

            foreach (Bundle bundle in bundles)
            {
                foreach (string input in bundle.GetAbsoluteInputFiles())
                {
                    if (input.Equals(sourceFile, StringComparison.OrdinalIgnoreCase) || input.Equals(sourceFileFolder, StringComparison.OrdinalIgnoreCase))
                        ProcessBundle(bundleFileFolder, bundle);
                }
            }
        }

        public static IEnumerable<Bundle> IsFileConfigured(string configFile, string sourceFile)
        {
            List<Bundle> list = new List<Bundle>();

            try
            {
                var configs = BundleHandler.GetBundles(configFile);
                string folder = Path.GetDirectoryName(configFile);

                foreach (Bundle bundle in configs)
                {
                    foreach (string input in bundle.GetAbsoluteInputFiles())
                    {
                        if (input.Equals(sourceFile, StringComparison.OrdinalIgnoreCase) && !list.Contains(bundle))
                            list.Add(bundle);
                    }
                }

                return list;
            }
            catch (Exception)
            {
                return list;
            }
        }

        private bool ProcessBundle(string baseFolder, Bundle bundle)
        {
            OnProcessing(bundle, baseFolder);
            var inputs = bundle.GetAbsoluteInputFiles(true);
            bool shouldBundle = inputs.Count > 1 || bundle.InputFiles.FirstOrDefault() != bundle.OutputFileName;
            bool changed = false;

            if (shouldBundle)
            {
                BundleHandler.ProcessBundle(baseFolder, bundle, inputs);

                if (!bundle.IsMinificationEnabled || !bundle.OutputIsMinFile)
                {
                    string outputFile = bundle.GetAbsoluteOutputFile();
                    bool containsChanges = FileHelpers.HasFileContentChanged(outputFile, bundle.Output);

                    if (containsChanges)
                    {
                        OnBeforeBundling(bundle, baseFolder, containsChanges);
                        DirectoryInfo outputFileDirectory = Directory.GetParent(outputFile);
                        outputFileDirectory.Create();

                        File.WriteAllText(outputFile, bundle.Output, new UTF8Encoding(false));
                        OnAfterBundling(bundle, baseFolder, containsChanges);
                        changed = true;
                    }
                }
            }

            MinificationResult minResult = null;
            string bundleFile = bundle.GetAbsoluteOutputFile();
            string minFile = BundleMinifier.GetMinFileName(bundleFile);
            string mapFile = minFile + ".map";
            if (bundle.IsMinificationEnabled)
            {
                DateTime outputWriteTime = File.GetLastWriteTimeUtc(minFile);
                bool needsMinification = changed || bundle.MostRecentWrite >= outputWriteTime;

                if (!needsMinification && shouldBundle)
                {
                    needsMinification = File.GetLastWriteTimeUtc(bundle.FileName) > outputWriteTime
                        || (!bundle.OutputIsMinFile && File.GetLastWriteTimeUtc(bundleFile) > outputWriteTime)
                        || (bundle.SourceMap && Path.GetExtension(bundleFile).Equals(".js", StringComparison.OrdinalIgnoreCase)
                            && !File.Exists(mapFile));
                }

                if (needsMinification)
                {
                    minResult = BundleMinifier.MinifyBundle(bundle);
                    if (minResult.HasErrors)
                        return changed;

                    // Identical output still represents a successful minification of the current inputs.
                    if (!minResult.Changed && File.Exists(minFile))
                        File.SetLastWriteTimeUtc(minFile, DateTime.UtcNow);
                    changed |= minResult.Changed;

                    if (bundle.SourceMap && !string.IsNullOrEmpty(minResult.SourceMap))
                    {
                        bool smChanges = FileHelpers.HasFileContentChanged(mapFile, minResult.SourceMap);

                        if (smChanges)
                        {
                            OnBeforeWritingSourceMap(minFile, mapFile, smChanges);
                            File.WriteAllText(mapFile, minResult.SourceMap, new UTF8Encoding(false));
                            OnAfterWritingSourceMap(minFile, mapFile, smChanges);
                            changed = true;
                        }
                    }
                }
                else
                {
                    OnMinificationSkipped(bundle, baseFolder, false);
                }
            }

            if (bundle.IsGzipEnabled)
            {
                string fileToGzip = bundle.IsMinificationEnabled ? minFile : bundleFile;

                if (minResult == null)
                    BundleMinifier.GzipFile(fileToGzip, bundle);
                else
                    BundleMinifier.GzipFile(fileToGzip, bundle, minResult.Changed, minResult.MinifiedContent);
            }

            return changed;
        }

        private static void CleanBundle(string baseFolder, Bundle bundle)
        {
            baseFolder = baseFolder.DemandTrailingPathSeparatorChar();
            foreach (string file in GetOutputFilesToClean(bundle))
            {
                if (File.Exists(file))
                {
                    FileHelpers.RemoveReadonlyFlagFromFile(file);
                    File.Delete(file);
                    Console.WriteLine($"Deleted {FileHelpers.MakeRelative(baseFolder, file).Cyan().Bright()}");
                }
            }
        }

        internal static IEnumerable<string> GetOutputFilesToClean(Bundle bundle)
        {
            var comparer = StringComparer.OrdinalIgnoreCase;
            var inputs = new HashSet<string>(bundle.GetAbsoluteInputFiles().Select(Path.GetFullPath), comparer);
            string outputFile = Path.GetFullPath(bundle.GetAbsoluteOutputFile());
            string minFile = BundleMinifier.GetMinFileName(outputFile);
            var outputs = new List<string> { outputFile, minFile, minFile + ".map", minFile + ".gz" };

            if (!bundle.IsMinificationEnabled && bundle.IsGzipEnabled)
                outputs.Add(outputFile + ".gz");

            return outputs.Distinct(comparer).Where(file => !inputs.Contains(file));
        }

        public event EventHandler<BundleFileEventArgs> Processing;
        protected void OnProcessing(Bundle bundle, string baseFolder)
        {
            Processing?.Invoke(this, new BundleFileEventArgs(bundle.GetAbsoluteOutputFile(), bundle, baseFolder, false));
        }

        public event EventHandler<BundleFileEventArgs> BeforeBundling;
        protected void OnBeforeBundling(Bundle bundle, string baseFolder, bool containsChanges)
        {
            BeforeBundling?.Invoke(this, new BundleFileEventArgs(bundle.GetAbsoluteOutputFile(), bundle, baseFolder, containsChanges));
        }


        public event EventHandler<BundleFileEventArgs> AfterBundling;
        protected void OnAfterBundling(Bundle bundle, string baseFolder, bool containsChanges)
        {
            AfterBundling?.Invoke(this, new BundleFileEventArgs(bundle.GetAbsoluteOutputFile(), bundle, baseFolder, containsChanges));
        }

        public event EventHandler<MinifyFileEventArgs> BeforeWritingSourceMap;
        protected void OnBeforeWritingSourceMap(string file, string mapFile, bool containsChanges)
        {
            BeforeWritingSourceMap?.Invoke(this, new MinifyFileEventArgs(file, mapFile, containsChanges));
        }

        public event EventHandler<MinifyFileEventArgs> AfterWritingSourceMap;
        protected void OnAfterWritingSourceMap(string file, string mapFile, bool containsChanges)
        {
            AfterWritingSourceMap?.Invoke(this, new MinifyFileEventArgs(file, mapFile, containsChanges));
        }

        public event EventHandler<BundleFileEventArgs> MinificationSkipped;
        protected void OnMinificationSkipped(Bundle bundle, string baseFolder, bool containsChanges)
        {
            MinificationSkipped?.Invoke(this, new BundleFileEventArgs(bundle.GetAbsoluteOutputFile(), bundle, baseFolder, containsChanges));
        }


    }
}
