using System;
using System.Configuration;
using System.IO;

namespace PNP_Mugshot.Config
{
    /// <summary>
    /// Central configuration for the application. Reads from App.config appSettings
    /// with sensible defaults when keys are missing or invalid.
    /// </summary>
    public static class AppConfig
    {
        private const string KeyStoragePath = "DefaultStoragePath";
        private const string KeyPersonalInfoPath = "DefaultPersonalInfoPath";
        private const string KeyFingerprintScanTimeoutMs = "FingerprintScanTimeoutMs";
        private const string KeyMaxFingerprintFileSizeBytes = "MaxFingerprintFileSizeBytes";
        private const string KeyCameraStopTimeoutMs = "CameraStopTimeoutMs";

        private const int DefaultFingerprintScanTimeoutMs = 30000;
        private const long DefaultMaxFingerprintFileSizeBytes = 2L * 1024 * 1024;
        private const int DefaultCameraStopTimeoutMs = 2000;

        private static readonly string DefaultStoragePathValue = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "MugshotApp",
            "Suspects");

        private static readonly string DefaultPersonalInfoPathValue = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "MugshotApp",
            "PersonalInfo");

        public static string DefaultStoragePath => GetPath(KeyStoragePath, DefaultStoragePathValue);
        public static string DefaultPersonalInfoPath => GetPath(KeyPersonalInfoPath, DefaultPersonalInfoPathValue);
        public static int FingerprintScanTimeoutMs => GetInt(KeyFingerprintScanTimeoutMs, DefaultFingerprintScanTimeoutMs);
        public static long MaxFingerprintFileSizeBytes => GetLong(KeyMaxFingerprintFileSizeBytes, DefaultMaxFingerprintFileSizeBytes);
        public static int CameraStopTimeoutMs => GetInt(KeyCameraStopTimeoutMs, DefaultCameraStopTimeoutMs);

        private static string GetPath(string key, string defaultValue)
        {
            var value = GetString(key);
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
        }

        private static string GetString(string key)
        {
            try
            {
                return ConfigurationManager.AppSettings[key];
            }
            catch
            {
                return null;
            }
        }

        private static int GetInt(string key, int defaultValue)
        {
            var value = GetString(key);
            if (string.IsNullOrWhiteSpace(value)) return defaultValue;
            return int.TryParse(value, out int result) ? result : defaultValue;
        }

        private static long GetLong(string key, long defaultValue)
        {
            var value = GetString(key);
            if (string.IsNullOrWhiteSpace(value)) return defaultValue;
            return long.TryParse(value, out long result) ? result : defaultValue;
        }

    }
}
