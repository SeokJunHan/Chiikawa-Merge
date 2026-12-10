// System
using System;
using System.IO;

// Test
using NUnit.Framework;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Hash;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for <see cref="HashHelper"/>.
    /// </summary>
    [TestFixture]
    public class HashHelper_Tests
    {
        /// <summary>
        /// SHA-256 of an empty buffer.
        /// </summary>
        private static readonly byte[] EmptySha256 = new byte[]
        {
            0xe3, 0xb0, 0xc4, 0x42, 0x98, 0xfc, 0x1c, 0x14,
            0x9a, 0xfb, 0xf4, 0xc8, 0x99, 0x6f, 0xb9, 0x24,
            0x27, 0xae, 0x41, 0xe4, 0x64, 0x9b, 0x93, 0x4c,
            0xa4, 0x95, 0x99, 0x1b, 0x78, 0x52, 0xb8, 0x55
        };

        /// <summary>
        /// <see cref="HashHelper.GetName"/> returns the canonical algorithm name, or null for <see cref="EHashAlgorithm.NONE"/>.
        /// </summary>
        [Test]
        public void GetName_ReturnsCanonicalName()
        {
            Assert.AreEqual("MD5", HashHelper.GetName(EHashAlgorithm.MD5));
            Assert.AreEqual("SHA-1", HashHelper.GetName(EHashAlgorithm.SHA1));
            Assert.AreEqual("SHA-256", HashHelper.GetName(EHashAlgorithm.SHA256));
            Assert.AreEqual("SHA-384", HashHelper.GetName(EHashAlgorithm.SHA384));
            Assert.AreEqual("SHA-512", HashHelper.GetName(EHashAlgorithm.SHA512));
            Assert.IsNull(HashHelper.GetName(EHashAlgorithm.NONE));
        }

        /// <summary>
        /// SHA-256 of an empty buffer matches the known digest. The stream overload of the same bytes matches.
        /// </summary>
        [Test]
        public void ComputeHash_EmptyBuffer_MatchesSha256()
        {
            byte[] var_Empty = new byte[0];
            byte[] var_Hash = HashHelper.ComputeHash(EHashAlgorithm.SHA256, var_Empty);

            CollectionAssert.AreEqual(EmptySha256, var_Hash);

            using (MemoryStream var_Stream = new MemoryStream(var_Empty))
            {
                byte[] var_StreamHash = HashHelper.ComputeHash(EHashAlgorithm.SHA256, var_Stream);

                CollectionAssert.AreEqual(var_Hash, var_StreamHash);
            }
        }

        /// <summary>
        /// <see cref="HashHelper.CompareHashes"/> accepts equal hashes and rejects a one-byte difference, a different length, and null.
        /// </summary>
        [Test]
        public void CompareHashes_ChecksEquality()
        {
            byte[] var_Hash = new byte[] { 1, 2, 3, 4 };
            byte[] var_Same = new byte[] { 1, 2, 3, 4 };
            byte[] var_Different = new byte[] { 1, 2, 3, 5 };
            byte[] var_Shorter = new byte[] { 1, 2, 3 };

            Assert.IsTrue(HashHelper.CompareHashes(var_Hash, var_Same));
            Assert.IsFalse(HashHelper.CompareHashes(var_Hash, var_Different));
            Assert.IsFalse(HashHelper.CompareHashes(var_Hash, var_Shorter));
            Assert.IsFalse(HashHelper.CompareHashes(null, var_Hash));
            Assert.IsFalse(HashHelper.CompareHashes(var_Hash, null));
        }

        /// <summary>
        /// Hex encoding round-trips lowercase, uppercase, and colon-separated forms.
        /// </summary>
        [Test]
        public void ToHex_FromHex_RoundTripsCaseAndSeparator()
        {
            byte[] var_Bytes = new byte[] { 0x0A, 0xBC };

            Assert.AreEqual("0abc", HashHelper.ToHex(var_Bytes, false, false));
            Assert.AreEqual("0ABC", HashHelper.ToHex(var_Bytes, true, false));
            Assert.AreEqual("0a:bc", HashHelper.ToHex(var_Bytes, false, true));
            Assert.AreEqual("0A:BC", HashHelper.ToHex(var_Bytes, true, true));

            CollectionAssert.AreEqual(var_Bytes, HashHelper.FromHex("0abc", false));
            CollectionAssert.AreEqual(var_Bytes, HashHelper.FromHex("0ABC", false));
            CollectionAssert.AreEqual(var_Bytes, HashHelper.FromHex("0a:bc", true));
            CollectionAssert.AreEqual(var_Bytes, HashHelper.FromHex("0A:BC", true));
        }

        /// <summary>
        /// An odd-length hex string is rejected.
        /// </summary>
        [Test]
        public void FromHex_OddLength_Throws()
        {
            ArgumentException var_Exception = Assert.Throws<ArgumentException>(() => HashHelper.FromHex("abc", false));

            Assert.AreEqual("Invalid hexadecimal string length.", var_Exception.Message);
        }
    }
}
