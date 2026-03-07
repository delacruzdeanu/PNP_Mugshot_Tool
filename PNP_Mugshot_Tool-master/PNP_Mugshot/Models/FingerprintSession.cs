using System;
using System.Drawing;
using System.Linq;

namespace PNP_Mugshot.Models
{
    public class FingerprintSession
    {
        private readonly FingerprintData[] _slots = new FingerprintData[FingerprintTypeExtensions.AllTypes.Length];

        public event EventHandler SlotChanged;

        public FingerprintSession()
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new FingerprintData();
        }

        public FingerprintData GetData(FingerprintType slot)
        {
            return _slots[(int)slot];
        }

        public Bitmap GetImage(FingerprintType slot)
        {
            return _slots[(int)slot].Image;
        }

        public void SetImage(FingerprintType slot, Bitmap image, string base64 = null, FingerprintScanMetadata metadata = null)
        {
            var data = _slots[(int)slot];
            data.Image?.Dispose();
            data.Image = image;
            data.ImageBase64 = base64;
            data.Metadata = metadata;
            data.State = FingerprintState.Success;
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearImage(FingerprintType slot)
        {
            var data = _slots[(int)slot];
            data.Image?.Dispose();
            data.Image = null;
            data.ImageBase64 = null;
            data.Template = null;
            data.Metadata = null;
            data.State = FingerprintState.Idle;
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool HasImage(FingerprintType slot)
        {
            return _slots[(int)slot].Image != null;
        }

        public bool AllSlotsFilled
        {
            get { return _slots.All(s => s.Image != null); }
        }

        public bool AnySlotFilled
        {
            get { return _slots.Any(s => s.Image != null); }
        }

        public void SetState(FingerprintType slot, FingerprintState state)
        {
            _slots[(int)slot].State = state;
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearAll()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Dispose();
                _slots[i] = new FingerprintData();
            }
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }

        public void MarkAllSaved()
        {
            foreach (var data in _slots)
            {
                if (data.Image != null)
                    data.State = FingerprintState.Saved;
            }
            SlotChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
