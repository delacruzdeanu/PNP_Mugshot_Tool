using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Services
{
    public static class FormPrinter
    {
        private static PersonInfo _person;
        private static ArrestInfo _arrest;
        private static int _currentPage;

        private static readonly Font TitleFont = new Font("Arial", 12, FontStyle.Bold);
        private static readonly Font HeaderFont = new Font("Arial", 10, FontStyle.Bold);
        private static readonly Font LabelFont = new Font("Arial", 8, FontStyle.Bold);
        private static readonly Font FieldFont = new Font("Arial", 9, FontStyle.Regular);
        private static readonly Font SmallFont = new Font("Arial", 7, FontStyle.Regular);
        private static readonly Pen BorderPen = Pens.Black;

        public static void Print(PersonInfo person, ArrestInfo arrest)
        {
            _person = person;
            _arrest = arrest;
            _currentPage = 0;

            using (var printDoc = new PrintDocument())
            {
                printDoc.DocumentName = "FGF-NHQ-FPID-2A";
                printDoc.PrintPage += OnPrintPage;

                using (var dialog = new PrintPreviewDialog())
                {
                    dialog.Document = printDoc;
                    dialog.WindowState = FormWindowState.Maximized;
                    dialog.ShowDialog();
                }
            }
        }

        private static void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            var g = e.Graphics;
            var bounds = e.MarginBounds;

            _currentPage++;

            if (_currentPage == 1)
                DrawPage1(g, bounds);
            else
                DrawPage2(g, bounds);

            e.HasMorePages = _currentPage < 2;
        }

        private static void DrawPage1(Graphics g, Rectangle bounds)
        {
            float x = bounds.Left;
            float y = bounds.Top;
            float w = bounds.Width;
            float cellH = 22;
            var p = _person ?? new PersonInfo();

            // Header: C1 | PNP Control Number | Classification
            float c1W = 30;
            float classW = 180;
            float ctrlW = w - c1W - classW;

            DrawCell(g, x, y, c1W, cellH, "C1", TitleFont);
            DrawLabeledCell(g, x + c1W, y, ctrlW, cellH, "PNP Control Number", p.PnpControlNumber);
            DrawLabeledCell(g, x + c1W + ctrlW, y, classW, cellH, "CLASSIFICATION",
                string.Join(" ", p.ClassBox1, p.ClassBox2, p.ClassBox3, p.ClassBox4, p.ClassBox5).Trim());
            y += cellH;

            // Name row
            float nameW = w / 4;
            DrawLabeledCell(g, x, y, nameW, cellH, "Last Name", p.LastName);
            DrawLabeledCell(g, x + nameW, y, nameW, cellH, "First Name", p.FirstName);
            DrawLabeledCell(g, x + 2 * nameW, y, nameW, cellH, "Middle Name", p.MiddleName);
            DrawLabeledCell(g, x + 3 * nameW, y, nameW, cellH, "Nick Name", p.NickName);
            y += cellH;

            // Bar Code row
            float halfW = w / 2;
            g.DrawRectangle(BorderPen, x, y, halfW, cellH);
            DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Bar Code Nr", p.BarCodeNr);
            y += cellH;

            // Address / DOB / Sex
            DrawLabeledCell(g, x, y, w * 0.50f, cellH, "Address", p.Address);
            DrawLabeledCell(g, x + w * 0.50f, y, w * 0.30f, cellH, "Date of Birth",
                p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
            DrawLabeledCell(g, x + w * 0.80f, y, w * 0.20f, cellH, "Sex", p.Sex);
            y += cellH;

            // Place of Birth / Citizenship / Occupation
            float thirdW = w / 3;
            DrawLabeledCell(g, x, y, thirdW, cellH, "Place of Birth", p.PlaceOfBirth);
            DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Citizenship", p.Citizenship);
            DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Occupation", p.Occupation);
            y += cellH;

            // Build / Blood Type / FPC / REF
            float qW = w / 4;
            DrawLabeledCell(g, x, y, qW, cellH, "Build", p.Build);
            DrawLabeledCell(g, x + qW, y, qW, cellH, "Blood Type", p.BloodType);
            DrawLabeledCell(g, x + 2 * qW, y, qW, cellH, "FPC", p.Fpc);
            DrawLabeledCell(g, x + 3 * qW, y, qW, cellH, "REF", p.Ref);
            y += cellH;

            // Mugshot area — 4 images in a horizontal row
            float imgW = 108;
            float imgH = 144;
            float lblH = 14;
            float mugshotH = imgH + lblH + 16;
            g.DrawRectangle(BorderPen, x, y, w, mugshotH);

            string[] mugshotPaths = { p.MugshotFrontPath, p.MugshotSideLeftPath, p.MugshotSideRightPath, p.MugshotWholeBodyPath };
            string[] mugshotLabels = { "Front", "Side-Left", "Side-Right", "Whole Body" };
            float slotW = w / 4;
            var centerFmtMug = new StringFormat { Alignment = StringAlignment.Center };

            for (int i = 0; i < 4; i++)
            {
                float slotX = x + i * slotW;
                float imgX = slotX + (slotW - imgW) / 2;
                float imgY = y + 4;

                if (!string.IsNullOrEmpty(mugshotPaths[i]) && File.Exists(mugshotPaths[i]))
                {
                    try
                    {
                        using (var img = Image.FromFile(mugshotPaths[i]))
                            g.DrawImage(img, imgX, imgY, imgW, imgH);
                    }
                    catch { }
                }
                else
                {
                    using (var dashPen = new Pen(Color.Gray, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                        g.DrawRectangle(dashPen, imgX, imgY, imgW, imgH);
                }

                g.DrawString(mugshotLabels[i], SmallFont, Brushes.DimGray,
                    new RectangleF(slotX, imgY + imgH + 2, slotW, lblH), centerFmtMug);
            }
            y += mugshotH + 8;

            // Separator
            g.DrawLine(new Pen(Color.Black, 2), x, y, x + w, y);
            y += 4;

            // Bottom stub
            DrawLabeledCell(g, x, y, thirdW, cellH, "Police Station", p.PoliceStation);
            DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Arrest Nr.", p.ArrestNr);
            DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Barcode Number", p.BarcodeNumber);
            y += cellH;

            string fullName = ((p.LastName ?? "") + ", " + (p.FirstName ?? "") + " " + (p.MiddleName ?? "")).Trim();
            DrawLabeledCell(g, x, y, halfW, cellH, "Name", fullName);
            DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Address", p.Address);
            y += cellH;

            DrawLabeledCell(g, x, y, thirdW, cellH, "Date of Birth",
                p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
            DrawLabeledCell(g, x + thirdW, y, thirdW, cellH, "Sex", p.Sex);
            DrawLabeledCell(g, x + 2 * thirdW, y, thirdW, cellH, "Citizenship", p.Citizenship);
        }

        private static void DrawPage2(Graphics g, Rectangle bounds)
        {
            float x = bounds.Left;
            float y = bounds.Top;
            float w = bounds.Width;
            float cellH = 20;
            var a = _arrest ?? new ArrestInfo();

            // Header
            g.DrawString(Constants.Form.Page2Title, HeaderFont, Brushes.Black, x, y);
            y += 16;
            g.DrawString(Constants.Form.Page2Revised, SmallFont, Brushes.Black, x, y);
            y += 12;

            var centerFmt = new StringFormat { Alignment = StringAlignment.Center };
            string[] headerLines = {
                Constants.Form.RepublicHeader,
                Constants.Form.NpcHeader,
                Constants.Form.PnpHeader,
                Constants.Form.ForensicHeader,
                Constants.Form.CampHeader
            };
            float headerY = bounds.Top;
            foreach (var line in headerLines)
            {
                var font = line == Constants.Form.PnpHeader ? HeaderFont : SmallFont;
                g.DrawString(line, font, Brushes.Black, new RectangleF(x, headerY, w, 14), centerFmt);
                headerY += 14;
            }
            y = headerY + 8;

            // PNP Control Nr / Date Taken
            float halfW = w / 2;
            DrawLabeledCell(g, x, y, halfW, cellH, "PNP Control Nr.", a.PnpControlNr);
            DrawLabeledCell(g, x + halfW, y, halfW, cellH, "Date Taken",
                a.DateTaken?.ToString("MM/dd/yyyy") ?? "");
            y += cellH;

            // Left column
            float colW = w / 2;
            string[][] leftRows = {
                new[] { "Region", a.Region },
                new[] { "Province", a.Province },
                new[] { "City", a.City },
                new[] { "District", a.District },
                new[] { "Barangay/Zone", a.Barangay },
                new[] { "Police Station No.", a.PoliceStationNo },
                new[] { "Business Address", a.BusinessAddress },
                new[] { "Sig. of Person", a.SignaturePersonFingerprinted },
                new[] { "Sig. of Official", a.SignatureOfficialTaking },
                new[] { "Court / Final Disp.", a.CourtDisposition }
            };

            float ly = y;
            foreach (var row in leftRows)
            {
                DrawLabeledCell(g, x, ly, colW, cellH, row[0], row[1]);
                ly += cellH;
            }

            // Right column
            float ry = y;
            g.DrawRectangle(BorderPen, x + colW, ry, colW, 16);
            g.DrawString("APPREHENSION DATA", HeaderFont, Brushes.Black,
                new RectangleF(x + colW, ry, colW, 16), centerFmt);
            ry += 16;

            string[][] rightRows = {
                new[] { "Case No.", a.CaseNo },
                new[] { "Arrest No.", a.ArrestNo },
                new[] { "Charge/Offense", a.ChargeOrOffense },
                new[] { "Place of Arrest", a.PlaceOfArrest },
                new[] { "Date of Arrest", a.DateOfArrest?.ToString("MM/dd/yyyy") ?? "" },
                new[] { "Arresting Officer/s", a.ArrestingOfficers },
                new[] { "Identifying Marks", a.IdentifyingMarks }
            };

            foreach (var row in rightRows)
            {
                DrawLabeledCell(g, x + colW, ry, colW, cellH, row[0], row[1]);
                ry += cellH;
            }

            y = Math.Max(ly, ry) + 4;

            // Large empty box
            float boxH = 100;
            g.DrawRectangle(BorderPen, x, y, w, boxH);
            g.DrawString("(Photos / Impressions Area)", SmallFont, Brushes.LightGray,
                new RectangleF(x, y, w, boxH),
                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            y += boxH + 4;

            // Criminal History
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

            // Remarks
            y += 4;
            DrawLabeledCell(g, x, y, w, cellH, "Remarks", a.Remarks);
        }

        private static void DrawLabeledCell(Graphics g, float x, float y, float w, float h,
            string label, string value)
        {
            g.DrawRectangle(BorderPen, x, y, w, h);
            float labelW = Math.Min(w * 0.4f, 80);
            g.DrawString(label ?? "", LabelFont, Brushes.Black, x + 2, y + 2);
            g.DrawString(value ?? "", FieldFont, Brushes.Black, x + labelW + 2, y + 2);
        }

        private static void DrawCell(Graphics g, float x, float y, float w, float h,
            string text, Font font)
        {
            g.DrawRectangle(BorderPen, x, y, w, h);
            g.DrawString(text ?? "", font, Brushes.Black,
                new RectangleF(x + 2, y, w - 4, h),
                new StringFormat { LineAlignment = StringAlignment.Center });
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
    }
}
