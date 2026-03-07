using System;
using System.Drawing;
using PNP_Mugshot.Config;

namespace PNP_Mugshot
{
    internal static class Constants
    {
        public const int PortraitAspectWidth = 5;
        public const int PortraitAspectHeight = 7;
        public const double PortraitAspectRatio = (double)PortraitAspectWidth / PortraitAspectHeight;

        public const int SlotCount = 4;
        public const string ImageExtension = ".png";

        public const int FingerprintPlaceholderAspectWidth = 4;
        public const int FingerprintPlaceholderAspectHeight = 6;
        public static readonly double FingerprintPlaceholderAspectRatio =
            (double)FingerprintPlaceholderAspectWidth / FingerprintPlaceholderAspectHeight;

        public static long MaxFingerprintFileSizeBytes => AppConfig.MaxFingerprintFileSizeBytes;
        public static int FingerprintScanTimeoutMs => AppConfig.FingerprintScanTimeoutMs;
        public static readonly string[] AllowedImageExtensions = { ".png", ".jpg", ".jpeg" };

        public static string DefaultStoragePath => AppConfig.DefaultStoragePath;
        public static string DefaultPersonalInfoPath => AppConfig.DefaultPersonalInfoPath;

        public const string TempFolderPrefix = ".tmp_";
        public const string PersonInfoJsonFilename = "person_info.json";
        public const string UnknownFolderName = "Unknown";
        public const string FolderTimestampFormat = "yyyyMMdd_HHmmss";
        public const string FilenameSeparator = "-";

        public static class UI
        {
            public const string StoragePathLabelPrefix = "Save to: ";
            public const string CurrentShotLabelPrefix = "Current: ";
            public const string FolderBrowserDescription = "Select folder for mugshot storage";

            public static readonly Color TabDefault = Color.FromArgb(20, 30, 80);
            public static readonly Color TabActive = Color.FromArgb(50, 70, 140);

            public static class Messages
            {
                public const string NoCamera = "No webcam found. Please connect a camera and restart.";
                public const string NoCameraTitle = "No Camera";
                public const string CameraErrorTitle = "Camera Error";
                public const string NoFeed = "No camera feed available. Please select a camera.";
                public const string NoFeedTitle = "No Feed";
                public const string InvalidName = "Please enter a valid suspect name (no special path characters).";
                public const string InvalidNameTitle = "Invalid Name";
                public const string IncompleteSlots = "All four capture slots must be filled before saving.";
                public const string IncompleteTitle = "Incomplete";
                public const string SavedSuccess = "Mugshots saved successfully to:\n{0}";
                public const string SavedTitle = "Saved";
                public const string SaveErrorTitle = "Save Error";
            }
        }
    }
}
