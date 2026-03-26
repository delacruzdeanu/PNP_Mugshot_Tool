using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using PNP_Mugshot.Models;
using PNP_Mugshot.Services;

namespace PNP_Mugshot.UI
{
    public class ExportPreviewForm : Form
    {
        private const int BitmapWidth = 794;
        private const int BitmapHeight = 1123;

        private readonly FormData _formData;
        private PictureBox _pbPage1;
        private PictureBox _pbPage2;

        private static readonly Font TitleFont = new Font("Arial", 12, FontStyle.Bold);
        private static readonly Font HeaderFont = new Font("Arial", 10, FontStyle.Bold);
        private static readonly Font LabelFont = new Font("Arial", 8, FontStyle.Bold);
        private static readonly Font FieldFont = new Font("Arial", 9, FontStyle.Regular);
        private static readonly Font SmallFont = new Font("Arial", 7, FontStyle.Regular);

        public ExportPreviewForm(FormData formData)
        {
            _formData = formData;
            InitializeLayout();
            RenderPreview();
        }

        private void InitializeLayout()
        {
            Text = "Export Preview";
            Size = new Size(720, 860);
            MinimumSize = new Size(600, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.FromArgb(240, 240, 240),
                Padding = new Padding(8, 8, 8, 8)
            };

            var lblTitle = new Label
            {
                Text = "Export Preview",
                Font = new Font("Arial", 14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(10, 12)
            };
            topBar.Controls.Add(lblTitle);

            var btnClose = new Button
            {
                Text = "Close",
                Size = new Size(80, 32),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();
            btnClose.Location = new Point(topBar.Width - btnClose.Width - 10, 9);
            topBar.Controls.Add(btnClose);

            var btnDocx = new Button
            {
                Text = "Save as DOCX",
                Size = new Size(110, 32),
                BackColor = Constants.Form.ButtonBackground,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnDocx.FlatAppearance.BorderSize = 0;
            btnDocx.Click += BtnSaveDocx_Click;
            btnDocx.Location = new Point(btnClose.Left - btnDocx.Width - 8, 9);
            topBar.Controls.Add(btnDocx);

            var btnPdf = new Button
            {
                Text = "Save as PDF",
                Size = new Size(110, 32),
                BackColor = Constants.Form.ButtonBackground,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnPdf.FlatAppearance.BorderSize = 0;
            btnPdf.Click += BtnSavePdf_Click;
            btnPdf.Location = new Point(btnDocx.Left - btnPdf.Width - 8, 9);
            topBar.Controls.Add(btnPdf);

            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(80, 80, 80),
                Padding = new Padding(16)
            };

            var contentPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0)
            };

            _pbPage1 = new PictureBox
            {
                Size = new Size(BitmapWidth, BitmapHeight),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 16)
            };

            _pbPage2 = new PictureBox
            {
                Size = new Size(BitmapWidth, BitmapHeight),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 16)
            };

            contentPanel.Controls.Add(_pbPage1);
            contentPanel.Controls.Add(_pbPage2);
            scrollPanel.Controls.Add(contentPanel);

            Controls.Add(scrollPanel);
            Controls.Add(topBar);
        }

        private void RenderPreview()
        {
            _pbPage1.Image = RenderPage1();
            _pbPage2.Image = RenderPage2();
        }

