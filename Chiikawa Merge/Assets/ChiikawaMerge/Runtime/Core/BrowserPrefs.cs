using System;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
#endif

#if UNITY_EDITOR
using System.Collections.Generic;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("UsagiGame.Tests")]
#endif

namespace UsagiGame
{
    // Keep the WebGL storage backend and bind each signed value to its preference key.
    internal static class ScorePrefs
    {
        private const string SigningKey = "usagi.scoreSigningKey";
        private static string SignedKey(string key) => key + ".signed.v1";

        internal static bool HasKey(string key) =>
            BrowserPrefs.HasKey(SignedKey(key)) || BrowserPrefs.HasKey(key);

        internal static void Delete(string key)
        {
            BrowserPrefs.Delete(SignedKey(key));
            BrowserPrefs.Delete(key);
        }

        internal static string Read(string key, bool legacyInteger = false)
        {
            string stored = BrowserPrefs.GetString(SignedKey(key));
            if (stored == null)
            {
                if (!BrowserPrefs.HasKey(key)) return null;
                string legacy = legacyInteger ? BrowserPrefs.GetInt(key, 0).ToString(CultureInfo.InvariantCulture)
                    : BrowserPrefs.GetString(key);
                if (legacy != null) Write(key, legacy);
                return legacy;
            }

            int split = stored.IndexOf('.');
            if (split != 44) return null;
            string value = stored.Substring(split + 1);
            string secret = BrowserPrefs.GetString(SigningKey);
            if (string.IsNullOrEmpty(secret)) return null;
            return stored.Substring(0, split) == Tag(secret, key, value) ? value : null;
        }

        internal static void Write(string key, string value)
        {
            string secret = BrowserPrefs.GetString(SigningKey);
            if (string.IsNullOrEmpty(secret))
            {
                using var random = RandomNumberGenerator.Create();
                var bytes = new byte[32];
                random.GetBytes(bytes);
                secret = Convert.ToBase64String(bytes);
                BrowserPrefs.SetString(SigningKey, secret);
            }
            BrowserPrefs.SetString(SignedKey(key), Tag(secret, key, value) + "." + value);
            BrowserPrefs.Delete(key);
            BrowserPrefs.Save();
        }

        private static string Tag(string secret, string key, string value)
        {
            using var mac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return Convert.ToBase64String(mac.ComputeHash(Encoding.UTF8.GetBytes(key + "\0" + value)));
        }
    }

    /// <summary>
    /// PlayerPrefs replacement that survives WebGL redeploys. On the web, values live in localStorage
    /// with PlayerPrefs mirrored as a fallback for browsers that block it; elsewhere this is PlayerPrefs.
    /// </summary>
    internal static class BrowserPrefs
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string UsagiStorageGet(string key);
        [DllImport("__Internal")] private static extern void UsagiStorageSet(string key, string value);
        [DllImport("__Internal")] private static extern void UsagiStorageDelete(string key);

        private const string TypeMismatch = "usagi.prefs.notString";
        private static readonly Dictionary<string, string> cache = new();

        internal static bool HasKey(string key) => Read(key) != null;
        internal static string GetString(string key, string fallback = null) => Read(key) ?? fallback;

        internal static int GetInt(string key, int fallback) =>
            int.TryParse(Read(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;

        internal static void SetString(string key, string value)
        {
            Write(key, value);
            PlayerPrefs.SetString(key, value);
        }

        internal static void SetInt(string key, int value)
        {
            Write(key, value.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetInt(key, value);
        }

        internal static void Delete(string key)
        {
            cache[key] = null;
            UsagiStorageDelete(key);
            PlayerPrefs.DeleteKey(key);
        }

        private static void Write(string key, string value)
        {
            cache[key] = value;
            UsagiStorageSet(key, value);
        }

        private static string Read(string key)
        {
            if (cache.TryGetValue(key, out string value)) return value;
            value = UsagiStorageGet(key);
            if (value == null && PlayerPrefs.HasKey(key))
            {
                // Values written by earlier builds keep their PlayerPrefs type; GetString returns the fallback for int keys.
                value = PlayerPrefs.GetString(key, TypeMismatch);
                if (value == TypeMismatch) value = PlayerPrefs.GetInt(key).ToString(CultureInfo.InvariantCulture);
                UsagiStorageSet(key, value);
            }
            cache[key] = value;
            return value;
        }
#elif UNITY_EDITOR
        [System.ThreadStatic] internal static Dictionary<string, object> TestValues;

        internal static bool HasKey(string key) => TestValues?.ContainsKey(key) ?? PlayerPrefs.HasKey(key);

        internal static string GetString(string key, string fallback = null)
        {
            if (TestValues == null) return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : fallback;
            return TestValues.TryGetValue(key, out object value) && value is string text ? text : fallback;
        }

        internal static int GetInt(string key, int fallback)
        {
            if (TestValues == null) return PlayerPrefs.GetInt(key, fallback);
            return TestValues.TryGetValue(key, out object value) && value is int number ? number : fallback;
        }

        internal static void SetString(string key, string value)
        {
            if (TestValues == null) PlayerPrefs.SetString(key, value);
            else TestValues[key] = value;
        }

        internal static void SetInt(string key, int value)
        {
            if (TestValues == null) PlayerPrefs.SetInt(key, value);
            else TestValues[key] = value;
        }

        internal static void Delete(string key)
        {
            if (TestValues == null) PlayerPrefs.DeleteKey(key);
            else TestValues.Remove(key);
        }
#else
        internal static bool HasKey(string key) => PlayerPrefs.HasKey(key);
        internal static string GetString(string key, string fallback = null) =>
            PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : fallback;
        internal static int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        internal static void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        internal static void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        internal static void Delete(string key) => PlayerPrefs.DeleteKey(key);
#endif

        internal static void Save()
        {
#if UNITY_EDITOR
            if (TestValues != null) return;
#endif
            PlayerPrefs.Save();
        }
    }
}
