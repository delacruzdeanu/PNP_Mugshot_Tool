using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using PNP_Mugshot;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;

namespace PNP_Mugshot.UI
{
    public class PersonalInfoPanel : UserControl
    {
        private readonly IFingerprintService _fingerprintService;
        private readonly StorageService _storageService;
        private readonly FingerprintSession _fingerprintSession = new FingerprintSession();

        private readonly Dictionary<FingerprintType, FingerprintPlaceholderControl> _placeholders
            = new Dictionary<FingerprintType, FingerprintPlaceholderControl>();

        private readonly Dictionary<string, TextBox> _fields = new Dictionary<string, TextBox>();

        private ComboBox _cmbDevice;
        private Button _btnRefreshDevices;
        private List<FingerprintDeviceInfo> _deviceList = new List<FingerprintDeviceInfo>();
        private Button _btnSave;
        private Button _btnClear;
        private Label _lblToast;
        private Timer _toastTimer;
        private string _storagePath;

        private static readonly Color HeaderColor = Color.FromArgb(30, 30, 80);
        private static readonly Color FieldLabelColor = Color.FromArgb(50, 50, 50);

        public PersonalInfoPanel(IFingerprintService fingerprintService, StorageService storageService, string storagePath)
        {
            _fingerprintService = fingerprintService;
            _storageService = storageService;
            _storagePath = storagePath;

            this.DoubleBuffered = true;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.AutoScroll = true;

            _toastTimer = new Timer { Interval = 3000 };
            _toastTimer.Tick += (s, e) =>
            {
                if (_lblToast != null)
                    _lblToast.Visible = false;
                _toastTimer.Stop();
            };

            BuildLayout();
        }

        public string StoragePath
        {
            get => _storagePath;
            set => _storagePath = value;
        }

        private void BuildLayout()
        {
            var outerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(12)
            };

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 5,
                MinimumSize = new Size(640, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // header
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // form fields
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // fingerprint section
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // toast
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // buttons

            root.Controls.Add(BuildFormHeader(), 0, 0);
            root.Controls.Add(BuildFormFields(), 0, 1);
            root.Controls.Add(BuildFingerprintSection(), 0, 2);
            root.Controls.Add(BuildToastLabel(), 0, 3);
            root.Controls.Add(BuildButtonBar(), 0, 4);

            outerPanel.Controls.Add(root);
            this.Controls.Add(outerPanel);

            void UpdateRootWidth()
            {
                if (root.Parent != null)
                    root.Width = Math.Max(root.MinimumSize.Width, root.Parent.ClientSize.Width - 24);
            }
            outerPanel.Resize += (s, e) => UpdateRootWidth();
            UpdateRootWidth();
        }

