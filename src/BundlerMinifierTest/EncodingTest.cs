using System;
using System.IO;
using BundlerMinifier;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BundlerMinifierTest
{
    [TestClass]
    public class EncodingTest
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

        [TestMethod, TestCategory("Encoding")]
        public void ProcessWithDifferentEncoding()
        {
            _processor.Process(_artifacts.GetPath("encoding/encoding.json"));

            string jsResult = File.ReadAllText(_artifacts.GetPath("encoding/encoding.js"));
            Assert.AreEqual($"var bom = 'àèéèùì';{Environment.NewLine}var nobom = 'àèéèùì'", jsResult);
        }

        [TestMethod, TestCategory("Encoding")]
        public void Encoding()
        {
            string jsResult = FileHelpers.ReadAllText(_artifacts.GetPath("encoding.js"));
            Assert.AreEqual("var test = 'æøå';", jsResult);
        }
    }
}
