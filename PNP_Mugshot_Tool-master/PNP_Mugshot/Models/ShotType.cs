using System;
using System.Collections.Generic;

namespace PNP_Mugshot.Models
{
    public enum ShotType
    {
        Front = 0,
        SideLeft = 1,
        SideRight = 2,
        WholeBody = 3
    }

    public static class ShotTypeExtensions
    {
        private static readonly Dictionary<ShotType, string> DisplayNames = new Dictionary<ShotType, string>
        {
            { ShotType.Front, "Front" },
            { ShotType.SideLeft, "Side-left" },
            { ShotType.SideRight, "Side-right" },
            { ShotType.WholeBody, "Whole body" }
        };

        private static readonly Dictionary<ShotType, string> FilenameSuffixes = new Dictionary<ShotType, string>
        {
            { ShotType.Front, "front" },
            { ShotType.SideLeft, "side-left" },
            { ShotType.SideRight, "side-right" },
            { ShotType.WholeBody, "whole-body" }
        };

        public static string ToDisplayName(this ShotType shotType)
        {
            return DisplayNames[shotType];
        }

        public static string ToFilenameSuffix(this ShotType shotType)
        {
            return FilenameSuffixes[shotType];
        }

        public static readonly ShotType[] AllTypes =
        {
            ShotType.Front,
            ShotType.SideLeft,
            ShotType.SideRight,
            ShotType.WholeBody
        };
    }
}
