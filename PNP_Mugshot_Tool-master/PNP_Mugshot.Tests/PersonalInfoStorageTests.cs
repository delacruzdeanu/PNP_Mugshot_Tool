using System;
using System.Drawing;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class PersonalInfoStorageTests
    {
        private StorageService _service;
        private string _testBasePath;

        [TestInitialize]
        public void Setup()
        {
            _service = new StorageService();
            _testBasePath = Path.Combine(Path.GetTempPath(), "PersonalInfoTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testBasePath);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_testBasePath))
                Directory.Delete(_testBasePath, true);
        }

        [TestMethod]
        public void SavePersonalInfo_CreatesJsonFile()
        {
            var info = CreateSamplePersonInfo();

            string folder = _service.SavePersonalInfo(info, null, _testBasePath);

            Assert.IsTrue(Directory.Exists(folder));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "person_info.json")));
        }

        [TestMethod]
        public void SavePersonalInfo_JsonContainsFields()
        {
            var info = CreateSamplePersonInfo();

            string folder = _service.SavePersonalInfo(info, null, _testBasePath);
            string json = File.ReadAllText(Path.Combine(folder, "person_info.json"));

            Assert.IsTrue(json.Contains("\"lastName\": \"Dela Cruz\""));
            Assert.IsTrue(json.Contains("\"firstName\": \"Juan\""));
            Assert.IsTrue(json.Contains("\"address\": \"123 Example St\""));
            Assert.IsTrue(json.Contains("\"dateOfBirth\": \"1990-01-01\""));
            Assert.IsTrue(json.Contains("\"citizenship\": \"Filipino\""));
        }

        [TestMethod]
        public void SavePersonalInfo_SavesFingerprintImages()
        {
            var info = CreateSamplePersonInfo();
            var session = new FingerprintSession();
            session.SetImage(FingerprintType.LeftThumb, new Bitmap(100, 140));
            session.SetImage(FingerprintType.RightThumb, new Bitmap(100, 140));

            string folder = _service.SavePersonalInfo(info, session, _testBasePath);

            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_thumb.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_thumb.png")));
            Assert.IsFalse(File.Exists(Path.Combine(folder, "left_index.png")));
            Assert.IsFalse(File.Exists(Path.Combine(folder, "right_index.png")));
        }

        [TestMethod]
        public void SavePersonalInfo_AllFingerprintsPresent()
        {
            var info = CreateSamplePersonInfo();
            var session = new FingerprintSession();
            foreach (var fpType in FingerprintTypeExtensions.AllTypes)
                session.SetImage(fpType, new Bitmap(100, 140));

            string folder = _service.SavePersonalInfo(info, session, _testBasePath);

            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_thumb.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_index.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_middle.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_ring.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "right_little.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_thumb.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_index.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_middle.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_ring.png")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "left_little.png")));
        }

        [TestMethod]
        public void SavePersonalInfo_DuplicateName_AppendsTimestamp()
        {
            var info = CreateSamplePersonInfo();

            string folder1 = _service.SavePersonalInfo(info, null, _testBasePath);
            string folder2 = _service.SavePersonalInfo(info, null, _testBasePath);

            Assert.IsTrue(Directory.Exists(folder1));
            Assert.IsTrue(Directory.Exists(folder2));
            Assert.AreNotEqual(folder1, folder2);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SavePersonalInfo_NullInfo_Throws()
        {
            _service.SavePersonalInfo(null, null, _testBasePath);
        }

        [TestMethod]
        public void SavePersonalInfo_EmptyName_UsesUnknown()
        {
            var info = new PersonInfo { LastName = "", FirstName = "" };

            string folder = _service.SavePersonalInfo(info, null, _testBasePath);

            Assert.IsTrue(folder.Contains("Unknown"));
        }

        private static PersonInfo CreateSamplePersonInfo()
        {
            return new PersonInfo
            {
                LastName = "Dela Cruz",
                FirstName = "Juan",
                MiddleName = "Santos",
                NickName = "Jun",
                PnpControlNumber = "PNP-2024-001",
                Classification = "C1",
                BarCodeNr = "BC123456",
                Address = "123 Example St",
                DateOfBirth = new DateTime(1990, 1, 1),
                Sex = "Male",
                PlaceOfBirth = "Manila",
                Citizenship = "Filipino",
                Occupation = "Engineer",
                Fpc = "FPC001",
                Build = "Medium",
                BloodType = "O+",
                Ref = "REF-001",
                PoliceStation = "Station 1",
                ArrestNr = "AR-001",
                BarcodeNumber = "BC-001"
            };
        }
    }
}
