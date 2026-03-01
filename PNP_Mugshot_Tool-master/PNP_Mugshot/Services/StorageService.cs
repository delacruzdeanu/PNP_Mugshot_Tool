using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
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
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                finalFolder = Path.Combine(basePath, safeName + "_" + timestamp);
            }

            string tempFolder = Path.Combine(basePath, ".tmp_" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempFolder);

                foreach (var shotType in ShotTypeExtensions.AllTypes)
                {
                    var original = session.GetImage(shotType);
                    string filename = safeName + "-" + shotType.ToFilenameSuffix() + Constants.ImageExtension;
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
                if (Directory.Exists(tempFolder))
                {
                    try
                    {
                        Directory.Delete(tempFolder, true);
                    }
                    catch
                    {
                        // Best-effort cleanup
                    }
                }

                throw;
            }
        }

        public void EnsureBaseDirectoryExists(string basePath)
        {
            if (!Directory.Exists(basePath))
                Directory.CreateDirectory(basePath);
        }
    }
}
