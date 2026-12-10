// System
using System;
using System.Globalization;

// GUPS - AntiCheat
using GUPS.AntiCheat.Protected.Storage.Prefs;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Persists the last trusted UTC instant so a later launch can compare the device clock with it.
    /// </summary>
    internal static class DeviceTimeStore
    {
        /// <summary>
        /// PlayerPrefs key for the packed record.
        /// </summary>
        private const String Key = "GUPS.AntiCheat.DeviceTime.TrustedUtc";

        /// <summary>
        /// A saved trusted instant and the boot-clock sample taken with it.
        /// </summary>
        internal struct Record
        {
            /// <summary>
            /// The trusted UTC instant at save time.
            /// </summary>
            public DateTime Utc;

            /// <summary>
            /// Whether <see cref="Utc"/> came from a successful internet read.
            /// </summary>
            public bool ServerResolved;

            /// <summary>
            /// Boot-clock seconds at save time, when <see cref="HasBoot"/> is <c>true</c>.
            /// </summary>
            public double BootSeconds;

            /// <summary>
            /// Whether a boot-time clock was available when the record was saved.
            /// </summary>
            public bool HasBoot;
        }

        /// <summary>
        /// Packs a record into the stored string form.
        /// </summary>
        /// <param name="_Record">The record to pack.</param>
        /// <returns>The packed string.</returns>
        internal static String Format(Record _Record)
        {
            return _Record.Utc.Ticks.ToString(CultureInfo.InvariantCulture)
                + "|"
                + (_Record.ServerResolved ? "1" : "0")
                + "|"
                + _Record.BootSeconds.ToString("G17", CultureInfo.InvariantCulture)
                + "|"
                + (_Record.HasBoot ? "1" : "0");
        }

        /// <summary>
        /// Reads a record from the stored string form.
        /// </summary>
        /// <param name="_Value">The packed string.</param>
        /// <param name="_Record">Receives the record.</param>
        /// <returns><c>true</c> when the string held a valid record.</returns>
        internal static bool TryParse(String _Value, out Record _Record)
        {
            _Record = default;

            if (String.IsNullOrEmpty(_Value))
            {
                return false;
            }

            String[] var_Parts = _Value.Split('|');

            if (var_Parts.Length != 4)
            {
                return false;
            }

            if (!Int64.TryParse(var_Parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out long var_Ticks))
            {
                return false;
            }

            if (var_Ticks < DateTime.MinValue.Ticks || var_Ticks > DateTime.MaxValue.Ticks)
            {
                return false;
            }

            if (var_Parts[1] != "0" && var_Parts[1] != "1")
            {
                return false;
            }

            if (!Double.TryParse(var_Parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double var_Boot))
            {
                return false;
            }

            if (Double.IsNaN(var_Boot) || Double.IsInfinity(var_Boot))
            {
                return false;
            }

            if (var_Parts[3] != "0" && var_Parts[3] != "1")
            {
                return false;
            }

            _Record = new Record
            {
                Utc = new DateTime(var_Ticks, DateTimeKind.Utc),
                ServerResolved = var_Parts[1] == "1",
                BootSeconds = var_Boot,
                HasBoot = var_Parts[3] == "1"
            };

            return true;
        }

        /// <summary>
        /// Loads the saved record, if any.
        /// </summary>
        /// <param name="_Record">Receives the record.</param>
        /// <returns><c>true</c> when a valid record was stored.</returns>
        public static bool TryLoad(out Record _Record)
        {
            _Record = default;

            try
            {
                if (!ProtectedPlayerPrefs.HasKey(Key))
                {
                    return false;
                }

                return TryParse(ProtectedPlayerPrefs.GetString(Key), out _Record);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Stores <paramref name="_Record"/> and flushes it to disk.
        /// </summary>
        /// <param name="_Record">The record to store.</param>
        public static void Save(Record _Record)
        {
            try
            {
                ProtectedPlayerPrefs.SetString(Key, Format(_Record));
                ProtectedPlayerPrefs.Save();
            }
            catch (Exception)
            {
                // A failed write leaves the previous record in place.
            }
        }
    }
}
