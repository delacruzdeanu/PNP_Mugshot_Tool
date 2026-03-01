using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;
using PNP_Mugshot.UI;
using PNP_Mugshot.Utils;

namespace PNP_Mugshot
{
    public partial class SAMS : Form
    {
        private ICameraService _cameraService;
        private readonly StorageService _storageService = new StorageService();
        private readonly CaptureSession _session = new CaptureSession();

        private ShotType _currentShotType = ShotType.Front;
        private string _storagePath;

        private IList<CameraDeviceInfo> _cameraDevices;
        private Dictionary<ShotType, PictureBox> _placeholderMap;
        private Bitmap _lastCapturedFrame;

        private static readonly Color TabDefault = Color.FromArgb(20, 30, 80);
        private static readonly Color TabActive = Color.FromArgb(50, 70, 140);
        private Button[] _tabButtons;

        public SAMS()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
        }

        private void SAMS_Load(object sender, EventArgs e)
        {
            _storagePath = Constants.DefaultStoragePath;
            lblStoragePath.Text = "Save to: " + _storagePath;

            _placeholderMap = new Dictionary<ShotType, PictureBox>
            {
                { ShotType.Front, pbFront },
                { ShotType.SideLeft, pbSideLeft },
                { ShotType.SideRight, pbSideRight },
                { ShotType.WholeBody, pbWholeBody }
            };

            _session.SlotChanged += (s, ev) => UpdateSaveButtonState();

            _tabButtons = new[] { btnTabDashboard, btnTabPersonalInfo, btnTabArrestDetails, btnTabSupportCenter };
            SetActiveTab(btnTabDashboard, panelCenter, panelRight);

            InitializeCameraService();
            SetCurrentShotType(ShotType.Front);
            HighlightActiveBox();
        }

