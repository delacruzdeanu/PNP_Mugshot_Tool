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
        private IFingerprintService _fingerprintService;
        private PersonalInfoPanel _personalInfoPanel;
        private ArrestDetailsPanel _arrestDetailsPanel;

        private ShotType _currentShotType = ShotType.Front;
        private string _storagePath;

        private IList<CameraDeviceInfo> _cameraDevices;
        private Dictionary<ShotType, PictureBox> _placeholderMap;
        private Bitmap _lastCapturedFrame;

        private Button[] _tabButtons;

        public SAMS()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
        }

        private void SAMS_Load(object sender, EventArgs e)
        {
            _storagePath = Constants.DefaultStoragePath;
            lblStoragePath.Text = Constants.UI.StoragePathLabelPrefix + _storagePath;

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

            InitializePersonalInfoPanel();
            InitializeArrestDetailsPanel();
            InitializeCameraService();
            SetCurrentShotType(ShotType.Front);
            HighlightActiveBox();
        }

        private void InitializePersonalInfoPanel()
        {
            _fingerprintService = CreateFingerprintService();
            string personalInfoPath = Constants.DefaultPersonalInfoPath;

            _personalInfoPanel = new PersonalInfoPanel(_storageService, personalInfoPath)
            {
                Dock = DockStyle.Fill
            };

            _personalInfoPanel.ExportPdfRequested += OnExportPdfRequested;
            _personalInfoPanel.ExportDocxRequested += OnExportDocxRequested;
            _personalInfoPanel.PrintRequested += OnPrintRequested;

            panelPersonalInfo.Controls.Add(_personalInfoPanel);
        }

        private void InitializeArrestDetailsPanel()
        {
            _arrestDetailsPanel = new ArrestDetailsPanel
            {
                Dock = DockStyle.Fill
            };

            _arrestDetailsPanel.ExportPdfRequested += OnExportPdfRequested;
            _arrestDetailsPanel.ExportDocxRequested += OnExportDocxRequested;
            _arrestDetailsPanel.PrintRequested += OnPrintRequested;

            panelArrestDetails.Controls.Clear();
            panelArrestDetails.Controls.Add(_arrestDetailsPanel);
        }

        private IFingerprintService CreateFingerprintService()
        {
            try
            {
                var service = new WinBioFingerprintService();
                var devices = service.ListDevices();

                if (devices != null && devices.Count > 0)
                    System.Diagnostics.Debug.WriteLine(
                        $"[SAMS] WinBio fingerprint service ready ({devices.Count} device(s))");
                else
                    System.Diagnostics.Debug.WriteLine(
                        "[SAMS] WinBio initialized but no fingerprint readers detected yet");

                return service;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[SAMS] WinBio fingerprint service initialization failed: {ex.Message}");
                MessageBox.Show(
                    "Failed to initialize the fingerprint scanner service.\n\n" +
                    "Ensure your fingerprint reader is connected.\n\n" +
                    "Error: " + ex.Message,
                    "Fingerprint Scanner Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return null;
            }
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
                    MessageBox.Show(Constants.UI.Messages.NoCamera,
                        Constants.UI.Messages.NoCameraTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error initializing camera: " + ex.Message,
                    Constants.UI.Messages.CameraErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    Constants.UI.Messages.CameraErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===================== Capture Flow =====================

        private void btnCapture_Click(object sender, EventArgs e)
        {
            if (pbLiveFeed.Image == null)
            {
                MessageBox.Show(Constants.UI.Messages.NoFeed,
                    Constants.UI.Messages.NoFeedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            _personalInfoPanel?.SetMugshotImage(slot, image);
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

                MessageBox.Show(string.Format(Constants.UI.Messages.SavedSuccess, savedFolder),
                    Constants.UI.Messages.SavedTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearSession();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to save mugshots: " + ex.Message,
                    Constants.UI.Messages.SaveErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    lblStoragePath.Text = Constants.UI.StoragePathLabelPrefix + _storagePath;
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
                btn.BackColor = (btn == activeBtn) ? Constants.UI.TabActive : Constants.UI.TabDefault;
        }

        // ===================== Export / Print =====================

        private void OnExportPdfRequested(object sender, EventArgs e)
        {
            var personInfo = _personalInfoPanel.GetPersonInfo();
            var arrestInfo = _arrestDetailsPanel.GetArrestInfo();

            var errors = Services.FormValidator.Validate(personInfo);
            if (errors.Count > 0)
            {
                _personalInfoPanel.HighlightFields(GetFieldNames(errors));
                _personalInfoPanel.ShowToast("Please fill required fields before exporting.", true);
                return;
            }
            _personalInfoPanel.ClearHighlights();

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = Constants.Form.PdfFilter;
                sfd.FileName = BuildExportFilename(personInfo, ".pdf");
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        Services.PdfExporter.Export(personInfo, arrestInfo, sfd.FileName);
                        MessageBox.Show("PDF saved to:\n" + sfd.FileName, "Export Complete",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("PDF export failed: " + ex.Message, "Export Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnExportDocxRequested(object sender, EventArgs e)
        {
            var personInfo = _personalInfoPanel.GetPersonInfo();
            var arrestInfo = _arrestDetailsPanel.GetArrestInfo();

            var errors = Services.FormValidator.Validate(personInfo);
            if (errors.Count > 0)
            {
                _personalInfoPanel.HighlightFields(GetFieldNames(errors));
                _personalInfoPanel.ShowToast("Please fill required fields before exporting.", true);
                return;
            }
            _personalInfoPanel.ClearHighlights();

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = Constants.Form.DocxFilter;
                sfd.FileName = BuildExportFilename(personInfo, ".docx");
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        Services.DocxExporter.Export(personInfo, arrestInfo, sfd.FileName);
                        MessageBox.Show("DOCX saved to:\n" + sfd.FileName, "Export Complete",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("DOCX export failed: " + ex.Message, "Export Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnPrintRequested(object sender, EventArgs e)
        {
            var personInfo = _personalInfoPanel.GetPersonInfo();
            var arrestInfo = _arrestDetailsPanel.GetArrestInfo();

            var errors = Services.FormValidator.Validate(personInfo);
            if (errors.Count > 0)
            {
                _personalInfoPanel.HighlightFields(GetFieldNames(errors));
                _personalInfoPanel.ShowToast("Please fill required fields before printing.", true);
                return;
            }
            _personalInfoPanel.ClearHighlights();

            try
            {
                Services.FormPrinter.Print(personInfo, arrestInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Print failed: " + ex.Message, "Print Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string BuildExportFilename(PersonInfo info, string extension)
        {
            string name = ((info.LastName ?? "") + "_" + (info.FirstName ?? "")).Trim('_');
            if (string.IsNullOrEmpty(name)) name = "FGF_Form";
            return name + extension;
        }

        private static IEnumerable<string> GetFieldNames(List<Services.ValidationError> errors)
        {
            foreach (var err in errors)
                yield return err.FieldName;
        }

        // ===================== Form Lifecycle =====================

        private void SAMS_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cameraService?.Stop();
            _cameraService?.Dispose();
            _fingerprintService?.Dispose();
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
                        Constants.UI.Messages.CameraErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
