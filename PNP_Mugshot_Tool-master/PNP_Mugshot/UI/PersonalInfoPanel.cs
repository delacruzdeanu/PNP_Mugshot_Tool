using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;

namespace PNP_Mugshot.UI
{
    public class PersonalInfoPanel : UserControl
    {
        private readonly StorageService _storageService;
        private readonly Dictionary<string, Control> _fields = new Dictionary<string, Control>();
        private readonly Dictionary<ShotType, PictureBox> _mugshotBoxes = new Dictionary<ShotType, PictureBox>();
        private Label _lblToast;
        private Timer _toastTimer;
        private string _storagePath;

        private bool _isSaved;
        private Button _btnExport;
        private ToolTip _exportTooltip;
        private FormData _lastSavedFormData;

        public event EventHandler ExportRequested;
        public event EventHandler PrintRequested;

        private static readonly Font LabelFont = new Font(Constants.Form.FontFamily, Constants.Form.LabelFontSize, FontStyle.Bold);
        private static readonly Font FieldFont = new Font(Constants.Form.FontFamily, Constants.Form.FieldFontSize);
        private static readonly Font HeaderFont = new Font(Constants.Form.FontFamily, Constants.Form.HeaderFontSize, FontStyle.Bold);
        private static readonly Font TitleFont = new Font(Constants.Form.FontFamily, Constants.Form.TitleFontSize, FontStyle.Bold);

        private static readonly Dictionary<string, int> FieldMaxLengths = new Dictionary<string, int>
        {
            { "PnpControlNumber", Constants.FieldLimits.CodeField },
            { "ClassBox1", 1 }, { "ClassBox2", 1 }, { "ClassBox3", 1 }, { "ClassBox4", 1 }, { "ClassBox5", 1 },
            { "LastName", Constants.FieldLimits.NameField },
            { "FirstName", Constants.FieldLimits.NameField },
            { "MiddleName", Constants.FieldLimits.NameField },
            { "NickName", Constants.FieldLimits.NameField },
            { "BarCodeNr", Constants.FieldLimits.CodeField },
            { "Address", Constants.FieldLimits.AddressField },
            { "DateOfBirth", Constants.FieldLimits.DateField },
            { "Sex", 10 },
            { "PlaceOfBirth", Constants.FieldLimits.GeneralField },
            { "Citizenship", Constants.FieldLimits.GeneralField },
            { "Occupation", Constants.FieldLimits.GeneralField },
            { "Build", Constants.FieldLimits.GeneralField },
            { "BloodType", 10 },
            { "Fpc", Constants.FieldLimits.CodeField },
            { "Ref", Constants.FieldLimits.CodeField },
            { "PoliceStation", Constants.FieldLimits.GeneralField },
            { "ArrestNr", Constants.FieldLimits.CodeField },
            { "BarcodeNumber", Constants.FieldLimits.CodeField }
        };

        public PersonalInfoPanel(StorageService storageService, string storagePath)
        {
            _storageService = storageService;
            _storagePath = storagePath;

            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            BackColor = Constants.Form.FormBackground;
            AutoScroll = true;

            _toastTimer = new Timer { Interval = 3000 };
            _toastTimer.Tick += (s, e) =>
            {
                if (_lblToast != null) _lblToast.Visible = false;
                _toastTimer.Stop();
            };

            _exportTooltip = new ToolTip();

            BuildLayout();
        }

        public string StoragePath
        {
            get => _storagePath;
            set => _storagePath = value;
        }

        public bool IsSaved => _isSaved;

        public FormData LastSavedFormData => _lastSavedFormData;

