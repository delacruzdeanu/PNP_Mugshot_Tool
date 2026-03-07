using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class FingerprintSessionTests
    {
        private FingerprintSession _session;

        [TestInitialize]
        public void Setup()
        {
            _session = new FingerprintSession();
        }

        [TestMethod]
        public void NewSession_AllSlotsEmpty()
        {
            Assert.IsFalse(_session.AllSlotsFilled);
            Assert.IsFalse(_session.AnySlotFilled);
        }

        [TestMethod]
        public void SetImage_MarksSlotFilled()
        {
            _session.SetImage(FingerprintType.LeftThumb, new Bitmap(10, 10));

            Assert.IsTrue(_session.HasImage(FingerprintType.LeftThumb));
            Assert.IsFalse(_session.HasImage(FingerprintType.RightThumb));
            Assert.IsTrue(_session.AnySlotFilled);
            Assert.IsFalse(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void SetImage_SetsSuccessState()
        {
            _session.SetImage(FingerprintType.LeftThumb, new Bitmap(10, 10));

            Assert.AreEqual(FingerprintState.Success, _session.GetData(FingerprintType.LeftThumb).State);
        }

        [TestMethod]
        public void AllSlotsFilled_WhenAllTen()
        {
            foreach (var type in FingerprintTypeExtensions.AllTypes)
                _session.SetImage(type, new Bitmap(10, 10));

            Assert.IsTrue(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void ClearImage_RemovesSlotAndResetsState()
        {
            _session.SetImage(FingerprintType.RightRing, new Bitmap(10, 10));
            _session.ClearImage(FingerprintType.RightRing);

            Assert.IsFalse(_session.HasImage(FingerprintType.RightRing));
            Assert.AreEqual(FingerprintState.Idle, _session.GetData(FingerprintType.RightRing).State);
        }

        [TestMethod]
        public void ClearAll_ResetsEverything()
        {
            foreach (var type in FingerprintTypeExtensions.AllTypes)
                _session.SetImage(type, new Bitmap(10, 10));

            _session.ClearAll();

            Assert.IsFalse(_session.AnySlotFilled);
            Assert.IsFalse(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void SetState_UpdatesSlotState()
        {
            _session.SetState(FingerprintType.LeftIndex, FingerprintState.Scanning);

            Assert.AreEqual(FingerprintState.Scanning, _session.GetData(FingerprintType.LeftIndex).State);
        }

        [TestMethod]
        public void MarkAllSaved_SetsFilledSlotsToSaved()
        {
            _session.SetImage(FingerprintType.LeftThumb, new Bitmap(10, 10));
            _session.SetImage(FingerprintType.RightThumb, new Bitmap(10, 10));
            _session.MarkAllSaved();

            Assert.AreEqual(FingerprintState.Saved, _session.GetData(FingerprintType.LeftThumb).State);
            Assert.AreEqual(FingerprintState.Saved, _session.GetData(FingerprintType.RightThumb).State);
            Assert.AreEqual(FingerprintState.Idle, _session.GetData(FingerprintType.LeftIndex).State);
        }

        [TestMethod]
        public void SlotChanged_EventFires()
        {
            bool fired = false;
            _session.SlotChanged += (s, e) => fired = true;

            _session.SetImage(FingerprintType.LeftThumb, new Bitmap(10, 10));
            Assert.IsTrue(fired);
        }

        [TestMethod]
        public void SetImage_StoresBase64AndMetadata()
        {
            var metadata = new FingerprintScanMetadata
            {
                DeviceName = "TestDevice",
                Quality = 90
            };

            _session.SetImage(FingerprintType.RightIndex, new Bitmap(10, 10),
                "data:image/png;base64,abc123", metadata);

            var data = _session.GetData(FingerprintType.RightIndex);
            Assert.AreEqual("data:image/png;base64,abc123", data.ImageBase64);
            Assert.AreEqual("TestDevice", data.Metadata.DeviceName);
            Assert.AreEqual(90, data.Metadata.Quality);
        }
    }
}