        private Control BuildFormHeader()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 4, 0, 4) };

            var lbl = new Label
            {
                Text = "C1          PNP PERSONAL INFORMATION FORM",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = HeaderColor,
                TextAlign = ContentAlignment.MiddleLeft
            };
            lbl.AccessibleName = "Form header";
            panel.Controls.Add(lbl);

            var border = new Panel { Dock = DockStyle.Bottom, Height = 2, BackColor = HeaderColor };
            panel.Controls.Add(border);

            return panel;
        }

        private Control BuildFormFields()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                Padding = new Padding(0, 6, 0, 6)
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));

            int row = 0;
            AddFieldRow(tlp, row, "PNP Control No.", "PnpControlNumber", 1, 3);
            AddFieldRow(tlp, row, "Classification", "Classification", 5, 1);
            row++;

            AddFieldRow(tlp, row, "Last Name", "LastName", 1, 1);
            AddFieldRow(tlp, row, "First Name", "FirstName", 3, 1);
            AddFieldRow(tlp, row, "Middle Name", "MiddleName", 5, 1);
            row++;

            AddFieldRow(tlp, row, "Nick Name", "NickName", 1, 1);
            AddFieldRow(tlp, row, "Bar Code Nr", "BarCodeNr", 3, 3);
            row++;

            AddFieldRow(tlp, row, "Address", "Address", 1, 5);
            row++;

            AddFieldRow(tlp, row, "Date of Birth", "DateOfBirth", 1, 1);
            AddFieldRow(tlp, row, "Sex", "Sex", 3, 1);
            AddFieldRow(tlp, row, "Place of Birth", "PlaceOfBirth", 5, 1);
            row++;

            AddFieldRow(tlp, row, "Citizenship", "Citizenship", 1, 1);
            AddFieldRow(tlp, row, "Occupation", "Occupation", 3, 1);
            AddFieldRow(tlp, row, "FPC", "Fpc", 5, 1);
            row++;

            AddFieldRow(tlp, row, "Build", "Build", 1, 1);
            AddFieldRow(tlp, row, "Blood Type", "BloodType", 3, 1);
            AddFieldRow(tlp, row, "REF", "Ref", 5, 1);
            row++;

            AddFieldRow(tlp, row, "Police Station", "PoliceStation", 1, 1);
            AddFieldRow(tlp, row, "Arrest Nr", "ArrestNr", 3, 1);
            AddFieldRow(tlp, row, "Barcode Number", "BarcodeNumber", 5, 1);
            row++;

            tlp.RowCount = row;
            for (int r = 0; r < row; r++)
                tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

            return tlp;
        }

        private void AddFieldRow(TableLayoutPanel tlp, int row, string label, string fieldKey, int col, int colSpan)
        {
            if (col == 1 || !tlp.Controls.ContainsKey("lbl_row_" + row))
            {
                var lbl = new Label
                {
                    Text = label + ":",
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = FieldLabelColor,
                    TextAlign = ContentAlignment.MiddleRight,
                    Padding = new Padding(0, 0, 4, 0),
                    Name = "lbl_row_" + row + "_" + col
                };
                lbl.AccessibleName = label;

                int labelCol = col - 1;
                if (labelCol >= 0)
                    tlp.Controls.Add(lbl, labelCol, row);
            }
            else
            {
                var lbl = new Label
                {
                    Text = label + ":",
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = FieldLabelColor,
                    TextAlign = ContentAlignment.MiddleRight,
                    Padding = new Padding(0, 0, 4, 0)
                };
                lbl.AccessibleName = label;
                tlp.Controls.Add(lbl, col - 1, row);
            }

            var txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F),
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Name = "txt_" + fieldKey
            };
            txt.AccessibleName = label;
            tlp.Controls.Add(txt, col, row);
            if (colSpan > 1)
                tlp.SetColumnSpan(txt, colSpan);

            _fields[fieldKey] = txt;
        }

        private Control BuildFingerprintSection()
        {
            const int PlaceholderWidth = 100;
            int placeholderHeight = (int)(PlaceholderWidth / Constants.FingerprintPlaceholderAspectRatio);
            int rowHeight = placeholderHeight + 76;
            int sectionHeight = 26 + 2 + 36 + (rowHeight * 2) + 12;

            var container = new Panel
            {
                Dock = DockStyle.Top,
                Height = sectionHeight,
                Padding = new Padding(0, 8, 0, 0)
            };

            var sectionLabel = new Label
            {
                Text = "FINGERPRINTS",
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = HeaderColor,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 0, 0, 4)
            };
            sectionLabel.AccessibleName = "Fingerprints section";

            var divider = new Panel { Dock = DockStyle.Top, Height = 2, BackColor = HeaderColor };

            var deviceBar = BuildDeviceSelector();

            var fpLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = FingerprintTypeExtensions.FingersPerHand,
                RowCount = 2,
                Padding = new Padding(0, 6, 0, 0)
            };
            for (int c = 0; c < FingerprintTypeExtensions.FingersPerHand; c++)
                fpLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            fpLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            fpLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));

            for (int i = 0; i < FingerprintTypeExtensions.AllTypes.Length; i++)
            {
                var fpType = FingerprintTypeExtensions.AllTypes[i];
                int row = i / FingerprintTypeExtensions.FingersPerHand;
                int col = i % FingerprintTypeExtensions.FingersPerHand;

                var placeholder = new FingerprintPlaceholderControl
                {
                    Dock = DockStyle.Fill,
                    Title = fpType.ToDisplayName(),
                    FingerprintSlot = fpType,
                    Margin = new Padding(3)
                };
                placeholder.AccessibleName = fpType.ToDisplayName() + " fingerprint";
                placeholder.ScanRequested += OnPlaceholderScanRequested;
                placeholder.ImageChanged += OnPlaceholderImageChanged;
                placeholder.ImageCleared += OnPlaceholderImageCleared;

                _placeholders[fpType] = placeholder;
                fpLayout.Controls.Add(placeholder, col, row);
            }

            container.Controls.Add(fpLayout);
            container.Controls.Add(deviceBar);
            container.Controls.Add(divider);
            container.Controls.Add(sectionLabel);

            RefreshDeviceList();

            return container;
        }

        private Panel BuildDeviceSelector()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblDevice = new Label
            {
                Text = "Scanner:",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = FieldLabelColor,
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Left
            };
            lblDevice.AccessibleName = "Scanner device label";

            _cmbDevice = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };
            _cmbDevice.AccessibleName = "Select fingerprint scanner";

            _btnRefreshDevices = new Button
            {
                Text = "Refresh",
                Dock = DockStyle.Right,
                Width = 80,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnRefreshDevices.FlatAppearance.BorderSize = 0;
            _btnRefreshDevices.AccessibleName = "Refresh scanner list";
            _btnRefreshDevices.Click += (s, e) => RefreshDeviceList();

            bar.Controls.Add(_cmbDevice);
            bar.Controls.Add(_btnRefreshDevices);
            bar.Controls.Add(lblDevice);

            return bar;
        }

        private void RefreshDeviceList()
        {
            _cmbDevice.Items.Clear();
            _deviceList = new List<FingerprintDeviceInfo>();

            if (_fingerprintService == null)
            {
                _cmbDevice.Items.Add("Fingerprint service not available");
                _cmbDevice.SelectedIndex = 0;
                ShowToast("Fingerprint service failed to initialize. Reconnect the reader and restart.", isError: true);
                return;
            }

            try
            {
                _deviceList = _fingerprintService.ListDevices() ?? new List<FingerprintDeviceInfo>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PersonalInfoPanel] Failed to list devices: {ex}");
                _deviceList = new List<FingerprintDeviceInfo>();
            }

            foreach (var dev in _deviceList)
                _cmbDevice.Items.Add(dev.Name + " (" + dev.DeviceId + ")");

            if (_deviceList.Count > 0)
            {
                _cmbDevice.SelectedIndex = 0;
                ShowToast("Fingerprint scanner detected.", isError: false);
            }
            else
            {
                _cmbDevice.Items.Add("No fingerprint readers detected");
                _cmbDevice.SelectedIndex = 0;
                ShowToast("No fingerprint reader detected. Connect the U.are.U 4500 and click Refresh.", isError: true);
            }
        }

        private string GetSelectedDeviceId()
        {
            if (_cmbDevice.SelectedIndex >= 0 && _cmbDevice.SelectedIndex < _deviceList.Count)
                return _deviceList[_cmbDevice.SelectedIndex].DeviceId;

            return null;
        }

        private Control BuildToastLabel()
        {
            _lblToast = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false,
                AutoSize = false
            };
            return _lblToast;
        }

        private Control BuildButtonBar()
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 50,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 6, 0, 6)
            };

            _btnSave = new Button
            {
                Text = "SAVE",
                Size = new Size(100, 38),
                BackColor = Color.ForestGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnSave.FlatAppearance.BorderSize = 0;
            _btnSave.AccessibleName = "Save personal information";
            _btnSave.Click += BtnSave_Click;

            _btnClear = new Button
            {
                Text = "CLEAR",
                Size = new Size(100, 38),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(8, 0, 0, 0)
            };
            _btnClear.FlatAppearance.BorderSize = 0;
            _btnClear.AccessibleName = "Clear all fields";
            _btnClear.Click += BtnClear_Click;

            panel.Controls.Add(_btnSave);
            panel.Controls.Add(_btnClear);
            return panel;
        }

        private async void OnPlaceholderScanRequested(object sender, EventArgs e)
        {
            var placeholder = (FingerprintPlaceholderControl)sender;
            var fpType = placeholder.FingerprintSlot;

            if (!CanStartScan())
            {
                placeholder.State = FingerprintState.Error;
                ShowToast("No fingerprint reader detected. Connect the U.are.U 4500 and click Refresh.", isError: true);
                return;
            }

            placeholder.State = FingerprintState.Ready;

            string deviceId = GetSelectedDeviceId();
            if (string.IsNullOrEmpty(deviceId))
            {
                ShowToast("No fingerprint scanner selected. Click Refresh to detect devices.", isError: true);
                placeholder.State = FingerprintState.Error;
                return;
            }

            placeholder.State = FingerprintState.Scanning;

            try
            {
                var result = await _fingerprintService.StartScanAsync(deviceId);

                if (result?.Image != null)
                {
                    placeholder.SetImage(result.Image);
                    _fingerprintSession.SetImage(fpType, (Bitmap)result.Image.Clone(),
                        result.ImageBase64, result.Metadata);
                    ShowToast(fpType.ToDisplayName() + " captured successfully.", isError: false);
                }
                else
                {
                    placeholder.State = FingerprintState.Error;
                    ShowToast("Scan returned no image. Try again.", isError: true);
                }
            }
            catch (OperationCanceledException)
            {
                placeholder.State = FingerprintState.Idle;
                Debug.WriteLine($"[PersonalInfoPanel] Scan cancelled for {fpType}");
            }
            catch (Exception ex)
            {
                placeholder.State = FingerprintState.Error;
                ShowToast(BuildScanErrorMessage(ex), isError: true);
                Debug.WriteLine($"[PersonalInfoPanel] Scan error for {fpType}: {ex}");
            }
        }

        private bool CanStartScan()
        {
            return _fingerprintService != null
                && _deviceList.Count > 0
                && _cmbDevice.SelectedIndex >= 0;
        }

        private string BuildScanErrorMessage(Exception ex)
        {
            if (ex is TimeoutException)
                return "Scan timed out. Place finger firmly on the reader and retry.";
            if (ex is InvalidOperationException)
                return ex.Message;
            return "Fingerprint scan failed: " + ex.Message;
        }

        private void OnPlaceholderImageChanged(object sender, Bitmap image)
        {
            var placeholder = (FingerprintPlaceholderControl)sender;
            var fpType = placeholder.FingerprintSlot;

            if (image != null)
                _fingerprintSession.SetImage(fpType, (Bitmap)image.Clone());
        }

        private void OnPlaceholderImageCleared(object sender, EventArgs e)
        {
            var placeholder = (FingerprintPlaceholderControl)sender;
            _fingerprintSession.ClearImage(placeholder.FingerprintSlot);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var personInfo = CollectPersonInfo();

            if (string.IsNullOrWhiteSpace(personInfo.LastName) && string.IsNullOrWhiteSpace(personInfo.FirstName))
            {
                ShowToast("At least Last Name or First Name is required.", isError: true);
                return;
            }

            try
            {
                string name = BuildSaveName(personInfo);
                _storageService.EnsureBaseDirectoryExists(_storagePath);
                string savedFolder = _storageService.SavePersonalInfo(personInfo, _fingerprintSession, _storagePath);

                _fingerprintSession.MarkAllSaved();
                foreach (var kvp in _placeholders)
                {
                    if (_fingerprintSession.HasImage(kvp.Key))
                        kvp.Value.State = FingerprintState.Saved;
                }

                ShowToast("Saved to: " + savedFolder, isError: false);
            }
            catch (Exception ex)
            {
                ShowToast("Save failed: " + ex.Message, isError: true);
                Debug.WriteLine($"[PersonalInfoPanel] Save error: {ex}");
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            foreach (var kvp in _fields)
                kvp.Value.Text = string.Empty;

            foreach (var kvp in _placeholders)
                kvp.Value.ClearImage();

            _fingerprintSession.ClearAll();
            ShowToast("All fields cleared.", isError: false);
        }

        private PersonInfo CollectPersonInfo()
        {
            return new PersonInfo
            {
                PnpControlNumber = GetField("PnpControlNumber"),
                Classification = GetField("Classification"),
                LastName = GetField("LastName"),
                FirstName = GetField("FirstName"),
                MiddleName = GetField("MiddleName"),
                NickName = GetField("NickName"),
                BarCodeNr = GetField("BarCodeNr"),
                Address = GetField("Address"),
                DateOfBirth = ParseDate(GetField("DateOfBirth")),
                Sex = GetField("Sex"),
                PlaceOfBirth = GetField("PlaceOfBirth"),
                Citizenship = GetField("Citizenship"),
                Occupation = GetField("Occupation"),
                Fpc = GetField("Fpc"),
                Build = GetField("Build"),
                BloodType = GetField("BloodType"),
                Ref = GetField("Ref"),
                PoliceStation = GetField("PoliceStation"),
                ArrestNr = GetField("ArrestNr"),
                BarcodeNumber = GetField("BarcodeNumber")
            };
        }

        private string GetField(string key)
        {
            return _fields.ContainsKey(key) ? _fields[key].Text.Trim() : string.Empty;
        }

        private static DateTime? ParseDate(string text)
        {
            if (DateTime.TryParse(text, out DateTime result))
                return result;
            return null;
        }

        private static string BuildSaveName(PersonInfo info)
        {
            string name = (info.LastName + " " + info.FirstName).Trim();
            return string.IsNullOrEmpty(name) ? "Unknown" : name;
        }

        private void ShowToast(string message, bool isError)
        {
            if (_lblToast == null || _toastTimer == null)
                return;

            _toastTimer.Stop();
            _lblToast.Text = message;
            _lblToast.ForeColor = Color.White;
            _lblToast.BackColor = isError ? Color.FromArgb(200, 50, 50) : Color.FromArgb(50, 150, 50);
            _lblToast.Visible = true;
            _toastTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toastTimer?.Stop();
                _toastTimer?.Dispose();
                _fingerprintSession?.ClearAll();
            }
            base.Dispose(disposing);
        }
    }
}
