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

        public static class FieldLimits
        {
            public const int NameField = 50;
            public const int AddressField = 150;
            public const int DateField = 20;
            public const int CodeField = 30;
            public const int GeneralField = 80;
            public const int RemarksField = 500;
        }

        public static class FieldOptions
        {
            public static readonly string[] Sex = { "Male", "Female" };

            public static readonly string[] BloodTypes =
            {
                "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
            };

            public static readonly string[] Citizenship =
            {
                "Filipino",
                "American",
                "Chinese",
                "Japanese",
                "Korean",
                "Indian",
                "Indonesian",
                "Malaysian",
                "Singaporean",
                "Thai",
                "Vietnamese",
                "Other"
            };
        }

        public const string ExportDisabledTooltip = "Please save the form first before exporting.";

        public static class Form
        {
            public const string FontFamily = "Arial";
            public const float LabelFontSize = 8f;
            public const float FieldFontSize = 9f;
            public const float HeaderFontSize = 10f;
            public const float TitleFontSize = 12f;
            public const int CellBorderWidth = 1;
            public const int SectionPadding = 4;
            public const int FieldHeight = 22;
            public const int LabelHeight = 16;
            public const int MugshotWidth = 192;
            public const int MugshotHeight = 288;

            public static readonly Color CellBorderColor = Color.Black;
            public static readonly Color FieldBackground = Color.White;
            public static readonly Color HeaderBackground = Color.FromArgb(240, 240, 240);
            public static readonly Color FormBackground = Color.White;
            public static readonly Color ValidationErrorBorder = Color.Red;
            public static readonly Color ButtonBackground = Color.FromArgb(20, 30, 80);
            public static readonly Color ButtonForeground = Color.White;

            public const string ImageFilter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp|All Files|*.*";
            public const string PdfFilter = "PDF Files|*.pdf";
            public const string DocxFilter = "Word Documents|*.docx";
            public const string MugshotPlaceholderText = "Click to Upload Photo";

            public const string Page1Title = "C1";
            public const string Page2Title = "FGF - NHQ - FPID - 2A";
            public const string Page2Revised = "Revised: April 6, 2022";
            public const string Page2Important = "IMPORTANT: (Type or print all information)";
            public const string RepublicHeader = "Republic of the Philippines";
            public const string NpcHeader = "NATIONAL POLICE COMMISSION";
            public const string PnpHeader = "PHILIPPINE NATIONAL POLICE";
            public const string ForensicHeader = "FORENSIC GROUP";
            public const string CampHeader = "Camp BGen Rafael T Crame, Quezon City";
        }

        public static class Watermark
        {
            public static string FilePath =
                @"D:\Downloads\PNP_Mugshot_Tool-master\PNP_Mugshot_Tool-master\pnnp.png";
            public static float Opacity = 0.20f;
            public static bool Enabled = true;
        }
    }
}
