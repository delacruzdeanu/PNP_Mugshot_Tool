using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using PNP_Mugshot.Models;
using PNP_Mugshot.Utils;

namespace PNP_Mugshot.Services
{
    public class StorageService
    {
        /// <summary>
        /// Saves all four capture images atomically to a suspect folder.
        /// Creates a temp folder, writes all files, then renames to final path.
        /// Rolls back on any failure.
        /// </summary>
        public string SaveSuspect(CaptureSession session, string suspectName, string basePath)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));
            if (!session.AllSlotsFilled)
                throw new InvalidOperationException("All four capture slots must be filled before saving.");

            string safeName = FileNameSanitizer.Sanitize(suspectName);
            string finalFolder = Path.Combine(basePath, safeName);

            if (Directory.Exists(finalFolder))
            {
                string timestamp = DateTime.Now.ToString(Constants.FolderTimestampFormat);
                finalFolder = Path.Combine(basePath, safeName + "_" + timestamp);
            }

            string tempFolder = Path.Combine(basePath, Constants.TempFolderPrefix + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempFolder);

                foreach (var shotType in ShotTypeExtensions.AllTypes)
                {
                    var original = session.GetImage(shotType);
                    string filename = safeName + Constants.FilenameSeparator + shotType.ToFilenameSuffix() + Constants.ImageExtension;
                    string filePath = Path.Combine(tempFolder, filename);

                    using (var cropped = ImageUtils.CropToPortrait(original))
                    {
                        cropped.Save(filePath, ImageFormat.Png);
                    }
                }

                Directory.Move(tempFolder, finalFolder);
                return finalFolder;
            }
            catch
            {
                TryDeleteDirectory(tempFolder);
                throw;
            }
        }

        public string SavePersonalInfo(PersonInfo info, FingerprintSession fingerprints, string basePath)
        {
            if (info == null)
                throw new ArgumentNullException(nameof(info));

            string safeName = FileNameSanitizer.Sanitize(
                ((info.LastName ?? "") + "_" + (info.FirstName ?? "")).Trim('_'));

            if (string.IsNullOrWhiteSpace(safeName))
                safeName = Constants.UnknownFolderName;

            string finalFolder = Path.Combine(basePath, safeName);
            if (Directory.Exists(finalFolder))
            {
                string timestamp = DateTime.Now.ToString(Constants.FolderTimestampFormat);
                finalFolder = Path.Combine(basePath, safeName + "_" + timestamp);
            }

            string tempFolder = Path.Combine(basePath, Constants.TempFolderPrefix + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempFolder);

                string jsonPath = Path.Combine(tempFolder, Constants.PersonInfoJsonFilename);
                WritePersonInfoJson(info, jsonPath);

                if (fingerprints != null)
                {
                    foreach (var fpType in FingerprintTypeExtensions.AllTypes)
                    {
                        var image = fingerprints.GetImage(fpType);
                        if (image == null) continue;

                        string filename = fpType.ToFilenameSuffix() + Constants.ImageExtension;
                        string filePath = Path.Combine(tempFolder, filename);
                        image.Save(filePath, ImageFormat.Png);
                    }
                }

                Directory.Move(tempFolder, finalFolder);
                return finalFolder;
            }
            catch
            {
                TryDeleteDirectory(tempFolder);
                throw;
            }
        }

        public void EnsureBaseDirectoryExists(string basePath)
        {
            if (!Directory.Exists(basePath))
                Directory.CreateDirectory(basePath);
        }

        private static void WritePersonInfoJson(PersonInfo info, string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"pnpControlNumber\": {JsonEscape(info.PnpControlNumber)},");
            sb.AppendLine($"  \"classification\": {JsonEscape(info.Classification)},");
            sb.AppendLine($"  \"lastName\": {JsonEscape(info.LastName)},");
            sb.AppendLine($"  \"firstName\": {JsonEscape(info.FirstName)},");
            sb.AppendLine($"  \"middleName\": {JsonEscape(info.MiddleName)},");
            sb.AppendLine($"  \"nickName\": {JsonEscape(info.NickName)},");
            sb.AppendLine($"  \"barCodeNr\": {JsonEscape(info.BarCodeNr)},");
            sb.AppendLine($"  \"address\": {JsonEscape(info.Address)},");
            sb.AppendLine($"  \"dateOfBirth\": {JsonEscape(info.DateOfBirth?.ToString("yyyy-MM-dd"))},");
            sb.AppendLine($"  \"sex\": {JsonEscape(info.Sex)},");
            sb.AppendLine($"  \"placeOfBirth\": {JsonEscape(info.PlaceOfBirth)},");
            sb.AppendLine($"  \"citizenship\": {JsonEscape(info.Citizenship)},");
            sb.AppendLine($"  \"occupation\": {JsonEscape(info.Occupation)},");
            sb.AppendLine($"  \"fpc\": {JsonEscape(info.Fpc)},");
            sb.AppendLine($"  \"build\": {JsonEscape(info.Build)},");
            sb.AppendLine($"  \"bloodType\": {JsonEscape(info.BloodType)},");
            sb.AppendLine($"  \"ref\": {JsonEscape(info.Ref)},");
            sb.AppendLine($"  \"policeStation\": {JsonEscape(info.PoliceStation)},");
            sb.AppendLine($"  \"arrestNr\": {JsonEscape(info.ArrestNr)},");
            sb.AppendLine($"  \"barcodeNumber\": {JsonEscape(info.BarcodeNumber)}");
            sb.AppendLine("}");

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string JsonEscape(string value)
        {
            if (value == null) return "null";
            return "\"" + value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t") + "\"";
        }

        private static void TryDeleteDirectory(string path)
        {
            if (!Directory.Exists(path)) return;
            try { Directory.Delete(path, true); }
            catch { /* Best-effort cleanup */ }
        }
    }
}
