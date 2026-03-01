using System;
using System.Drawing;
using System.Linq;

namespace PNP_Mugshot.Models
{
    public class CaptureSession
    {
        private readonly Bitmap[] _slots = new Bitmap[ShotTypeExtensions.AllTypes.Length];
        private readonly bool[] _dirty = new bool[ShotTypeExtensions.AllTypes.Length];

        public event EventHandler SlotChanged;

        public Bitmap GetImage(ShotType slot)
        {
            return _slots[(int)slot];
        }

        public void SetImage(ShotType slot, Bitmap image)
        {
            var index = (int)slot;
            _slots[index]?.Dispose();
            _slots[index] = image;
            _dirty[index] = true;
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearImage(ShotType slot)
        {
            var index = (int)slot;
            _slots[index]?.Dispose();
            _slots[index] = null;
            _dirty[index] = false;
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool HasImage(ShotType slot)
        {
            return _slots[(int)slot] != null;
        }

        public bool AllSlotsFilled
        {
            get { return _slots.All(s => s != null); }
        }

        public bool AnySlotFilled
        {
            get { return _slots.Any(s => s != null); }
        }

        /// <summary>
        /// Returns the next empty slot in sequence order, or null if all are filled.
        /// </summary>
        public ShotType? NextRequiredSlot()
        {
            foreach (var type in ShotTypeExtensions.AllTypes)
            {
                if (_slots[(int)type] == null)
                    return type;
            }
            return null;
        }

        /// <summary>
        /// Returns the next required slot after the given slot, wrapping around.
        /// Skips filled slots. Returns null if all are filled.
        /// </summary>
        public ShotType? NextRequiredSlotAfter(ShotType current)
        {
            int start = (int)current + 1;
            for (int i = 0; i < ShotTypeExtensions.AllTypes.Length; i++)
            {
                int idx = (start + i) % ShotTypeExtensions.AllTypes.Length;
                if (_slots[idx] == null)
                    return ShotTypeExtensions.AllTypes[idx];
            }
            return null;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i]?.Dispose();
                _slots[i] = null;
                _dirty[i] = false;
            }
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public Bitmap[] GetAllImages()
        {
            return (Bitmap[])_slots.Clone();
        }
    }
}
