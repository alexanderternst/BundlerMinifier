using System;
using System.IO;
using System.Linq;
using BundlerMinifier;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BundlerMinifierTest
{
    [TestClass]
    public class BundlerTest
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

        [TestMethod]
        public void IsSupported()
        {
            var files1 = new[] { "file.js", "file2.js" };
            var result1 = BundleFileProcessor.IsSupported(files1);
            Assert.IsTrue(result1);

            var files2 = new[] { "file.js", "file2.css" };
            var result2 = BundleFileProcessor.IsSupported(files2);
            Assert.IsFalse(result2);

            var files3 = new[] { null, "file2.css" };
            var result3 = BundleFileProcessor.IsSupported(files3);
            Assert.IsTrue(result3);
        }

        [TestMethod]
        public void GetBundles()
        {
            var bundles = BundleHandler.GetBundles(_artifacts.GetPath("test1.json"));
            Assert.AreEqual(4, bundles.Count());
        }

        [TestMethod]
        public void AddBundles()
        {
            var bundle = new Bundle();
            bundle.IncludeInProject = true;
            bundle.OutputFileName = "generated.js";
            bundle.InputFiles.AddRange(new[] { "file1.js", "file2.js" });

            string filePath = _artifacts.GetPath("generated.json");
            BundleHandler.AddBundle(filePath, bundle);

            var bundles = BundleHandler.GetBundles(filePath);
            Assert.AreEqual(1, bundles.Count());
        }

        [TestMethod]
        public void AddBundleToExisting()
        {
            var bundle = new Bundle();
            bundle.IncludeInProject = true;
            bundle.OutputFileName = "generated.js";
            bundle.InputFiles.AddRange(new[] { "file1.js", "file2.js" });

            string filePath = _artifacts.GetPath("generated.json");
            File.Copy(_artifacts.GetPath("test1.json"), filePath);
            BundleHandler.AddBundle(filePath, bundle);

            var bundles = BundleHandler.GetBundles(filePath);
            Assert.AreEqual(5, bundles.Count());
        }

        [TestMethod]
        public void Process()
        {
            _processor.Process(_artifacts.GetPath("test1.json"));

            // JS
            string jsResult = File.ReadAllText(_artifacts.GetPath("foo.min.js"));
            Assert.IsTrue(jsResult.StartsWith("var file1=1,file2=2"));
            Assert.IsTrue(File.Exists(_artifacts.GetPath("foo.min.js.map")));

            // CSS
            string cssResult = File.ReadAllText(_artifacts.GetPath("foo.min.css"));
            Assert.AreEqual("body{background:url('/test.png')}body{display:block}body{background:url(test2/image.png?foo=hat)}", cssResult);

            // HTML
            string htmlResult = File.ReadAllText(_artifacts.GetPath("foo.min.html"));
            Assert.AreEqual("<div>hatæ</div><span tabindex=2><i>hat</i></span>", htmlResult);
        }

        [TestMethod]
        public void Minify()
        {
            var bundles = BundleHandler.GetBundles(_artifacts.GetPath("test1.json"));
            _processor.Process(_artifacts.GetPath("test1.json"), bundles.Where(b => b.OutputFileName == "minify.min.js"));

            string cssResult = File.ReadAllText(_artifacts.GetPath("minify.min.js"));
            Assert.AreEqual("var i=1,y=3,o={value:1},o2={...o,newValue:2};\n//# sourceMappingURL=minify.min.js.map", cssResult);

            string map = File.ReadAllText(_artifacts.GetPath("minify.min.js.map"));
            Assert.IsTrue(map.Contains("minify.js"));
        }

        [TestMethod]
        public void JustGzip()
        {
            _processor.Process(_artifacts.GetPath("test3.json"));
            Assert.IsFalse(File.Exists(_artifacts.GetPath("foo.min.js")));
            Assert.IsTrue(File.Exists(_artifacts.GetPath("foo.js.gz")));
            Assert.IsTrue(File.Exists(_artifacts.GetPath("minify.min.js")));
            Assert.IsTrue(File.Exists(_artifacts.GetPath("minify.min.js.gz")));
        }

        [TestMethod]
        public void ProcessWithDirectory()
        {
            _processor.Process(_artifacts.GetPath("test2.json"));

            // JS
            string jsResult = File.ReadAllText(_artifacts.GetPath("foo.min.js"));
            Assert.AreEqual("var file1=1,file2=2;", jsResult);
        }

        [TestMethod]
        public void DirectoryInputExcludesItsOwnOutput()
        {
            string config = _artifacts.GetPath("generated.json");
            var bundle = new Bundle { OutputFileName = "test2/bundle.js" };
            bundle.InputFiles.Add("test2");
            BundleHandler.AddBundle(config, bundle);

            Assert.IsTrue(_processor.Process(config));
            Assert.IsFalse(_processor.Process(config));
            Assert.AreEqual("var file1=1,file2=2;", File.ReadAllText(_artifacts.GetPath("test2/bundle.min.js")));
        }

        [TestMethod]
        public void InvalidCss()
        {
            _processor.Process(_artifacts.GetPath("error.json"));

            bool result = File.Exists(_artifacts.GetPath("error.min.css"));
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void PreserveKnockoutContainerlessBindings()
        {
            _processor.Process(_artifacts.GetPath("test4.json"));

            string htmlResult = File.ReadAllText(_artifacts.GetPath("file3.min.html"));
            Assert.AreEqual("<div><!--ko if:observable--><p></p><!--/ko--></div>", htmlResult);
        }

        [TestMethod]
        public void PreserveJavaScript0EvalStatements()
        {
            _processor.Process(_artifacts.GetPath("test5.json"));

            string jsResult = File.ReadAllText(_artifacts.GetPath("file3.min.js"));
            Assert.AreEqual("(function(n){n()})(function(){\"use strict\";var n=(0,eval)(\"this\");console.log(n)});", jsResult);
        }

        [TestMethod]
        public void KeepOneSpaceWhenCollapsingHtml()
        {
            _processor.Process(_artifacts.GetPath("test6.json"));

            string htmlResult = File.ReadAllText(_artifacts.GetPath("file4.min.html"));
            Assert.AreEqual("<div class=\"bold old\"><span><i class=\"fa fa-phone\"></i></span> <span>DEF</span></div>", htmlResult);
        }

        [TestMethod]
        public void PreventDoubleProcessing()
        {
            var bundle = _artifacts.GetPath("test7.json");

            var result = _processor.Process(bundle);
            Assert.IsTrue(result);
            var filePath = _artifacts.GetPath("test7.min.js");
            Assert.IsTrue(File.Exists(filePath));
            var firstFileTime = File.GetLastWriteTimeUtc(filePath);

            result = _processor.Process(bundle);
            Assert.IsFalse(result);
            var secondFileTime = File.GetLastWriteTimeUtc(filePath);
            Assert.AreEqual(firstFileTime, secondFileTime);
        }

        [TestMethod]
        public void SupportNewSyntax()
        {
            _processor.Process(_artifacts.GetPath("test8.json"));

            string jsResult = File.ReadAllText(_artifacts.GetPath("test8.min.js"));

            Assert.AreEqual("function test(n){for(const t of n)console.log(t);}test([1,2,3,4]);", jsResult);
        }

        [TestMethod]
        public void SupportDoubleAsteriskOperator()
        {
            _processor.Process(_artifacts.GetPath("test9.json"));

            string jsResult = File.ReadAllText(_artifacts.GetPath("test9.min.js"));

            Assert.AreEqual("function r(n,t){return n**t}let x=2**5.1,y=3**x,z=2**81,p=21;", jsResult);
        }
    }
}
