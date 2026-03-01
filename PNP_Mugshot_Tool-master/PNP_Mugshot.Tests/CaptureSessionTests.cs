using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class CaptureSessionTests
    {
        private CaptureSession _session;

        [TestInitialize]
        public void Setup()
        {
            _session = new CaptureSession();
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
            _session.SetImage(ShotType.Front, new Bitmap(10, 10));
            Assert.IsTrue(_session.HasImage(ShotType.Front));
            Assert.IsFalse(_session.HasImage(ShotType.SideLeft));
            Assert.IsTrue(_session.AnySlotFilled);
            Assert.IsFalse(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void AllSlotsFilled_WhenAllFour()
        {
            foreach (var type in ShotTypeExtensions.AllTypes)
                _session.SetImage(type, new Bitmap(10, 10));

            Assert.IsTrue(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void NextRequiredSlot_ReturnsFirstEmpty()
        {
            Assert.AreEqual(ShotType.Front, _session.NextRequiredSlot());

            _session.SetImage(ShotType.Front, new Bitmap(10, 10));
            Assert.AreEqual(ShotType.SideLeft, _session.NextRequiredSlot());

            _session.SetImage(ShotType.SideLeft, new Bitmap(10, 10));
            Assert.AreEqual(ShotType.SideRight, _session.NextRequiredSlot());
        }

        [TestMethod]
        public void NextRequiredSlot_ReturnsNull_WhenAllFilled()
        {
            foreach (var type in ShotTypeExtensions.AllTypes)
                _session.SetImage(type, new Bitmap(10, 10));

            Assert.IsNull(_session.NextRequiredSlot());
        }

        [TestMethod]
        public void NextRequiredSlotAfter_WrapsAround()
        {
            _session.SetImage(ShotType.Front, new Bitmap(10, 10));
            _session.SetImage(ShotType.SideLeft, new Bitmap(10, 10));

            var next = _session.NextRequiredSlotAfter(ShotType.SideLeft);
            Assert.AreEqual(ShotType.SideRight, next);
        }

        [TestMethod]
        public void ClearImage_RemovesSlot()
        {
            _session.SetImage(ShotType.Front, new Bitmap(10, 10));
            _session.ClearImage(ShotType.Front);

            Assert.IsFalse(_session.HasImage(ShotType.Front));
        }

        [TestMethod]
        public void ClearAll_ResetsEverything()
        {
            foreach (var type in ShotTypeExtensions.AllTypes)
                _session.SetImage(type, new Bitmap(10, 10));

            _session.ClearAll();

            Assert.IsFalse(_session.AnySlotFilled);
            Assert.IsFalse(_session.AllSlotsFilled);
        }

        [TestMethod]
        public void SlotChanged_EventFires()
        {
            bool fired = false;
            _session.SlotChanged += (s, e) => fired = true;

            _session.SetImage(ShotType.Front, new Bitmap(10, 10));
            Assert.IsTrue(fired);
        }
    }
}
