using System.Collections.Generic;

namespace PNP_Mugshot.Models
{
    public enum FingerprintType
    {
        RightThumb = 0,
        RightIndex = 1,
        RightMiddle = 2,
        RightRing = 3,
        RightLittle = 4,
        LeftThumb = 5,
        LeftIndex = 6,
        LeftMiddle = 7,
        LeftRing = 8,
        LeftLittle = 9
    }

    public static class FingerprintTypeExtensions
    {
        private static readonly Dictionary<FingerprintType, string> DisplayNames = new Dictionary<FingerprintType, string>
        {
            { FingerprintType.RightThumb, "Right Thumb" },
            { FingerprintType.RightIndex, "Right Index" },
            { FingerprintType.RightMiddle, "Right Middle" },
            { FingerprintType.RightRing, "Right Ring" },
            { FingerprintType.RightLittle, "Right Little" },
            { FingerprintType.LeftThumb, "Left Thumb" },
            { FingerprintType.LeftIndex, "Left Index" },
            { FingerprintType.LeftMiddle, "Left Middle" },
            { FingerprintType.LeftRing, "Left Ring" },
            { FingerprintType.LeftLittle, "Left Little" }
        };

        private static readonly Dictionary<FingerprintType, string> FilenameSuffixes = new Dictionary<FingerprintType, string>
        {
            { FingerprintType.RightThumb, "right_thumb" },
            { FingerprintType.RightIndex, "right_index" },
            { FingerprintType.RightMiddle, "right_middle" },
            { FingerprintType.RightRing, "right_ring" },
            { FingerprintType.RightLittle, "right_little" },
            { FingerprintType.LeftThumb, "left_thumb" },
            { FingerprintType.LeftIndex, "left_index" },
            { FingerprintType.LeftMiddle, "left_middle" },
            { FingerprintType.LeftRing, "left_ring" },
            { FingerprintType.LeftLittle, "left_little" }
        };

        public static string ToDisplayName(this FingerprintType type)
        {
            return DisplayNames[type];
        }

        public static string ToFilenameSuffix(this FingerprintType type)
        {
            return FilenameSuffixes[type];
        }

        public static readonly FingerprintType[] AllTypes =
        {
            FingerprintType.RightThumb,
            FingerprintType.RightIndex,
            FingerprintType.RightMiddle,
            FingerprintType.RightRing,
            FingerprintType.RightLittle,
            FingerprintType.LeftThumb,
            FingerprintType.LeftIndex,
            FingerprintType.LeftMiddle,
            FingerprintType.LeftRing,
            FingerprintType.LeftLittle
        };

        public const int FingerCount = 10;
        public const int FingersPerHand = 5;
    }
}
