using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace BundlerMinifier
{
    public class BundlerCleanTask : Task
    {
        public string FileName { get; set; }

        public override bool Execute()
        {
            FileInfo configFile = new FileInfo(FileName);

            Log.LogMessage(MessageImportance.High, Environment.NewLine + "Bundler: Cleaning output from " + configFile.Name);

            if (!configFile.Exists)
            {
                Log.LogWarning(configFile.FullName + " does not exist");
                return true;
            }

            var bundles = BundleHandler.GetBundles(configFile.FullName);

            if (bundles != null)
            {
                foreach (Bundle bundle in bundles)
                {
                    foreach (string file in BundleFileProcessor.GetOutputFilesToClean(bundle))
                        DeleteFile(file);
                }

                Log.LogMessage(MessageImportance.High, "Bundler: Done cleaning output file from " + configFile.Name);

                return true;
            }

            Log.LogWarning($"There was an error reading {configFile.Name}");
            return false;
        }

        private void DeleteFile(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    FileHelpers.RemoveReadonlyFlagFromFile(file);
                    File.Delete(file);
                }
            }
            catch (Exception ex)
            {
                Log.LogErrorFromException(ex);
            }
        }
    }
}
