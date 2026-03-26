using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.UI
{
    public class ArrestDetailsPanel : UserControl
    {
        private readonly Dictionary<string, Control> _fields = new Dictionary<string, Control>();
        private PictureBox _pbPhoto;
        private Label _lblToast;
        private Timer _toastTimer;

        public event EventHandler ExportRequested;
        public event EventHandler PrintRequested;

        private static readonly Font LabelFont = new Font(Constants.Form.FontFamily, Constants.Form.LabelFontSize, FontStyle.Bold);
        private static readonly Font FieldFont = new Font(Constants.Form.FontFamily, Constants.Form.FieldFontSize);
        private static readonly Font HeaderFont = new Font(Constants.Form.FontFamily, Constants.Form.HeaderFontSize, FontStyle.Bold);
        private static readonly Font TitleFont = new Font(Constants.Form.FontFamily, Constants.Form.TitleFontSize, FontStyle.Bold);
        private static readonly Font SmallFont = new Font(Constants.Form.FontFamily, 7f);

        private static readonly Dictionary<string, int> FieldMaxLengths = new Dictionary<string, int>
        {
            { "PnpControlNr", Constants.FieldLimits.CodeField },
            { "DateTaken", Constants.FieldLimits.DateField },
            { "Region", Constants.FieldLimits.GeneralField },
            { "Province", Constants.FieldLimits.GeneralField },
            { "City", Constants.FieldLimits.GeneralField },
            { "District", Constants.FieldLimits.GeneralField },
            { "Barangay", Constants.FieldLimits.GeneralField },
            { "PoliceStationNo", Constants.FieldLimits.GeneralField },
            { "BusinessAddress", Constants.FieldLimits.AddressField },
            { "SigPerson", Constants.FieldLimits.NameField },
            { "SigOfficial", Constants.FieldLimits.NameField },
            { "CourtDisposition", Constants.FieldLimits.GeneralField },
            { "CaseNo", Constants.FieldLimits.CodeField },
            { "ArrestNo", Constants.FieldLimits.CodeField },
            { "ChargeOrOffense", Constants.FieldLimits.GeneralField },
            { "PlaceOfArrest", Constants.FieldLimits.AddressField },
            { "DateOfArrest", Constants.FieldLimits.DateField },
            { "ArrestingOfficers", Constants.FieldLimits.GeneralField },
            { "IdentifyingMarks", Constants.FieldLimits.GeneralField },
            { "Remarks", Constants.FieldLimits.RemarksField }
        };

        public ArrestDetailsPanel()
        {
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

            BuildLayout();
        }

        public ArrestInfo GetArrestInfo()
        {
            var info = new ArrestInfo
            {
                PnpControlNr = GetFieldText("PnpControlNr"),
                DateTaken = ParseDate(GetFieldText("DateTaken")),
                Region = GetFieldText("Region"),
                Province = GetFieldText("Province"),
                City = GetFieldText("City"),
                District = GetFieldText("District"),
                Barangay = GetFieldText("Barangay"),
                PoliceStationNo = GetFieldText("PoliceStationNo"),
                BusinessAddress = GetFieldText("BusinessAddress"),
                SignaturePersonFingerprinted = GetFieldText("SigPerson"),
                SignatureOfficialTaking = GetFieldText("SigOfficial"),
                CourtDisposition = GetFieldText("CourtDisposition"),
                CaseNo = GetFieldText("CaseNo"),
                ArrestNo = GetFieldText("ArrestNo"),
                ChargeOrOffense = GetFieldText("ChargeOrOffense"),
                PlaceOfArrest = GetFieldText("PlaceOfArrest"),
                DateOfArrest = ParseDate(GetFieldText("DateOfArrest")),
                ArrestingOfficers = GetFieldText("ArrestingOfficers"),
                IdentifyingMarks = GetFieldText("IdentifyingMarks"),
                PassportPhotoPath = _pbPhoto?.ImageLocation,
                Remarks = GetFieldText("Remarks")
            };

            info.FirstOffense = CollectHistoryEntry("H1_");
            info.SecondOffense = CollectHistoryEntry("H2_");
            info.AlienNaturalized = CollectHistoryEntry("H3_");

            return info;
        }

        public byte[] GetPassportPhotoBytes()
        {
            return PersonalInfoPanel.ImageToBytes(_pbPhoto?.Image);
        }

        public void SetArrestInfo(ArrestInfo info)
        {
            if (info == null) return;
            SetFieldText("PnpControlNr", info.PnpControlNr);
            SetFieldText("DateTaken", info.DateTaken?.ToString("MM/dd/yyyy") ?? "");
            SetFieldText("Region", info.Region);
            SetFieldText("Province", info.Province);
            SetFieldText("City", info.City);
            SetFieldText("District", info.District);
            SetFieldText("Barangay", info.Barangay);
            SetFieldText("PoliceStationNo", info.PoliceStationNo);
            SetFieldText("BusinessAddress", info.BusinessAddress);
            SetFieldText("SigPerson", info.SignaturePersonFingerprinted);
            SetFieldText("SigOfficial", info.SignatureOfficialTaking);
            SetFieldText("CourtDisposition", info.CourtDisposition);
            SetFieldText("CaseNo", info.CaseNo);
            SetFieldText("ArrestNo", info.ArrestNo);
            SetFieldText("ChargeOrOffense", info.ChargeOrOffense);
            SetFieldText("PlaceOfArrest", info.PlaceOfArrest);
            SetFieldText("DateOfArrest", info.DateOfArrest?.ToString("MM/dd/yyyy") ?? "");
            SetFieldText("ArrestingOfficers", info.ArrestingOfficers);
            SetFieldText("IdentifyingMarks", info.IdentifyingMarks);
            SetFieldText("Remarks", info.Remarks);

            SetHistoryEntry("H1_", info.FirstOffense);
            SetHistoryEntry("H2_", info.SecondOffense);
            SetHistoryEntry("H3_", info.AlienNaturalized);

            if (!string.IsNullOrEmpty(info.PassportPhotoPath) && _pbPhoto != null)
            {
                try { _pbPhoto.ImageLocation = info.PassportPhotoPath; }
                catch { }
            }
        }

        public void HighlightFields(IEnumerable<string> fieldNames)
        {
            ClearHighlights();
            foreach (var name in fieldNames)
            {
                if (_fields.ContainsKey(name) && _fields[name] is TextBox tb)
                    tb.BackColor = Color.FromArgb(255, 220, 220);
            }
        }

        public void ClearHighlights()
        {
            foreach (var kvp in _fields)
            {
                if (kvp.Value is TextBox tb)
                    tb.BackColor = Constants.Form.FieldBackground;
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

            int row = 0;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildFormHeader(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildTopControlRow(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildMainBody(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildLargeEmptyBox(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildCriminalHistoryTable(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildRemarksSection(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildToastLabel(), 0, row++);

            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(BuildButtonBar(), 0, row++);

            root.RowCount = row;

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

        private Control BuildFormHeader()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                Padding = new Padding(0, 4, 0, 4)
            };

            var left = new Panel { Dock = DockStyle.Left, Width = 200 };
            left.Controls.Add(new Label
            {
                Text = Constants.Form.Page2Important,
                Font = SmallFont,
                ForeColor = Color.Black,
                Location = new Point(0, 42),
                AutoSize = true
            });
            left.Controls.Add(new Label
            {
                Text = Constants.Form.Page2Revised,
                Font = SmallFont,
                ForeColor = Color.Black,
                Location = new Point(0, 22),
                AutoSize = true
            });
            left.Controls.Add(new Label
            {
                Text = Constants.Form.Page2Title,
                Font = HeaderFont,
                ForeColor = Color.Black,
                Location = new Point(0, 2),
                AutoSize = true
            });

            var center = new Panel { Dock = DockStyle.Fill };
            foreach (var line in new[]
            {
                Constants.Form.RepublicHeader,
                Constants.Form.NpcHeader,
                Constants.Form.PnpHeader,
                Constants.Form.ForensicHeader,
                Constants.Form.CampHeader
            })
            {
                center.Controls.Add(new Label
                {
                    Text = line,
                    Font = line == Constants.Form.PnpHeader ? HeaderFont : LabelFont,
                    ForeColor = Color.Black,
                    TextAlign = ContentAlignment.TopCenter,
                    Dock = DockStyle.Top,
                    Height = 16,
                    Margin = new Padding(0)
                });
            }

            panel.Controls.Add(center);
            panel.Controls.Add(left);

            var border = new Panel { Dock = DockStyle.Bottom, Height = 2, BackColor = Color.Black };
            panel.Controls.Add(border);

            return panel;
        }

        private Control BuildTopControlRow()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                ColumnCount = 4,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            tlp.Controls.Add(MakeLabel("PNP Control Nr."), 0, 0);
            tlp.Controls.Add(MakeField("PnpControlNr"), 1, 0);
            tlp.Controls.Add(MakeLabel("Date Taken"), 2, 0);
            tlp.Controls.Add(MakeField("DateTaken"), 3, 0);

            return tlp;
        }

        private Control BuildMainBody()
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            container.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            container.Controls.Add(BuildLeftGrid(), 0, 0);
            container.Controls.Add(BuildRightGrid(), 1, 0);

            return container;
        }

        private Control BuildLeftGrid()
        {
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var rows = new[]
            {
                new[] { "Region", "Region" },
                new[] { "Province", "Province" },
                new[] { "City", "City" },
                new[] { "District", "District" },
                new[] { "Barangay/Zone", "Barangay" },
                new[] { "Police Station No.", "PoliceStationNo" },
                new[] { "Business Address", "BusinessAddress" },
                new[] { "Signature of Person", "SigPerson" },
                new[] { "Name & Sig. Official", "SigOfficial" },
                new[] { "Court / Final Disp.", "CourtDisposition" }
            };

            tlp.RowCount = rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
                tlp.Controls.Add(MakeLabel(rows[i][0]), 0, i);
                tlp.Controls.Add(MakeField(rows[i][1]), 1, i);
            }

            return tlp;
        }

        private Control BuildRightGrid()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            var header = new Label
            {
                Text = "APPREHENSION DATA",
                Font = HeaderFont,
                ForeColor = Color.Black,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 24,
                BackColor = Constants.Form.HeaderBackground
            };

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var rows = new[]
            {
                new[] { "Case No.", "CaseNo" },
                new[] { "Arrest No.", "ArrestNo" },
                new[] { "Charge/Offense", "ChargeOrOffense" },
                new[] { "Place of Arrest", "PlaceOfArrest" },
                new[] { "Date of Arrest", "DateOfArrest" },
                new[] { "Arresting Officer/s", "ArrestingOfficers" },
                new[] { "Identifying Marks", "IdentifyingMarks" }
            };

            tlp.RowCount = rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
                tlp.Controls.Add(MakeLabel(rows[i][0]), 0, i);
                tlp.Controls.Add(MakeField(rows[i][1]), 1, i);
            }

            var photoContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 180,
                Padding = new Padding(4)
            };

            _pbPhoto = new PictureBox
            {
                Width = 120,
                Height = 160,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(245, 245, 245),
                BorderStyle = BorderStyle.None,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _pbPhoto.Paint += PhotoPlaceholder_Paint;
            _pbPhoto.Click += PhotoPlaceholder_Click;

            photoContainer.Controls.Add(_pbPhoto);
            photoContainer.Resize += (s, e) =>
            {
                _pbPhoto.Left = photoContainer.ClientSize.Width - _pbPhoto.Width - 4;
            };

            panel.Controls.Add(photoContainer);
            panel.Controls.Add(tlp);
            panel.Controls.Add(header);

            return panel;
        }

        private void PhotoPlaceholder_Paint(object sender, PaintEventArgs e)
        {
            var pb = (PictureBox)sender;
            if (pb.Image != null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var dashPen = new Pen(Color.Gray, 1.5f) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(dashPen, 1, 1, pb.Width - 3, pb.Height - 3);

            var rect = new Rectangle(4, pb.Height / 2 - 15, pb.Width - 8, 30);
            TextRenderer.DrawText(g, "Photo", SmallFont, rect, Color.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void PhotoPlaceholder_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = Constants.Form.ImageFilter;
                ofd.Title = "Select Passport Size Photo";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _pbPhoto.Image?.Dispose();
                        _pbPhoto.Image = Image.FromFile(ofd.FileName);
                        _pbPhoto.ImageLocation = ofd.FileName;
                        _pbPhoto.Invalidate();
                    }
                    catch (Exception ex)
                    {
                        ShowToast("Failed to load image: " + ex.Message, true);
                    }
                }
            }
        }

        private Control BuildLargeEmptyBox()
        {
            var box = new Panel
            {
                Dock = DockStyle.Top,
                Height = 200,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Constants.Form.FieldBackground,
                Margin = new Padding(0, 4, 0, 4)
            };

            box.Controls.Add(new Label
            {
                Text = "(Photos / Impressions Area)",
                Font = SmallFont,
                ForeColor = Color.LightGray,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            });

            return box;
        }

        private Control BuildCriminalHistoryTable()
        {
            var container = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 4, 0, 4)
            };

            var headerLabel = new Label
            {
                Text = "CRIMINAL HISTORY",
                Font = HeaderFont,
                ForeColor = Color.Black,
                Dock = DockStyle.Top,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Constants.Form.HeaderBackground
            };

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

            var columnHeaders = new[] { "", "1st Offense", "2nd Offense", "Alien / Naturalized" };
            var rowLabels = new[]
            {
                "Region/Province",
                "Date Taken",
                "Date of Arrest",
                "Case No.",
                "Place of Arrest",
                "Charge/Offense",
                "Final Disposition",
                "Arresting Officer",
                "Identifying Marks"
            };

            var fieldSuffixes = new[]
            {
                "Region", "DateTaken", "DateOfArrest", "CaseNo",
                "PlaceOfArrest", "Charge", "Disposition", "Officer", "Marks"
            };

            var prefixes = new[] { "H1_", "H2_", "H3_" };

            tlp.RowCount = rowLabels.Length + 1;

            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            for (int c = 0; c < columnHeaders.Length; c++)
            {
                tlp.Controls.Add(new Label
                {
                    Text = columnHeaders[c],
                    Font = LabelFont,
                    ForeColor = Color.Black,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    BackColor = Constants.Form.HeaderBackground
                }, c, 0);
            }

            for (int r = 0; r < rowLabels.Length; r++)
            {
                tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
                tlp.Controls.Add(MakeLabel(rowLabels[r]), 0, r + 1);

                for (int p = 0; p < prefixes.Length; p++)
                    tlp.Controls.Add(MakeField(prefixes[p] + fieldSuffixes[r]), p + 1, r + 1);
            }

            container.Controls.Add(tlp);
            container.Controls.Add(headerLabel);

            return container;
        }

        private Control BuildRemarksSection()
        {
            var container = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lbl = new Label
            {
                Text = "Remarks:",
                Font = LabelFont,
                Dock = DockStyle.Left,
                Width = 70,
                TextAlign = ContentAlignment.TopRight,
                Padding = new Padding(0, 4, 4, 0)
            };

            var txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = FieldFont,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                MaxLength = Constants.FieldLimits.RemarksField
            };
            _fields["Remarks"] = txt;

            container.Controls.Add(txt);
            container.Controls.Add(lbl);

            return container;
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

            panel.Controls.Add(MakeButton("EXPORT", Constants.Form.ButtonBackground, (s, e) => ExportRequested?.Invoke(this, EventArgs.Empty)));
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
            txt.TextChanged += (s, e) => fieldTooltip.SetToolTip(txt, txt.Text);

            _fields[key] = txt;
            return txt;
        }

        private CriminalHistoryEntry CollectHistoryEntry(string prefix)
        {
            return new CriminalHistoryEntry
            {
                Region = GetFieldText(prefix + "Region"),
                DateTaken = ParseDate(GetFieldText(prefix + "DateTaken")),
                DateOfArrest = ParseDate(GetFieldText(prefix + "DateOfArrest")),
                CaseNo = GetFieldText(prefix + "CaseNo"),
                PlaceOfArrest = GetFieldText(prefix + "PlaceOfArrest"),
                ChargeOrOffense = GetFieldText(prefix + "Charge"),
                FinalDisposition = GetFieldText(prefix + "Disposition"),
                ArrestingOfficer = GetFieldText(prefix + "Officer"),
                IdentifyingMarks = GetFieldText(prefix + "Marks")
            };
        }

        private void SetHistoryEntry(string prefix, CriminalHistoryEntry entry)
        {
            if (entry == null) return;
            SetFieldText(prefix + "Region", entry.Region);
            SetFieldText(prefix + "DateTaken", entry.DateTaken?.ToString("MM/dd/yyyy") ?? "");
            SetFieldText(prefix + "DateOfArrest", entry.DateOfArrest?.ToString("MM/dd/yyyy") ?? "");
            SetFieldText(prefix + "CaseNo", entry.CaseNo);
            SetFieldText(prefix + "PlaceOfArrest", entry.PlaceOfArrest);
            SetFieldText(prefix + "Charge", entry.ChargeOrOffense);
            SetFieldText(prefix + "Disposition", entry.FinalDisposition);
            SetFieldText(prefix + "Officer", entry.ArrestingOfficer);
            SetFieldText(prefix + "Marks", entry.IdentifyingMarks);
        }

        private string GetFieldText(string key)
        {
            if (_fields.ContainsKey(key) && _fields[key] is TextBox tb)
                return tb.Text.Trim();
            return string.Empty;
        }

        private void SetFieldText(string key, string value)
        {
            if (_fields.ContainsKey(key) && _fields[key] is TextBox tb)
                tb.Text = value ?? string.Empty;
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toastTimer?.Stop();
                _toastTimer?.Dispose();
                _pbPhoto?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
