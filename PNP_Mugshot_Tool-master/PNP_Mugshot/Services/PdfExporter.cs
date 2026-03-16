using System;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Services
{
    public static class PdfExporter
    {
        private const double PageWidth = 595;   // A4 points
        private const double PageHeight = 842;
        private const double Margin = 36;
        private const double CellHeight = 20;
        private const double HeaderHeight = 16;

        private static readonly XFont TitleFont = new XFont("Arial", 12, XFontStyle.Bold);
        private static readonly XFont HeaderFont = new XFont("Arial", 10, XFontStyle.Bold);
        private static readonly XFont LabelFont = new XFont("Arial", 8, XFontStyle.Bold);
        private static readonly XFont FieldFont = new XFont("Arial", 9, XFontStyle.Regular);
        private static readonly XFont SmallFont = new XFont("Arial", 7, XFontStyle.Regular);
        private static readonly XPen BorderPen = new XPen(XColors.Black, 0.5);

        public static void Export(PersonInfo person, ArrestInfo arrest, string outputPath)
        {
            using (var doc = new PdfDocument())
            {
                doc.Info.Title = "FGF-NHQ-FPID-2A";
                doc.Info.Author = "PNP Mugshot Tool";

                DrawPage1(doc, person);
                DrawPage2(doc, person, arrest);

                doc.Save(outputPath);
            }
        }

        private static void DrawPage1(PdfDocument doc, PersonInfo p)
        {
            var page = doc.AddPage();
            page.Width = PageWidth;
            page.Height = PageHeight;
            var gfx = XGraphics.FromPdfPage(page);

            double x = Margin;
            double y = Margin;
            double contentWidth = PageWidth - 2 * Margin;

            // Header row: C1 | PNP Control Number | CLASSIFICATION boxes
            double c1W = 30;
            double classLabelW = 80;
            double classBoxW = 20;
            double classTotalW = classLabelW + 5 * classBoxW;
            double ctrlW = contentWidth - c1W - classTotalW;

            DrawCell(gfx, x, y, c1W, CellHeight + 4, "C1", TitleFont, XStringFormats.Center);
            DrawLabeledField(gfx, x + c1W, y, ctrlW, CellHeight + 4, "PNP Control Number", p.PnpControlNumber);

            double cx = x + c1W + ctrlW;
            DrawCell(gfx, cx, y, classLabelW, CellHeight + 4, "CLASSIFICATION", LabelFont, XStringFormats.CenterRight);
            cx += classLabelW;
            for (int i = 1; i <= 5; i++)
            {
                string val = "";
                switch (i)
                {
                    case 1: val = p.ClassBox1; break;
                    case 2: val = p.ClassBox2; break;
                    case 3: val = p.ClassBox3; break;
                    case 4: val = p.ClassBox4; break;
                    case 5: val = p.ClassBox5; break;
                }
                DrawCell(gfx, cx, y, classBoxW, CellHeight + 4, val ?? "", FieldFont, XStringFormats.Center);
                cx += classBoxW;
            }
            y += CellHeight + 4;

            // Name row
            double[] nameCols = { contentWidth * 0.30, contentWidth * 0.30, contentWidth * 0.20, contentWidth * 0.20 };
            string[] nameLabels = { "Last Name", "First Name", "Middle Name", "Nick Name" };
            string[] nameValues = { p.LastName, p.FirstName, p.MiddleName, p.NickName };
            double nx = x;
            for (int i = 0; i < 4; i++)
            {
                DrawLabeledField(gfx, nx, y, nameCols[i], CellHeight, nameLabels[i], nameValues[i]);
                nx += nameCols[i];
            }
            y += CellHeight;

            // Bar Code Nr row
            double halfW = contentWidth / 2;
            DrawCell(gfx, x, y, halfW, CellHeight, "", FieldFont, XStringFormats.CenterLeft);
            DrawLabeledField(gfx, x + halfW, y, halfW, CellHeight, "Bar Code Nr", p.BarCodeNr);
            y += CellHeight;

            // Address / DOB / Sex
            double addrW = contentWidth * 0.50;
            double dobW = contentWidth * 0.30;
            double sexW = contentWidth * 0.20;
            DrawLabeledField(gfx, x, y, addrW, CellHeight, "Address", p.Address);
            DrawLabeledField(gfx, x + addrW, y, dobW, CellHeight, "Date of Birth",
                p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
            DrawLabeledField(gfx, x + addrW + dobW, y, sexW, CellHeight, "Sex", p.Sex);
            y += CellHeight;

            // Place of Birth / Citizenship / Occupation
            double thirdW = contentWidth / 3;
            DrawLabeledField(gfx, x, y, thirdW, CellHeight, "Place of Birth", p.PlaceOfBirth);
            DrawLabeledField(gfx, x + thirdW, y, thirdW, CellHeight, "Citizenship", p.Citizenship);
            DrawLabeledField(gfx, x + 2 * thirdW, y, thirdW, CellHeight, "Occupation", p.Occupation);
            y += CellHeight;

            // Build / Blood Type / FPC / REF
            double quarterW = contentWidth / 4;
            DrawLabeledField(gfx, x, y, quarterW, CellHeight, "Build", p.Build);
            DrawLabeledField(gfx, x + quarterW, y, quarterW, CellHeight, "Blood Type", p.BloodType);
            DrawLabeledField(gfx, x + 2 * quarterW, y, quarterW, CellHeight, "FPC", p.Fpc);
            DrawLabeledField(gfx, x + 3 * quarterW, y, quarterW, CellHeight, "REF", p.Ref);
            y += CellHeight;

            // Mugshot area — 4 images in a horizontal row
            double imgW = 108;
            double imgH = 144;
            double labelH = 14;
            double mugshotAreaH = imgH + labelH + 16;
            gfx.DrawRectangle(BorderPen, x, y, contentWidth, mugshotAreaH);

            string[] mugshotPaths = { p.MugshotFrontPath, p.MugshotSideLeftPath, p.MugshotSideRightPath, p.MugshotWholeBodyPath };
            string[] mugshotLabels = { "Front", "Side-Left", "Side-Right", "Whole Body" };
            double slotW = contentWidth / 4;

            for (int i = 0; i < 4; i++)
            {
                double slotX = x + i * slotW;
                double imgX = slotX + (slotW - imgW) / 2;
                double imgY = y + 4;

                if (!string.IsNullOrEmpty(mugshotPaths[i]) && File.Exists(mugshotPaths[i]))
                {
                    try
                    {
                        using (var img = XImage.FromFile(mugshotPaths[i]))
                            gfx.DrawImage(img, imgX, imgY, imgW, imgH);
                    }
                    catch { }
                }
                else
                {
                    var dashPen = new XPen(XColors.Gray, 0.5) { DashStyle = XDashStyle.Dash };
                    gfx.DrawRectangle(dashPen, imgX, imgY, imgW, imgH);
                }

                gfx.DrawString(mugshotLabels[i], SmallFont, XBrushes.DimGray,
                    new XRect(slotX, imgY + imgH + 2, slotW, labelH), XStringFormats.TopCenter);
            }
            y += mugshotAreaH;

            // Separator line
            y += 8;
            gfx.DrawLine(new XPen(XColors.Black, 2), x, y, x + contentWidth, y);
            y += 4;

            // Bottom stub
            DrawLabeledField(gfx, x, y, thirdW, CellHeight, "Police Station", p.PoliceStation);
            DrawLabeledField(gfx, x + thirdW, y, thirdW, CellHeight, "Arrest Nr.", p.ArrestNr);
            DrawLabeledField(gfx, x + 2 * thirdW, y, thirdW, CellHeight, "Barcode Number", p.BarcodeNumber);
            y += CellHeight;

            DrawLabeledField(gfx, x, y, contentWidth * 0.50, CellHeight, "Name",
                ((p.LastName ?? "") + ", " + (p.FirstName ?? "") + " " + (p.MiddleName ?? "")).Trim());
            DrawLabeledField(gfx, x + contentWidth * 0.50, y, contentWidth * 0.50, CellHeight,
                "Address", p.Address);
            y += CellHeight;

            DrawLabeledField(gfx, x, y, thirdW, CellHeight, "Date of Birth",
                p.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
            DrawLabeledField(gfx, x + thirdW, y, thirdW, CellHeight, "Sex", p.Sex);
            DrawLabeledField(gfx, x + 2 * thirdW, y, thirdW, CellHeight, "Citizenship", p.Citizenship);
        }

        private static void DrawPage2(PdfDocument doc, PersonInfo p, ArrestInfo a)
        {
            var page = doc.AddPage();
            page.Width = PageWidth;
            page.Height = PageHeight;
            var gfx = XGraphics.FromPdfPage(page);

            double x = Margin;
            double y = Margin;
            double contentWidth = PageWidth - 2 * Margin;

            // Header
            gfx.DrawString(Constants.Form.Page2Title, HeaderFont, XBrushes.Black, x, y + 12);
            gfx.DrawString(Constants.Form.Page2Revised, SmallFont, XBrushes.Black, x, y + 24);
            gfx.DrawString(Constants.Form.Page2Important, SmallFont, XBrushes.Black, x, y + 36);

            double centerX = x + contentWidth / 2;
            string[] headerLines = {
                Constants.Form.RepublicHeader,
                Constants.Form.NpcHeader,
                Constants.Form.PnpHeader,
                Constants.Form.ForensicHeader,
                Constants.Form.CampHeader
            };
            double hy = y;
            foreach (var line in headerLines)
            {
                var font = line == Constants.Form.PnpHeader ? HeaderFont : SmallFont;
                gfx.DrawString(line, font, XBrushes.Black,
                    new XRect(x, hy, contentWidth, 14), XStringFormats.TopCenter);
                hy += 14;
            }
            y += 76;

            // PNP Control Nr / Date Taken row
            double halfW = contentWidth / 2;
            DrawLabeledField(gfx, x, y, halfW, CellHeight, "PNP Control Nr.", a?.PnpControlNr);
            DrawLabeledField(gfx, x + halfW, y, halfW, CellHeight, "Date Taken",
                a?.DateTaken?.ToString("MM/dd/yyyy") ?? "");
            y += CellHeight;

            // Two-column body
            double colW = contentWidth / 2;

            // Left column
            string[][] leftRows = {
                new[] { "Region", a?.Region },
                new[] { "Province", a?.Province },
                new[] { "City", a?.City },
                new[] { "District", a?.District },
                new[] { "Barangay/Zone", a?.Barangay },
                new[] { "Police Station No.", a?.PoliceStationNo },
                new[] { "Business Address", a?.BusinessAddress },
                new[] { "Sig. of Person", a?.SignaturePersonFingerprinted },
                new[] { "Sig. of Official", a?.SignatureOfficialTaking },
                new[] { "Court / Final Disp.", a?.CourtDisposition }
            };

            double ly = y;
            foreach (var row in leftRows)
            {
                DrawLabeledField(gfx, x, ly, colW, CellHeight, row[0], row[1]);
                ly += CellHeight;
            }

            // Right column header
            gfx.DrawRectangle(BorderPen, XBrushes.WhiteSmoke, x + colW, y, colW, HeaderHeight);
            gfx.DrawString("APPREHENSION DATA", HeaderFont, XBrushes.Black,
                new XRect(x + colW, y, colW, HeaderHeight), XStringFormats.Center);
            double ry = y + HeaderHeight;

            string[][] rightRows = {
                new[] { "Case No.", a?.CaseNo },
                new[] { "Arrest No.", a?.ArrestNo },
                new[] { "Charge/Offense", a?.ChargeOrOffense },
                new[] { "Place of Arrest", a?.PlaceOfArrest },
                new[] { "Date of Arrest", a?.DateOfArrest?.ToString("MM/dd/yyyy") ?? "" },
                new[] { "Arresting Officer/s", a?.ArrestingOfficers },
                new[] { "Identifying Marks", a?.IdentifyingMarks }
            };

            foreach (var row in rightRows)
            {
                DrawLabeledField(gfx, x + colW, ry, colW, CellHeight, row[0], row[1]);
                ry += CellHeight;
            }

            // Photo in right column
            if (!string.IsNullOrEmpty(a?.PassportPhotoPath) && File.Exists(a.PassportPhotoPath))
            {
                try
                {
                    using (var img = XImage.FromFile(a.PassportPhotoPath))
                        gfx.DrawImage(img, x + contentWidth - 100, ry + 4, 80, 100);
                }
                catch { }
            }

            y = Math.Max(ly, ry) + 8;

            // Large empty box
            double boxH = 120;
            gfx.DrawRectangle(BorderPen, x, y, contentWidth, boxH);
            gfx.DrawString("(Photos / Impressions Area)", SmallFont, XBrushes.LightGray,
                new XRect(x, y, contentWidth, boxH), XStringFormats.Center);
            y += boxH + 8;

            // Criminal History table
            gfx.DrawString("CRIMINAL HISTORY", HeaderFont, XBrushes.Black, x, y + 10);
            y += 16;

            string[] colHeaders = { "", "1st Offense", "2nd Offense", "Alien / Naturalized" };
            string[] rowLabels = {
                "Region/Province", "Date Taken", "Date of Arrest", "Case No.",
                "Place of Arrest", "Charge/Offense", "Final Disposition",
                "Arresting Officer", "Identifying Marks"
            };

            double labelColW = 100;
            double dataColW = (contentWidth - labelColW) / 3;

            // Column headers
            double hx = x;
            foreach (var h in colHeaders)
            {
                double w = h == "" ? labelColW : dataColW;
                DrawCell(gfx, hx, y, w, HeaderHeight, h, LabelFont, XStringFormats.Center);
                hx += w;
            }
            y += HeaderHeight;

            CriminalHistoryEntry[] entries = {
                a?.FirstOffense ?? new CriminalHistoryEntry(),
                a?.SecondOffense ?? new CriminalHistoryEntry(),
                a?.AlienNaturalized ?? new CriminalHistoryEntry()
            };

            for (int r = 0; r < rowLabels.Length; r++)
            {
                DrawCell(gfx, x, y, labelColW, CellHeight, rowLabels[r], LabelFont, XStringFormats.CenterRight);
                double dx = x + labelColW;
                for (int c = 0; c < 3; c++)
                {
                    string val = GetHistoryValue(entries[c], r);
                    DrawCell(gfx, dx, y, dataColW, CellHeight, val, FieldFont, XStringFormats.CenterLeft);
                    dx += dataColW;
                }
                y += CellHeight;
            }

            // Remarks
            y += 4;
            DrawLabeledField(gfx, x, y, contentWidth, CellHeight, "Remarks", a?.Remarks);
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

        private static void DrawLabeledField(XGraphics gfx, double x, double y,
            double w, double h, string label, string value)
        {
            gfx.DrawRectangle(BorderPen, x, y, w, h);
            double labelW = Math.Min(w * 0.4, 80);
            gfx.DrawString(label ?? "", LabelFont, XBrushes.Black,
                new XRect(x + 2, y, labelW, h), XStringFormats.CenterLeft);
            gfx.DrawString(value ?? "", FieldFont, XBrushes.Black,
                new XRect(x + labelW + 2, y, w - labelW - 4, h), XStringFormats.CenterLeft);
        }

        private static void DrawCell(XGraphics gfx, double x, double y,
            double w, double h, string text, XFont font, XStringFormat format)
        {
            gfx.DrawRectangle(BorderPen, x, y, w, h);
            gfx.DrawString(text ?? "", font, XBrushes.Black, new XRect(x + 2, y, w - 4, h), format);
        }
    }
}