        public PersonInfo GetPersonInfo()
        {
            return new PersonInfo
            {
                PnpControlNumber = GetFieldText("PnpControlNumber"),
                ClassBox1 = GetFieldText("ClassBox1"),
                ClassBox2 = GetFieldText("ClassBox2"),
                ClassBox3 = GetFieldText("ClassBox3"),
                ClassBox4 = GetFieldText("ClassBox4"),
                ClassBox5 = GetFieldText("ClassBox5"),
                LastName = GetFieldText("LastName"),
                FirstName = GetFieldText("FirstName"),
                MiddleName = GetFieldText("MiddleName"),
                NickName = GetFieldText("NickName"),
                BarCodeNr = GetFieldText("BarCodeNr"),
                Address = GetFieldText("Address"),
                DateOfBirth = ParseDate(GetFieldText("DateOfBirth")),
                Sex = GetFieldText("Sex"),
                PlaceOfBirth = GetFieldText("PlaceOfBirth"),
                Citizenship = GetFieldText("Citizenship"),
                Occupation = GetFieldText("Occupation"),
                Fpc = GetFieldText("Fpc"),
                Build = GetFieldText("Build"),
                BloodType = GetFieldText("BloodType"),
                Ref = GetFieldText("Ref"),
                PoliceStation = GetFieldText("PoliceStation"),
                ArrestNr = GetFieldText("ArrestNr"),
                BarcodeNumber = GetFieldText("BarcodeNumber"),
                MugshotFrontPath = GetMugshotPath(ShotType.Front),
                MugshotSideLeftPath = GetMugshotPath(ShotType.SideLeft),
                MugshotSideRightPath = GetMugshotPath(ShotType.SideRight),
                MugshotWholeBodyPath = GetMugshotPath(ShotType.WholeBody)
            };
        }

        public FormData GetFormData(ArrestInfo arrest, byte[] passportPhotoBytes)
        {
            var personInfo = GetPersonInfo();
            return new FormData
            {
                Person = personInfo,
                Arrest = arrest,
                MugshotFrontBytes = GetMugshotBytes(ShotType.Front),
                MugshotSideLeftBytes = GetMugshotBytes(ShotType.SideLeft),
                MugshotSideRightBytes = GetMugshotBytes(ShotType.SideRight),
                MugshotWholeBodyBytes = GetMugshotBytes(ShotType.WholeBody),
                PassportPhotoBytes = passportPhotoBytes
            };
        }

