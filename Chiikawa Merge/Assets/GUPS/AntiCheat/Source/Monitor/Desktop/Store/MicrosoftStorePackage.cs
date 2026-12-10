// System
using System;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Desktop;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

namespace GUPS.AntiCheat.Monitor.Desktop.Store
{
    /// <summary>
    /// Reads whether the current process is a Microsoft Store package.
    /// </summary>
    /// <remarks>
    /// Store origin includes games installed by the Microsoft Store and by Xbox Game Pass for PC. Sideloaded packages
    /// (developer signed, unsigned, line-of-business) are reported as not from the Store. Any API failure is reported
    /// the same way, so the classifier falls back to <see cref="EDesktopAppStore.Unknown"/>.
    /// </remarks>
    internal static class MicrosoftStorePackage
    {
        /// <summary>
        /// Returns <c>true</c> when this process has package identity and Windows reports
        /// <c>PackageOrigin.Store</c>.
        /// </summary>
        /// <returns><c>false</c> on non-Windows platforms and on every failure.</returns>
        public static bool IsInstalledFromStore()
        {
            try
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                return IsStoreOrigin();
#else
                return false;
#endif
            }
            catch (Exception)
            {
                return false;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN

        private const int ErrorSuccess = 0;
        private const int ErrorInsufficientBuffer = 122;
        private const int AppModelErrorNoPackage = 15700;

        /// <summary>
        /// <c>PackageOrigin.Store</c>. Other origins are not the Microsoft Store.
        /// </summary>
        private const int PackageOriginStore = 3;

        private const uint MaxPackageNameLength = 1024;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetStagedPackageOrigin(string packageFullName, out int origin);

        private static bool IsStoreOrigin()
        {
            uint var_Length = 0;
            int var_Result = GetCurrentPackageFullName(ref var_Length, IntPtr.Zero);
            if (var_Result == AppModelErrorNoPackage)
            {
                return false;
            }

            if (var_Length == 0 || var_Length > MaxPackageNameLength)
            {
                return false;
            }

            if (var_Result != ErrorInsufficientBuffer && var_Result != ErrorSuccess)
            {
                return false;
            }

            IntPtr var_Buffer = Marshal.AllocHGlobal(checked((int)var_Length * sizeof(char)));
            try
            {
                var_Result = GetCurrentPackageFullName(ref var_Length, var_Buffer);
                if (var_Result != ErrorSuccess)
                {
                    return false;
                }

                String var_FullName = Marshal.PtrToStringUni(var_Buffer);
                if (String.IsNullOrEmpty(var_FullName))
                {
                    return false;
                }

                int var_Origin;
                if (GetStagedPackageOrigin(var_FullName, out var_Origin) != ErrorSuccess)
                {
                    return false;
                }

                return var_Origin == PackageOriginStore;
            }
            finally
            {
                Marshal.FreeHGlobal(var_Buffer);
            }
        }

#endif
    }
}
