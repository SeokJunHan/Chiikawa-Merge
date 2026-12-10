// System
using System;

// Test
using NUnit.Framework;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector.Android;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for the Android package hash endpoint.
    /// </summary>
    [TestFixture]
    public class AndroidPackageTamperingDetector_Tests
    {
        /// <summary>
        /// The placeholder is replaced and the rest of the URL keeps its case.
        /// </summary>
        [Test]
        public void BuildHashEndpoint_ReplacesVersion_PreservesUrlCase()
        {
            String var_Endpoint = AndroidPackageTamperingDetector.BuildHashEndpoint(
                "https://CDN.Example.com/Hashes/{version}/hash.txt",
                "1.2.3");

            Assert.AreEqual("https://CDN.Example.com/Hashes/1.2.3/hash.txt", var_Endpoint);
        }

        /// <summary>
        /// A mixed-case placeholder is still replaced.
        /// </summary>
        [Test]
        public void BuildHashEndpoint_ReplacesVersion_IgnoresPlaceholderCase()
        {
            String var_Endpoint = AndroidPackageTamperingDetector.BuildHashEndpoint(
                "https://CDN.Example.com/Hashes/{VERSION}/hash.txt",
                "1.2.3");

            Assert.AreEqual("https://CDN.Example.com/Hashes/1.2.3/hash.txt", var_Endpoint);
        }

        /// <summary>
        /// Every placeholder in the endpoint is replaced.
        /// </summary>
        [Test]
        public void BuildHashEndpoint_ReplacesEveryPlaceholder()
        {
            String var_Endpoint = AndroidPackageTamperingDetector.BuildHashEndpoint(
                "https://CDN.Example.com/{version}/Hashes/{Version}.txt",
                "9");

            Assert.AreEqual("https://CDN.Example.com/9/Hashes/9.txt", var_Endpoint);
        }

        /// <summary>
        /// A null or empty endpoint is not turned into a request URL.
        /// </summary>
        [Test]
        public void BuildHashEndpoint_MissingEndpoint_ReturnsNull()
        {
            Assert.IsNull(AndroidPackageTamperingDetector.BuildHashEndpoint(null, "1.0"));
            Assert.IsNull(AndroidPackageTamperingDetector.BuildHashEndpoint("", "1.0"));
        }
    }
}
