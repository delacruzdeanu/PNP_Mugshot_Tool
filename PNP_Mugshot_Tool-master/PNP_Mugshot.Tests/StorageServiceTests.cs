using System;
using System.Drawing;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class StorageServiceTests
    {
        private StorageService _service;
        private string _testBasePath;

        [TestInitialize]
        public void Setup()
        {
            _service = new StorageService();
            _testBasePath = Path.Combine(Path.GetTempPath(), "MugshotTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testBasePath);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_testBasePath))
                Directory.Delete(_testBasePath, true);
        }

        private CaptureSession CreateFullSession()
        {
            var session = new CaptureSession();
            foreach (var type in ShotTypeExtensions.AllTypes)
                session.SetImage(type, new Bitmap(200, 260));
            return session;
        }

        [TestMethod]
        public void SaveSuspect_CreatesFolderWithCorrectFiles()
        {
            using (var session = CreateFullSession())
            {
                string folder = _service.SaveSuspect(session, "Test Suspect", _testBasePath);

                Assert.IsTrue(Directory.Exists(folder));
                Assert.IsTrue(File.Exists(Path.Combine(folder, "Test Suspect-front.png")));
                Assert.IsTrue(File.Exists(Path.Combine(folder, "Test Suspect-side-left.png")));
                Assert.IsTrue(File.Exists(Path.Combine(folder, "Test Suspect-side-right.png")));
                Assert.IsTrue(File.Exists(Path.Combine(folder, "Test Suspect-whole-body.png")));
            }
        }

        [TestMethod]
        public void SaveSuspect_ImagesAreCroppedTo5x7()
        {
            using (var session = CreateFullSession())
            {
                string folder = _service.SaveSuspect(session, "SizeCheck", _testBasePath);

                string frontPath = Path.Combine(folder, "SizeCheck-front.png");
                using (var img = Image.FromFile(frontPath))
                {
                    double ratio = (double)img.Width / img.Height;
                    Assert.AreEqual(Constants.PortraitAspectRatio, ratio, 0.02,
                        "Saved image should have a 5:7 aspect ratio");
                }
            }
        }

        [TestMethod]
        public void SaveSuspect_DuplicateName_AppendsTimestamp()
        {
            using (var session = CreateFullSession())
            {
                string folder1 = _service.SaveSuspect(session, "Dupe", _testBasePath);
                Assert.IsTrue(Directory.Exists(folder1));

                string folder2 = _service.SaveSuspect(session, "Dupe", _testBasePath);
                Assert.IsTrue(Directory.Exists(folder2));
                Assert.AreNotEqual(folder1, folder2);
            }
        }

        [TestMethod]
        [ExpectedException(typeof(InvalidOperationException))]
        public void SaveSuspect_IncompleteSessions_Throws()
        {
            var session = new CaptureSession();
            session.SetImage(ShotType.Front, new Bitmap(10, 10));

            _service.SaveSuspect(session, "Incomplete", _testBasePath);
        }

        [TestMethod]
        public void SaveSuspect_RollsBackOnFailure()
        {
            using (var session = CreateFullSession())
            {
                string invalidPath = Path.Combine(_testBasePath, new string('X', 300));

                try
                {
                    _service.SaveSuspect(session, "Fail", invalidPath);
                    Assert.Fail("Should have thrown");
                }
                catch
                {
                    // Temp folder should be cleaned up
                    var dirs = Directory.GetDirectories(_testBasePath, ".tmp_*");
                    Assert.AreEqual(0, dirs.Length, "Temp folder was not cleaned up");
                }
            }
        }

        [TestMethod]
        public void EnsureBaseDirectoryExists_CreatesDir()
        {
            string newPath = Path.Combine(_testBasePath, "SubDir", "Nested");
            _service.EnsureBaseDirectoryExists(newPath);
            Assert.IsTrue(Directory.Exists(newPath));
        }
    }
}
