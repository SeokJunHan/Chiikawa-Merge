using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
#endif

namespace UsagiGame
{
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
#else
        internal static bool HasKey(string key) => PlayerPrefs.HasKey(key);
        internal static string GetString(string key, string fallback = null) =>
            PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : fallback;
        internal static int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        internal static void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        internal static void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        internal static void Delete(string key) => PlayerPrefs.DeleteKey(key);
#endif

        internal static void Save() => PlayerPrefs.Save();
    }
}