        private void InitializeCameraService()
        {
            try
            {
                _cameraService = new CameraService();
                _cameraService.FrameReceived += OnFrameReceived;

                _cameraDevices = _cameraService.GetAvailableDevices();
                cmbCameraSelector.Items.Clear();

                foreach (var device in _cameraDevices)
                    cmbCameraSelector.Items.Add(device.Name);

                if (cmbCameraSelector.Items.Count > 0)
                    cmbCameraSelector.SelectedIndex = 0;
                else
                    MessageBox.Show("No webcam found. Please connect a camera and restart.",
                        "No Camera", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error initializing camera: " + ex.Message,
                    "Camera Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFrameReceived(object sender, Bitmap frame)
        {
            try
            {
                pbLiveFeed.Invoke((MethodInvoker)delegate
                {
                    pbLiveFeed.Image?.Dispose();
                    pbLiveFeed.Image = frame;
                });
            }
            catch
            {
                frame?.Dispose();
            }
        }

        private void cmbCameraSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbCameraSelector.SelectedIndex < 0 || _cameraDevices == null)
                return;

            try
            {
                _cameraService.Start(_cameraDevices[cmbCameraSelector.SelectedIndex].MonikerString);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to start camera: " + ex.Message,
                    "Camera Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===================== Capture Flow =====================

        private void btnCapture_Click(object sender, EventArgs e)
        {
            if (pbLiveFeed.Image == null)
            {
                MessageBox.Show("No camera feed available. Please select a camera.",
                    "No Feed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var rawFrame = (Bitmap)pbLiveFeed.Image.Clone())
            {
                _lastCapturedFrame = ImageUtils.CropToPortrait(rawFrame);
            }

            using (var confirmForm = new CaptureConfirmForm((Bitmap)_lastCapturedFrame.Clone()))
            {
                var result = confirmForm.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    AssignCaptureToSlot(_currentShotType, _lastCapturedFrame);
                    _lastCapturedFrame = null;
                    AdvanceToNextSlot();
                }
                else
                {
                    _lastCapturedFrame?.Dispose();
                    _lastCapturedFrame = null;
                }
            }
        }

        private void btnRetake_Click(object sender, EventArgs e)
        {
            if (_session.HasImage(_currentShotType))
            {
                _session.ClearImage(_currentShotType);
                UpdatePlaceholderDisplay(_currentShotType);
                HighlightActiveBox();
            }
        }

        private void btnRotate_Click(object sender, EventArgs e)
        {
            if (!_session.HasImage(_currentShotType))
                return;

            var current = _session.GetImage(_currentShotType);
            var rotated = ImageUtils.Rotate90(current);
            _session.SetImage(_currentShotType, rotated);
            UpdatePlaceholderDisplay(_currentShotType);
        }

        private void AssignCaptureToSlot(ShotType slot, Bitmap image)
        {
            _session.SetImage(slot, (Bitmap)image.Clone());
            UpdatePlaceholderDisplay(slot);
            HighlightActiveBox();
        }

        private void AdvanceToNextSlot()
        {
            var next = _session.NextRequiredSlotAfter(_currentShotType);
            if (next.HasValue)
                SetCurrentShotType(next.Value);
            else if (!_session.AllSlotsFilled)
            {
                var first = _session.NextRequiredSlot();
                if (first.HasValue)
                    SetCurrentShotType(first.Value);
            }

            HighlightActiveBox();
        }

        // ===================== Placeholder Clicks =====================

        private void pbPlaceholder_Click(object sender, EventArgs e)
        {
            var pb = (PictureBox)sender;
            var shotType = GetShotTypeFromPictureBox(pb);

            if (!_session.HasImage(shotType))
            {
                SetCurrentShotType(shotType);
                HighlightActiveBox();
                return;
            }

            using (var editor = new ImageEditorForm(_session.GetImage(shotType)))
            {
                var result = editor.ShowDialog(this);

                if (result == DialogResult.OK && editor.ResultImage != null)
                {
                    _session.SetImage(shotType, editor.ResultImage);
                    UpdatePlaceholderDisplay(shotType);
                }
                else if (result == DialogResult.Retry)
                {
                    _session.ClearImage(shotType);
                    UpdatePlaceholderDisplay(shotType);
                    SetCurrentShotType(shotType);
                    HighlightActiveBox();
                }
            }
        }

        private ShotType GetShotTypeFromPictureBox(PictureBox pb)
        {
            foreach (var kvp in _placeholderMap)
            {
                if (kvp.Value == pb)
                    return kvp.Key;
            }
            return ShotType.Front;
        }

        // ===================== Save =====================

        private void btnSaveSuspect_Click(object sender, EventArgs e)
        {
            string name = txtSuspectFileName.Text.Trim();

            if (!FileNameSanitizer.IsValid(name))
            {
                MessageBox.Show("Please enter a valid suspect name (no special path characters).",
                    "Invalid Name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_session.AllSlotsFilled)
            {
                MessageBox.Show("All four capture slots must be filled before saving.",
                    "Incomplete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _storageService.EnsureBaseDirectoryExists(_storagePath);
                string savedFolder = _storageService.SaveSuspect(_session, name, _storagePath);

                MessageBox.Show("Mugshots saved successfully to:\n" + savedFolder,
                    "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearSession();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save mugshots: " + ex.Message,
                    "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===================== Clear =====================

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearSession();
        }

        private void ClearSession()
        {
            _session.ClearAll();
            txtSuspectFileName.Text = string.Empty;

            foreach (var kvp in _placeholderMap)
                UpdatePlaceholderDisplay(kvp.Key);

            SetCurrentShotType(ShotType.Front);
            HighlightActiveBox();
        }

        // ===================== Storage Path =====================

        private void btnChangeStoragePath_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select folder for mugshot storage";
                dialog.SelectedPath = _storagePath;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _storagePath = dialog.SelectedPath;
                    lblStoragePath.Text = "Save to: " + _storagePath;
                }
            }
        }

        // ===================== UI Helpers =====================

        private void SetCurrentShotType(ShotType type)
        {
            _currentShotType = type;
            lblShotType.Text = "Current: " + type.ToDisplayName();
            btnRetake.Enabled = _session.HasImage(type);
        }

        private void UpdatePlaceholderDisplay(ShotType type)
        {
            var pb = _placeholderMap[type];
            var image = _session.GetImage(type);

            pb.Image?.Dispose();
            pb.Image = image != null ? (Bitmap)image.Clone() : null;
        }

        private void HighlightActiveBox()
        {
            foreach (var kvp in _placeholderMap)
            {
                bool isActive = kvp.Key == _currentShotType;
                kvp.Value.BorderStyle = isActive ? BorderStyle.Fixed3D : BorderStyle.FixedSingle;
                kvp.Value.BackColor = isActive ? Color.DarkGray : Color.WhiteSmoke;
            }
        }

        private void UpdateSaveButtonState()
        {
            if (btnSaveSuspect.InvokeRequired)
            {
                btnSaveSuspect.Invoke((MethodInvoker)UpdateSaveButtonState);
                return;
            }

            bool nameValid = !string.IsNullOrWhiteSpace(txtSuspectFileName.Text)
                && FileNameSanitizer.IsValid(txtSuspectFileName.Text.Trim());
            btnSaveSuspect.Enabled = _session.AllSlotsFilled && nameValid;
            btnRetake.Enabled = _session.HasImage(_currentShotType);
        }

        private void txtSuspectFileName_TextChanged(object sender, EventArgs e)
        {
            UpdateSaveButtonState();
        }

        // ===================== Tab Navigation =====================

        private void btnTab_Click(object sender, EventArgs e)
        {
            var btn = (Button)sender;

            if (btn == btnTabDashboard)
                SetActiveTab(btn, panelCenter, panelRight);
            else if (btn == btnTabPersonalInfo)
                SetActiveTab(btn, panelPersonalInfo);
            else if (btn == btnTabArrestDetails)
                SetActiveTab(btn, panelArrestDetails);
            else if (btn == btnTabSupportCenter)
                SetActiveTab(btn, panelSupportCenter);
        }

        private void SetActiveTab(Button activeBtn, params Panel[] visiblePanels)
        {
            var allContentPanels = new Panel[] { panelCenter, panelRight, panelPersonalInfo, panelArrestDetails, panelSupportCenter };

            foreach (var panel in allContentPanels)
                panel.Visible = false;

            foreach (var panel in visiblePanels)
                panel.Visible = true;

            foreach (var btn in _tabButtons)
                btn.BackColor = (btn == activeBtn) ? TabActive : TabDefault;
        }

        // ===================== Form Lifecycle =====================

        private void SAMS_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cameraService?.Stop();
            _cameraService?.Dispose();
            _session.ClearAll();
        }

        public void StartSelectedCamera()
        {
            if (cmbCameraSelector.SelectedIndex >= 0 && _cameraDevices != null)
            {
                try
                {
                    _cameraService.Start(_cameraDevices[cmbCameraSelector.SelectedIndex].MonikerString);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to restart camera: " + ex.Message,
                        "Camera Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
