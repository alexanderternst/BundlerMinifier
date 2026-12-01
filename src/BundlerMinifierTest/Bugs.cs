using System.IO;
using BundlerMinifier;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BundlerMinifierTest
{
    [TestClass]
    public class Bugs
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

        [TestMethod, TestCategory("Bugs")]
        public void Bug6()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug6.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug6.min.css"));

            Assert.AreEqual(".bug6::before{content:\"\\f67f\"}", result);
        }

        [TestMethod, TestCategory("Bugs")]
        public void Bug12()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug12.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug12.min.css"));

            Assert.AreEqual(".bug12:has(#Id){position:relative}", result);
        }

        [TestMethod, TestCategory("Bugs")]
        public void Bug24()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug24.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug24.min.css"));

            Assert.AreEqual(".grid-column{width:0fr}", result);
        }

        [TestMethod, TestCategory("Bugs")]
        public void Bug26()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug26.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug26.min.js"));

            Assert.AreEqual("var funcObject2=({param1:n,param2:t=1})=>{console.log(n),console.log(t);};", result);
        }

        [TestMethod, TestCategory("Bugs")]
        public void Bug28()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug28.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug28.min.css"));

            Assert.AreEqual("body{font-size:clamp(1.625rem,1.3036rem + 1.4286rem,3rem)}", result);
        }

        [TestMethod, TestCategory("Bugs")]
        public void Bug31()
        {
            _processor.Process(_artifacts.GetPath("bugs/bug31.json"));

            string result = File.ReadAllText(_artifacts.GetPath("bugs/bug31.min.js"));

            Assert.AreEqual("function Bug31(n){if(BigInt(n)<9223372036854775807n)return!0}", result);
        }
    }
}