        public void SetPersonInfo(PersonInfo info)
        {
            if (info == null) return;
            SetFieldText("PnpControlNumber", info.PnpControlNumber);
            SetFieldText("ClassBox1", info.ClassBox1);
            SetFieldText("ClassBox2", info.ClassBox2);
            SetFieldText("ClassBox3", info.ClassBox3);
            SetFieldText("ClassBox4", info.ClassBox4);
            SetFieldText("ClassBox5", info.ClassBox5);
            SetFieldText("LastName", info.LastName);
            SetFieldText("FirstName", info.FirstName);
            SetFieldText("MiddleName", info.MiddleName);
            SetFieldText("NickName", info.NickName);
            SetFieldText("BarCodeNr", info.BarCodeNr);
            SetFieldText("Address", info.Address);
            SetFieldText("DateOfBirth", info.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
            SetFieldText("Sex", info.Sex);
            SetFieldText("PlaceOfBirth", info.PlaceOfBirth);
            SetFieldText("Citizenship", info.Citizenship);
            SetFieldText("Occupation", info.Occupation);
            SetFieldText("Fpc", info.Fpc);
            SetFieldText("Build", info.Build);
            SetFieldText("BloodType", info.BloodType);
            SetFieldText("Ref", info.Ref);
            SetFieldText("PoliceStation", info.PoliceStation);
            SetFieldText("ArrestNr", info.ArrestNr);
            SetFieldText("BarcodeNumber", info.BarcodeNumber);

            LoadMugshotFromPath(ShotType.Front, info.MugshotFrontPath);
            LoadMugshotFromPath(ShotType.SideLeft, info.MugshotSideLeftPath);
            LoadMugshotFromPath(ShotType.SideRight, info.MugshotSideRightPath);
            LoadMugshotFromPath(ShotType.WholeBody, info.MugshotWholeBodyPath);
        }

        public void HighlightFields(IEnumerable<string> fieldNames)
        {
            foreach (var kvp in _fields)
            {
                SetFieldBackColor(kvp.Value, Constants.Form.FieldBackground);
            }

            foreach (var name in fieldNames)
            {
                if (_fields.ContainsKey(name))
                    SetFieldBackColor(_fields[name], Color.FromArgb(255, 220, 220));
            }
        }

        public void ClearHighlights()
        {
            foreach (var kvp in _fields)
            {
                SetFieldBackColor(kvp.Value, Constants.Form.FieldBackground);
            }
        }

        private void BuildLayout()
        {
            var outerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(16)
            };

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                MinimumSize = new Size(700, 0),
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildHeaderRow(), 0, 0);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildNameRow(), 0, 1);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildBarCodeRow(), 0, 2);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildAddressRow(), 0, 3);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildDetailsRow(), 0, 4);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildAfisRow(), 0, 5);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildMugshotSection(), 0, 6);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildBottomStub(), 0, 7);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildToastLabel(), 0, 8);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildButtonBar(), 0, 9);

            root.RowCount = 10;

            outerPanel.Controls.Add(root);
            Controls.Add(outerPanel);

            void UpdateWidth()
            {
                if (root.Parent != null)
                    root.Width = Math.Max(root.MinimumSize.Width, root.Parent.ClientSize.Width - 32);
            }
            outerPanel.Resize += (s, e) => UpdateWidth();
            UpdateWidth();
        }

        private Control BuildHeaderRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                ColumnCount = 8,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));   // C1
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));  // "PNP Control Number" label
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));   // PNP Control Number field
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));  // CLASSIFICATION label
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeHeaderLabel("C1", ContentAlignment.MiddleCenter), 0, 0);
            tlp.Controls.Add(MakeLabel("PNP Control Number"), 1, 0);
            tlp.Controls.Add(MakeField("PnpControlNumber"), 2, 0);
            tlp.Controls.Add(MakeLabel("CLASSIFICATION"), 3, 0);

            for (int i = 1; i <= 4; i++)
                tlp.Controls.Add(MakeSmallBox("ClassBox" + i), 3 + i, 0);

            return tlp;
        }

        private Control BuildNameRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                ColumnCount = 8,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeLabel("Last Name"), 0, 0);
            tlp.Controls.Add(MakeField("LastName"), 1, 0);
            tlp.Controls.Add(MakeLabel("First Name"), 2, 0);
            tlp.Controls.Add(MakeField("FirstName"), 3, 0);
            tlp.Controls.Add(MakeLabel("Middle Name"), 4, 0);
            tlp.Controls.Add(MakeField("MiddleName"), 5, 0);
            tlp.Controls.Add(MakeLabel("Nick Name"), 6, 0);
            tlp.Controls.Add(MakeField("NickName"), 7, 0);

            return tlp;
        }

        private Control BuildBarCodeRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                ColumnCount = 4,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(new Panel(), 0, 0);
            tlp.Controls.Add(MakeLabel("Bar Code Nr"), 1, 0);
            tlp.Controls.Add(MakeField("BarCodeNr"), 2, 0);

            var classBox5 = MakeSmallBox("ClassBox5");
            tlp.Controls.Add(classBox5, 3, 0);

            return tlp;
        }

        private Control BuildAddressRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                ColumnCount = 6,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 65));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeLabel("Address"), 0, 0);
            tlp.Controls.Add(MakeField("Address"), 1, 0);
            tlp.Controls.Add(MakeLabel("Date of Birth"), 2, 0);
            tlp.Controls.Add(MakeField("DateOfBirth"), 3, 0);
            tlp.Controls.Add(MakeLabel("Sex"), 4, 0);
            tlp.Controls.Add(MakeDropdown("Sex", Constants.FieldOptions.Sex, false), 5, 0);

            return tlp;
        }

        private Control BuildDetailsRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                ColumnCount = 6,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeLabel("Place of Birth"), 0, 0);
            tlp.Controls.Add(MakeField("PlaceOfBirth"), 1, 0);
            tlp.Controls.Add(MakeLabel("Citizenship"), 2, 0);
            tlp.Controls.Add(MakeDropdown("Citizenship", Constants.FieldOptions.Citizenship, true), 3, 0);
            tlp.Controls.Add(MakeLabel("Occupation"), 4, 0);
            tlp.Controls.Add(MakeField("Occupation"), 5, 0);

            return tlp;
        }

        private Control BuildAfisRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                ColumnCount = 8,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeLabel("Build"), 0, 0);
            tlp.Controls.Add(MakeField("Build"), 1, 0);
            tlp.Controls.Add(MakeLabel("Blood Type"), 2, 0);
            tlp.Controls.Add(MakeDropdown("BloodType", Constants.FieldOptions.BloodTypes, false), 3, 0);
            tlp.Controls.Add(MakeLabel("FPC"), 4, 0);
            tlp.Controls.Add(MakeField("Fpc"), 5, 0);
            tlp.Controls.Add(MakeLabel("REF"), 6, 0);
            tlp.Controls.Add(MakeField("Ref"), 7, 0);

            return tlp;
        }

        private Control BuildMugshotSection()
        {
            int pw = Constants.Form.MugshotWidth;
            int ph = Constants.Form.MugshotHeight;
            int spacing = 8;

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = ph + 40,
                ColumnCount = 4,
                RowCount = 2,
                Padding = new Padding(0, 8, 0, 8)
            };
            for (int c = 0; c < 4; c++)
                tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, ph + spacing));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

            var types = ShotTypeExtensions.AllTypes;
            for (int i = 0; i < types.Length; i++)
            {
                var shotType = types[i];

                var pb = new PictureBox
                {
                    Width = pw,
                    Height = ph,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(245, 245, 245),
                    BorderStyle = BorderStyle.None,
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Top,
                    Tag = shotType,
                    Margin = new Padding(spacing / 2)
                };
                pb.Paint += MugshotPlaceholder_Paint;
                pb.Click += MugshotPlaceholder_Click;

                _mugshotBoxes[shotType] = pb;

                var wrapper = new Panel { Dock = DockStyle.Fill };
                wrapper.Controls.Add(pb);
                wrapper.Resize += (s, e) =>
                {
                    pb.Left = Math.Max(0, (wrapper.ClientSize.Width - pw) / 2);
                };

                tlp.Controls.Add(wrapper, i, 0);

                var lbl = new Label
                {
                    Text = shotType.ToDisplayName(),
                    Font = LabelFont,
                    ForeColor = Color.DimGray,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
                tlp.Controls.Add(lbl, i, 1);
            }

            return tlp;
        }

        public void SetMugshotImage(ShotType type, Bitmap image)
        {
            if (!_mugshotBoxes.ContainsKey(type)) return;
            var pb = _mugshotBoxes[type];
            pb.Image?.Dispose();
            pb.Image = image != null ? (Bitmap)image.Clone() : null;
            pb.ImageLocation = null;
            pb.Invalidate();
            InvalidateSavedState();
        }

        private byte[] GetMugshotBytes(ShotType type)
        {
            if (!_mugshotBoxes.ContainsKey(type)) return null;
            return ImageToBytes(_mugshotBoxes[type].Image);
        }

        private string GetMugshotPath(ShotType type)
        {
            if (_mugshotBoxes.ContainsKey(type))
                return _mugshotBoxes[type].ImageLocation;
            return null;
        }

        private void LoadMugshotFromPath(ShotType type, string path)
        {
            if (string.IsNullOrEmpty(path) || !_mugshotBoxes.ContainsKey(type)) return;
            try
            {
                var pb = _mugshotBoxes[type];
                pb.Image?.Dispose();
                pb.Image = Image.FromFile(path);
                pb.ImageLocation = path;
                pb.Invalidate();
            }
            catch { }
        }

        private void MugshotPlaceholder_Paint(object sender, PaintEventArgs e)
        {
            var pb = (PictureBox)sender;
            if (pb.Image != null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var dashPen = new Pen(Color.Gray, 2) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(dashPen, 1, 1, pb.Width - 3, pb.Height - 3);

            var textRect = new Rectangle(10, pb.Height / 2 - 20, pb.Width - 20, 40);
            TextRenderer.DrawText(g, Constants.Form.MugshotPlaceholderText,
                LabelFont, textRect, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        private void MugshotPlaceholder_Click(object sender, EventArgs e)
        {
            var pb = (PictureBox)sender;
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = Constants.Form.ImageFilter;
                ofd.Title = "Select Photo";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        pb.Image?.Dispose();
                        pb.Image = Image.FromFile(ofd.FileName);
                        pb.ImageLocation = ofd.FileName;
                        pb.Invalidate();
                        InvalidateSavedState();
                    }
                    catch (Exception ex)
                    {
                        ShowToast("Failed to load image: " + ex.Message, true);
                    }
                }
            }
        }

        private Control BuildBottomStub()
        {
            var border = new Panel
            {
                Dock = DockStyle.Top,
                Height = 3,
                BackColor = Color.Black,
                Margin = new Padding(0, 8, 0, 0)
            };

            var stubContainer = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 4, 0, 0)
            };

            var row1 = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                ColumnCount = 6,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            row1.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            row1.Controls.Add(MakeLabel("Police Station"), 0, 0);
            row1.Controls.Add(MakeField("PoliceStation"), 1, 0);
            row1.Controls.Add(MakeLabel("Arrest Nr."), 2, 0);
            row1.Controls.Add(MakeField("ArrestNr"), 3, 0);
            row1.Controls.Add(MakeLabel("Barcode Number"), 4, 0);
            row1.Controls.Add(MakeField("BarcodeNumber"), 5, 0);

            var wrapper = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            wrapper.Controls.Add(row1);
            wrapper.Controls.Add(border);

            return wrapper;
        }

        private Control BuildToastLabel()
        {
            _lblToast = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font(Constants.Form.FontFamily, 9f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false,
                AutoSize = false,
                Margin = new Padding(0, 4, 0, 0)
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

            panel.Controls.Add(MakeButton("SAVE", Color.ForestGreen, BtnSave_Click));
            panel.Controls.Add(MakeButton("CLEAR", Color.Gray, BtnClear_Click));

            _btnExport = MakeButton("EXPORT", Constants.Form.ButtonBackground, BtnExport_Click);
            _btnExport.Enabled = false;
            _exportTooltip.SetToolTip(_btnExport, Constants.ExportDisabledTooltip);
            panel.Controls.Add(_btnExport);

            panel.Controls.Add(MakeButton("PRINT", Constants.Form.ButtonBackground, (s, e) => PrintRequested?.Invoke(this, EventArgs.Empty)));

            return panel;
        }

        private Button MakeButton(string text, Color backColor, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(110, 36),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(Constants.Form.FontFamily, 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4, 0, 4, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            return btn;
        }

        private Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = LabelFont,
                ForeColor = Color.Black,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(2, 0, 4, 0),
                BackColor = Constants.Form.HeaderBackground
            };
        }

        private Label MakeHeaderLabel(string text, ContentAlignment align)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = TitleFont,
                ForeColor = Color.Black,
                TextAlign = align,
                BackColor = Constants.Form.HeaderBackground
            };
        }

        private TextBox MakeField(string key)
        {
            int maxLen = FieldMaxLengths.ContainsKey(key) ? FieldMaxLengths[key] : Constants.FieldLimits.GeneralField;

            var txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = FieldFont,
                BorderStyle = BorderStyle.None,
                BackColor = Constants.Form.FieldBackground,
                MaxLength = maxLen
            };

            var fieldTooltip = new ToolTip();
            txt.TextChanged += (s, e) =>
            {
                InvalidateSavedState();
                fieldTooltip.SetToolTip(txt, txt.Text);
            };

            _fields[key] = txt;
            return txt;
        }

        private ComboBox MakeDropdown(string key, string[] options, bool allowCustomText)
        {
            int maxLen = FieldMaxLengths.ContainsKey(key) ? FieldMaxLengths[key] : Constants.FieldLimits.GeneralField;

            var cmb = new ComboBox
            {
                Dock = DockStyle.Fill,
                Font = FieldFont,
                FlatStyle = FlatStyle.Flat,
                BackColor = Constants.Form.FieldBackground,
                DropDownStyle = allowCustomText ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
                MaxLength = maxLen
            };
            cmb.Items.AddRange(options);

            var fieldTooltip = new ToolTip();
            EventHandler fieldChanged = (s, e) =>
            {
                InvalidateSavedState();
                fieldTooltip.SetToolTip(cmb, cmb.Text);
            };
            cmb.TextChanged += fieldChanged;
            cmb.SelectedIndexChanged += fieldChanged;

            _fields[key] = cmb;
            return cmb;
        }

        private TextBox MakeSmallBox(string key)
        {
            var txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = FieldFont,
                MaxLength = 1,
                TextAlign = HorizontalAlignment.Center,
                BorderStyle = BorderStyle.None,
                BackColor = Constants.Form.FieldBackground
            };
            txt.TextChanged += (s, e) => InvalidateSavedState();
            _fields[key] = txt;
            return txt;
        }

        private void InvalidateSavedState()
        {
            if (!_isSaved) return;
            _isSaved = false;
            _lastSavedFormData = null;
            if (_btnExport != null)
            {
                _btnExport.Enabled = false;
                _exportTooltip.SetToolTip(_btnExport, Constants.ExportDisabledTooltip);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var personInfo = GetPersonInfo();

            if (string.IsNullOrWhiteSpace(personInfo.LastName) && string.IsNullOrWhiteSpace(personInfo.FirstName))
            {
                ShowToast("At least Last Name or First Name is required.", true);
                return;
            }

            try
            {
                _storageService.EnsureBaseDirectoryExists(_storagePath);
                string savedFolder = _storageService.SavePersonalInfo(personInfo, null, _storagePath);

                _isSaved = true;
                if (_btnExport != null)
                {
                    _btnExport.Enabled = true;
                    _exportTooltip.SetToolTip(_btnExport, "");
                }

                ShowToast("Saved to: " + savedFolder, false);
            }
            catch (Exception ex)
            {
                ShowToast("Save failed: " + ex.Message, true);
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (!_isSaved) return;
            ExportRequested?.Invoke(this, EventArgs.Empty);
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            foreach (var kvp in _fields)
            {
                ClearFieldValue(kvp.Value);
            }

            foreach (var kvpMug in _mugshotBoxes)
            {
                kvpMug.Value.Image?.Dispose();
                kvpMug.Value.Image = null;
                kvpMug.Value.ImageLocation = null;
                kvpMug.Value.Invalidate();
            }

            _isSaved = false;
            _lastSavedFormData = null;
            if (_btnExport != null)
            {
                _btnExport.Enabled = false;
                _exportTooltip.SetToolTip(_btnExport, Constants.ExportDisabledTooltip);
            }

            ShowToast("All fields cleared.", false);
        }

        private string GetFieldText(string key)
        {
            if (_fields.ContainsKey(key) && _fields[key] is TextBox tb)
                return tb.Text.Trim();
            if (_fields.ContainsKey(key) && _fields[key] is ComboBox cmb)
                return cmb.Text.Trim();
            return string.Empty;
        }

        private void SetFieldText(string key, string value)
        {
            if (_fields.ContainsKey(key) && _fields[key] is TextBox tb)
                tb.Text = value ?? string.Empty;
            else if (_fields.ContainsKey(key) && _fields[key] is ComboBox cmb)
                cmb.Text = value ?? string.Empty;
        }

        private static void ClearFieldValue(Control control)
        {
            if (control is TextBox tb)
            {
                tb.Text = string.Empty;
                return;
            }

            if (control is ComboBox cmb)
            {
                cmb.SelectedIndex = -1;
                cmb.Text = string.Empty;
            }
        }

        private static void SetFieldBackColor(Control control, Color color)
        {
            if (control is TextBox tb)
            {
                tb.BackColor = color;
                return;
            }

            if (control is ComboBox cmb)
            {
                cmb.BackColor = color;
            }
        }

        private static DateTime? ParseDate(string text)
        {
            if (DateTime.TryParse(text, out DateTime result))
                return result;
            return null;
        }

        public void ShowToast(string message, bool isError)
        {
            if (_lblToast == null || _toastTimer == null) return;
            _toastTimer.Stop();
            _lblToast.Text = message;
            _lblToast.ForeColor = Color.White;
            _lblToast.BackColor = isError ? Color.FromArgb(200, 50, 50) : Color.FromArgb(50, 150, 50);
            _lblToast.Visible = true;
            _toastTimer.Start();
        }

        internal static byte[] ImageToBytes(Image image)
        {
            if (image == null) return null;
            using (var ms = new MemoryStream())
            {
                image.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toastTimer?.Stop();
                _toastTimer?.Dispose();
                _exportTooltip?.Dispose();
                foreach (var kvp in _mugshotBoxes)
                    kvp.Value.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
