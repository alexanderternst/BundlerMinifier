using System;
using System.IO;
using BundlerMinifier;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BundlerMinifierTest
{
    [TestClass]
    public class GlobbingTest
    {
        private BundleFileProcessor _processor;
        private TestArtifacts _artifacts;

        [TestInitialize]
        public void Setup()
        {
            _processor = new BundleFileProcessor();
            _artifacts = new TestArtifacts();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _artifacts?.Dispose();
        }

        [TestMethod, TestCategory("Globbing")]
        public void OneFolder()
        {
            _processor.Process(_artifacts.GetPath("globbingOneFolder.json"));

            string out1 = File.ReadAllText(_artifacts.GetPath("globbing/out1.js"));
            Assert.AreEqual("var a = 1;", out1);

            string out1Min = File.ReadAllText(_artifacts.GetPath("globbing/out1.min.js"));
            Assert.AreEqual("var a=1;", out1Min);
        }

        [TestMethod, TestCategory("Globbing")]
        public void Subfolders()
        {
            _processor.Process(_artifacts.GetPath("globbingSubFolders.json"));

            string out2 = File.ReadAllText(_artifacts.GetPath("globbing/out2.js"));
            Assert.AreEqual($"var a = 1;{Environment.NewLine}var b = 2;", out2);

            string out2Min = File.ReadAllText(_artifacts.GetPath("globbing/out2.min.js"));
            Assert.AreEqual("var a=1,b=2;", out2Min);
        }

        [TestMethod, TestCategory("Globbing")]
        public void DontBundleOutputFile()
        {
            _processor.Process(_artifacts.GetPath("globbingSubFolders.json"));
            _processor.Process(_artifacts.GetPath("globbingSubFolders.json"));

            string out2 = File.ReadAllText(_artifacts.GetPath("globbing/out2.js"));
            Assert.AreEqual($"var a = 1;{Environment.NewLine}var b = 2;", out2);

            string out2Min = File.ReadAllText(_artifacts.GetPath("globbing/out2.min.js"));
            Assert.AreEqual("var a=1,b=2;", out2Min);
        }

    }
}
