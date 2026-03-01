using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PNP_Mugshot.Utils
{
    public static class FileNameSanitizer
    {
        private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();
        private static readonly Regex TraversalPattern = new Regex(@"\.\.", RegexOptions.Compiled);

        /// <summary>
        /// Strips invalid filesystem characters and prevents path traversal.
        /// Returns a safe folder/file name component.
        /// </summary>
        public static string Sanitize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name cannot be empty or whitespace.", nameof(name));

            string sanitized = TraversalPattern.Replace(name, "_");
            sanitized = new string(sanitized.Where(c => !InvalidChars.Contains(c)).ToArray());
            sanitized = sanitized.Trim().Trim('.');

            if (string.IsNullOrWhiteSpace(sanitized))
                throw new ArgumentException("Name contains only invalid characters.", nameof(name));

            return sanitized;
        }

        public static bool IsValid(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            try
            {
                Sanitize(name);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