        private Bitmap RenderPage1()
        {
            var bmp = new Bitmap(BitmapWidth, BitmapHeight, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                var p = _formData.Person ?? new PersonInfo();
                float margin = 36;
                float x = margin;
                float y = margin;
                float w = BitmapWidth - 2 * margin;
                float cellH = 22;

                float c1W = 30, classW = 180;
                float ctrlW = w - c1W - classW;
                DrawCell(g, x, y, c1W, cellH, "C1", TitleFont);
                DrawLabeledCell(g, x + c1W, y, ctrlW, cellH, "PNP Control Number", p.PnpControlNumber);
                DrawLabeledCell(g, x + c1W + ctrlW, y, classW, cellH, "CLASSIFICATION",
                    string.Join(" ", p.ClassBox1 ?? "", p.ClassBox2 ?? "", p.ClassBox3 ?? "", p.ClassBox4 ?? "", p.ClassBox5 ?? "").Trim());
                y += cellH;

                float nameW = w / 4;
                DrawLabeledCell(g, x, y, nameW, cellH, "Last Name", p.LastName);
                DrawLabeledCell(g, x + nameW, y, nameW, cellH, "First Name", p.FirstName);
                DrawLabeledCell(g, x + 2 * nameW, y, nameW, cellH, "Middle Name", p.MiddleName);
                DrawLabeledCell(g, x + 3 * nameW, y, nameW, cellH, "Nick Name", p.NickName);
                y += cellH;

                float halfW = w / 2;
                g.DrawRectangle(Pens.Black, x, y, halfW, cellH);
                DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Bar Code Nr", p.BarCodeNr);
                y += cellH;

                DrawLabeledCell(g, x, y, w * 0.50f, cellH, "Address", p.Address);
                DrawLabeledCell(g, x + w * 0.50f, y, w * 0.30f, cellH, "Date of Birth",
                    p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
                DrawLabeledCell(g, x + w * 0.80f, y, w * 0.20f, cellH, "Sex", p.Sex);
                y += cellH;

                float thirdW = w / 3;
                DrawLabeledCell(g, x, y, thirdW, cellH, "Place of Birth", p.PlaceOfBirth);
                DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Citizenship", p.Citizenship);
                DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Occupation", p.Occupation);
                y += cellH;

                float qW = w / 4;
                DrawLabeledCell(g, x, y, qW, cellH, "Build", p.Build);
                DrawLabeledCell(g, x + qW, y, qW, cellH, "Blood Type", p.BloodType);
                DrawLabeledCell(g, x + 2 * qW, y, qW, cellH, "FPC", p.Fpc);
                DrawLabeledCell(g, x + 3 * qW, y, qW, cellH, "REF", p.Ref);
                y += cellH;

                float imgW = 108, imgH = 144, lblH = 14;
                float mugshotH = imgH + lblH + 16;
                g.DrawRectangle(Pens.Black, x, y, w, mugshotH);

                byte[][] mugshotBytes = { _formData.MugshotFrontBytes, _formData.MugshotSideLeftBytes, _formData.MugshotSideRightBytes, _formData.MugshotWholeBodyBytes };
                string[] mugshotPaths = { p.MugshotFrontPath, p.MugshotSideLeftPath, p.MugshotSideRightPath, p.MugshotWholeBodyPath };
                string[] mugshotLabels = { "Front", "Side-Left", "Side-Right", "Whole Body" };
                float slotW = w / 4;
                var centerFmt = new StringFormat { Alignment = StringAlignment.Center };

                for (int i = 0; i < 4; i++)
                {
                    float slotX = x + i * slotW;
                    float imgX = slotX + (slotW - imgW) / 2;
                    float imgY = y + 4;
                    bool drawn = TryDrawImage(g, mugshotBytes[i], mugshotPaths[i], imgX, imgY, imgW, imgH);
                    if (!drawn)
                    {
                        using (var dashPen = new Pen(Color.Gray, 1) { DashStyle = DashStyle.Dash })
                            g.DrawRectangle(dashPen, imgX, imgY, imgW, imgH);
                    }
                    g.DrawString(mugshotLabels[i], SmallFont, Brushes.DimGray,
                        new RectangleF(slotX, imgY + imgH + 2, slotW, lblH), centerFmt);
                }
                y += mugshotH + 8;

                g.DrawLine(new Pen(Color.Black, 2), x, y, x + w, y);
                y += 4;

                DrawLabeledCell(g, x, y, thirdW, cellH, "Police Station", p.PoliceStation);
                DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Arrest Nr.", p.ArrestNr);
                DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Barcode Number", p.BarcodeNumber);
                y += cellH;

                string fullName = ((p.LastName ?? "") + ", " + (p.FirstName ?? "") + " " + (p.MiddleName ?? "")).Trim();
                DrawLabeledCell(g, x, y, halfW, cellH, "Name", fullName);
                DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Address", p.Address);
                y += cellH;

                DrawLabeledCell(g, x, y, thirdW, cellH, "Date of Birth", p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
                DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Sex", p.Sex);
                DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Citizenship", p.Citizenship);
            }
            return bmp;
        }

        private Bitmap RenderPage2()
        {
            var bmp = new Bitmap(BitmapWidth, BitmapHeight, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                var a = _formData.Arrest ?? new ArrestInfo();
                float margin = 36;
                float x = margin;
                float y = margin;
                float w = BitmapWidth - 2 * margin;
                float cellH = 20;

                g.DrawString(Constants.Form.Page2Title, HeaderFont, Brushes.Black, x, y);
                y += 16;
                g.DrawString(Constants.Form.Page2Revised, SmallFont, Brushes.Black, x, y);
                y += 12;

                var centerFmt = new StringFormat { Alignment = StringAlignment.Center };
                string[] headerLines = {
                    Constants.Form.RepublicHeader, Constants.Form.NpcHeader,
                    Constants.Form.PnpHeader, Constants.Form.ForensicHeader, Constants.Form.CampHeader
                };
                float headerY = margin;
                foreach (var line in headerLines)
                {
                    var font = line == Constants.Form.PnpHeader ? HeaderFont : SmallFont;
                    g.DrawString(line, font, Brushes.Black, new RectangleF(x, headerY, w, 14), centerFmt);
                    headerY += 14;
                }
                y = headerY + 8;

                float halfW = w / 2;
                DrawLabeledCell(g, x, y, halfW, cellH, "PNP Control Nr.", a.PnpControlNr);
                DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Date Taken", a.DateTaken?.ToString("MM/dd/yyyy") ?? "");
                y += cellH;

                float colW = w / 2;
                string[][] leftRows = {
                    new[] { "Region", a.Region }, new[] { "Province", a.Province },
                    new[] { "City", a.City }, new[] { "District", a.District },
                    new[] { "Barangay/Zone", a.Barangay }, new[] { "Police Station No.", a.PoliceStationNo },
                    new[] { "Business Address", a.BusinessAddress }, new[] { "Sig. of Person", a.SignaturePersonFingerprinted },
                    new[] { "Sig. of Official", a.SignatureOfficialTaking }, new[] { "Court / Final Disp.", a.CourtDisposition }
                };

                float ly = y;
                foreach (var row in leftRows)
                {
                    DrawLabeledCell(g, x, ly, colW, cellH, row[0], row[1]);
                    ly += cellH;
                }

                float ry = y;
                g.DrawRectangle(Pens.Black, x + colW, ry, colW, 16);
                g.DrawString("APPREHENSION DATA", HeaderFont, Brushes.Black, new RectangleF(x + colW, ry, colW, 16), centerFmt);
                ry += 16;

                string[][] rightRows = {
                    new[] { "Case No.", a.CaseNo }, new[] { "Arrest No.", a.ArrestNo },
                    new[] { "Charge/Offense", a.ChargeOrOffense }, new[] { "Place of Arrest", a.PlaceOfArrest },
                    new[] { "Date of Arrest", a.DateOfArrest?.ToString("MM/dd/yyyy") ?? "" },
                    new[] { "Arresting Officer/s", a.ArrestingOfficers }, new[] { "Identifying Marks", a.IdentifyingMarks }
                };
                foreach (var row in rightRows)
                {
                    DrawLabeledCell(g, x + colW, ry, colW, cellH, row[0], row[1]);
                    ry += cellH;
                }

                TryDrawImage(g, _formData.PassportPhotoBytes, a.PassportPhotoPath, x + w - 100, ry + 4, 80, 100);

                y = Math.Max(ly, ry) + 4;

                float boxH = 100;
                g.DrawRectangle(Pens.Black, x, y, w, boxH);
                g.DrawString("(Photos / Impressions Area)", SmallFont, Brushes.LightGray,
                    new RectangleF(x, y, w, boxH),
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                y += boxH + 4;

                g.DrawString("CRIMINAL HISTORY", HeaderFont, Brushes.Black, x, y);
                y += 16;

                string[] colHeaders = { "", "1st Offense", "2nd Offense", "Alien / Naturalized" };
                string[] rowLabels = {
                    "Region/Province", "Date Taken", "Date of Arrest", "Case No.",
                    "Place of Arrest", "Charge/Offense", "Final Disposition",
                    "Arresting Officer", "Identifying Marks"
                };

                float labelColW = 100;
                float dataColW = (w - labelColW) / 3;

                float hx = x;
                foreach (var h in colHeaders)
                {
                    float cw = h == "" ? labelColW : dataColW;
                    DrawCell(g, hx, y, cw, 16, h, LabelFont);
                    hx += cw;
                }
                y += 16;

                CriminalHistoryEntry[] entries = {
                    a.FirstOffense ?? new CriminalHistoryEntry(),
                    a.SecondOffense ?? new CriminalHistoryEntry(),
                    a.AlienNaturalized ?? new CriminalHistoryEntry()
                };

                for (int r = 0; r < rowLabels.Length; r++)
                {
                    DrawCell(g, x, y, labelColW, cellH, rowLabels[r], LabelFont);
                    float dx = x + labelColW;
                    for (int c = 0; c < 3; c++)
                    {
                        string val = GetHistoryValue(entries[c], r);
                        DrawCell(g, dx, y, dataColW, cellH, val, FieldFont);
                        dx += dataColW;
                    }
                    y += cellH;
                }

                y += 4;
                DrawLabeledCell(g, x, y, w, cellH, "Remarks", a.Remarks);
            }
            return bmp;
        }

        private static bool TryDrawImage(Graphics g, byte[] bytes, string path, float x, float y, float w, float h)
        {
            if (bytes != null && bytes.Length > 0)
            {
                try
                {
                    using (var ms = new MemoryStream(bytes))
                    using (var img = Image.FromStream(ms))
                    {
                        g.DrawImage(img, x, y, w, h);
                        return true;
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    using (var img = Image.FromFile(path))
                    {
                        g.DrawImage(img, x, y, w, h);
                        return true;
                    }
                }
                catch { }
            }

            return false;
        }

        private static void DrawLabeledCell(Graphics g, float x, float y, float w, float h, string label, string value)
        {
            g.DrawRectangle(Pens.Black, x, y, w, h);
            float labelW = Math.Min(w * 0.4f, 80);
            var clipRect = new RectangleF(x + 2, y, labelW - 2, h);
            g.SetClip(clipRect);
            g.DrawString(label ?? "", LabelFont, Brushes.Black, x + 2, y + 3);
            var valueRect = new RectangleF(x + labelW + 2, y, w - labelW - 4, h);
            g.SetClip(valueRect);
            g.DrawString(value ?? "", FieldFont, Brushes.Black, x + labelW + 2, y + 3);
            g.ResetClip();
        }

        private static void DrawCell(Graphics g, float x, float y, float w, float h, string text, Font font)
        {
            g.DrawRectangle(Pens.Black, x, y, w, h);
            var rect = new RectangleF(x + 2, y, w - 4, h);
            g.SetClip(rect);
            g.DrawString(text ?? "", font, Brushes.Black, rect,
                new StringFormat { LineAlignment = StringAlignment.Center });
            g.ResetClip();
        }

        private static string GetHistoryValue(CriminalHistoryEntry e, int rowIndex)
        {
            if (e == null) return "";
            switch (rowIndex)
            {
                case 0: return e.Region ?? "";
                case 1: return e.DateTaken?.ToString("MM/dd/yyyy") ?? "";
                case 2: return e.DateOfArrest?.ToString("MM/dd/yyyy") ?? "";
                case 3: return e.CaseNo ?? "";
                case 4: return e.PlaceOfArrest ?? "";
                case 5: return e.ChargeOrOffense ?? "";
                case 6: return e.FinalDisposition ?? "";
                case 7: return e.ArrestingOfficer ?? "";
                case 8: return e.IdentifyingMarks ?? "";
                default: return "";
            }
        }

        private void BtnSavePdf_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = Constants.Form.PdfFilter;
                sfd.FileName = BuildExportFilename(".pdf");
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        PdfExporter.Export(_formData, sfd.FileName);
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

        private void BtnSaveDocx_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = Constants.Form.DocxFilter;
                sfd.FileName = BuildExportFilename(".docx");
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        DocxExporter.Export(_formData, sfd.FileName);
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

        private string BuildExportFilename(string extension)
        {
            var p = _formData?.Person;
            string name = ((p?.LastName ?? "") + "_" + (p?.FirstName ?? "")).Trim('_');
            if (string.IsNullOrEmpty(name)) name = "FGF_Form";
            return name + extension;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pbPage1?.Image?.Dispose();
                _pbPage2?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
