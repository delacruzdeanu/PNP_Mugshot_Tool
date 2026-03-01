using System;
using System.IO;

namespace PNP_Mugshot
{
    internal static class Constants
    {
        public const int PortraitAspectWidth = 5;
        public const int PortraitAspectHeight = 7;
        public const double PortraitAspectRatio = (double)PortraitAspectWidth / PortraitAspectHeight;

        public const int SlotCount = 4;
        public const string ImageExtension = ".png";

        public static readonly string DefaultStoragePath =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "MugshotApp",
                "Suspects");
    }
}
