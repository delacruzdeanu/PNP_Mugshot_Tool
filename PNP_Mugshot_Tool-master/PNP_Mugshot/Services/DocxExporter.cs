using System;
using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PNP_Mugshot.Models;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace PNP_Mugshot.Services
{
    public static class DocxExporter
    {
        private const string FontName = "Arial";
        private const string FontSizeLabel = "16";
        private const string FontSizeField = "18";
        private const string FontSizeHeader = "20";
        private const string FontSizeTitle = "24";
        private const int MinimumFontSize = 10;
        private const int FontSizeStep = 2;
        private const double DxaPerPoint = 20d;
        private const double AverageCharacterWidthFactor = 0.55d;

        public static void Export(FormData formData, string outputPath)
        {
            var person = formData.Person ?? new PersonInfo();
            var arrest = formData.Arrest;

            using (var doc = WordprocessingDocument.Create(outputPath, WordprocessingDocumentType.Document))
            {
                var mainPart = doc.AddMainDocumentPart();
                mainPart.Document = new Document(new Body());
                var body = mainPart.Document.Body;

                body.Append(new SectionProperties(
                    new PageSize { Width = 11906, Height = 16838 },
                    new PageMargin { Top = 720, Bottom = 720, Left = 720, Right = 720 }
                ));

                AddPage1(body, person, formData, mainPart);
                body.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
                AddPage2(body, person, arrest, formData, mainPart);
            }
        }

        public static void Export(PersonInfo person, ArrestInfo arrest, string outputPath)
        {
            var formData = new FormData { Person = person, Arrest = arrest };
            Export(formData, outputPath);
        }

        private static void AddPage1(Body body, PersonInfo p, FormData fd, MainDocumentPart mainPart)
        {
            var headerTable = CreateTable(1, 3, new[] { 800, 5500, 3000 });
            SetCellText(headerTable, 0, 0, "C1", FontSizeTitle, true);
            SetCellText(headerTable, 0, 1, "PNP Control Number: " + (p.PnpControlNumber ?? ""), FontSizeField, false);
            string classText = "CLASSIFICATION: " +
                (p.ClassBox1 ?? "") + " " + (p.ClassBox2 ?? "") + " " +
                (p.ClassBox3 ?? "") + " " + (p.ClassBox4 ?? "") + " " + (p.ClassBox5 ?? "");
            SetCellText(headerTable, 0, 2, classText.Trim(), FontSizeLabel, true);
            body.Append(headerTable);

            var nameTable = CreateTable(1, 4, new[] { 2400, 2400, 2200, 2300 });
            SetCellText(nameTable, 0, 0, "Last Name: " + (p.LastName ?? ""), FontSizeField, false);
            SetCellText(nameTable, 0, 1, "First Name: " + (p.FirstName ?? ""), FontSizeField, false);
            SetCellText(nameTable, 0, 2, "Middle Name: " + (p.MiddleName ?? ""), FontSizeField, false);
            SetCellText(nameTable, 0, 3, "Nick Name: " + (p.NickName ?? ""), FontSizeField, false);
            body.Append(nameTable);

            var bcTable = CreateTable(1, 2, new[] { 4600, 4700 });
            SetCellText(bcTable, 0, 0, "", FontSizeField, false);
            SetCellText(bcTable, 0, 1, "Bar Code Nr: " + (p.BarCodeNr ?? ""), FontSizeField, false);
            body.Append(bcTable);

            var addrTable = CreateTable(1, 3, new[] { 4000, 3000, 2300 });
            SetCellText(addrTable, 0, 0, "Address: " + (p.Address ?? ""), FontSizeField, false);
            SetCellText(addrTable, 0, 1, "Date of Birth: " + (p.DateOfBirth?.ToString("MM/dd/yyyy") ?? ""), FontSizeField, false);
            SetCellText(addrTable, 0, 2, "Sex: " + (p.Sex ?? ""), FontSizeField, false);
            body.Append(addrTable);

            var detailTable = CreateTable(1, 3, new[] { 3100, 3100, 3100 });
            SetCellText(detailTable, 0, 0, "Place of Birth: " + (p.PlaceOfBirth ?? ""), FontSizeField, false);
            SetCellText(detailTable, 0, 1, "Citizenship: " + (p.Citizenship ?? ""), FontSizeField, false);
            SetCellText(detailTable, 0, 2, "Occupation: " + (p.Occupation ?? ""), FontSizeField, false);
            body.Append(detailTable);

            var afisTable = CreateTable(1, 4, new[] { 2400, 2400, 2200, 2300 });
            SetCellText(afisTable, 0, 0, "Build: " + (p.Build ?? ""), FontSizeField, false);
            SetCellText(afisTable, 0, 1, "Blood Type: " + (p.BloodType ?? ""), FontSizeField, false);
            SetCellText(afisTable, 0, 2, "FPC: " + (p.Fpc ?? ""), FontSizeField, false);
            SetCellText(afisTable, 0, 3, "REF: " + (p.Ref ?? ""), FontSizeField, false);
            body.Append(afisTable);

            body.Append(new Paragraph());

            byte[][] mugshotByteArrays = { fd.MugshotFrontBytes, fd.MugshotSideLeftBytes, fd.MugshotSideRightBytes, fd.MugshotWholeBodyBytes };
            string[] mugshotPaths = { p.MugshotFrontPath, p.MugshotSideLeftPath, p.MugshotSideRightPath, p.MugshotWholeBodyPath };
            string[] mugshotLabels = { "Front", "Side-Left", "Side-Right", "Whole Body" };
            long mugImgW = 1080000;
            long mugImgH = 1440000;

            var mugTable = CreateTable(2, 4, new[] { 2325, 2325, 2325, 2325 });
            for (int i = 0; i < 4; i++)
            {
                bool inserted = false;

                if (mugshotByteArrays[i] != null && mugshotByteArrays[i].Length > 0)
                {
                    inserted = AddImageBytesToCell(mugTable, 0, i, mainPart, mugshotByteArrays[i], mugImgW, mugImgH, i);
                }

                if (!inserted && !string.IsNullOrEmpty(mugshotPaths[i]) && File.Exists(mugshotPaths[i]))
                {
                    AddImageToCell(mugTable, 0, i, mainPart, mugshotPaths[i], mugImgW, mugImgH, i);
                    inserted = true;
                }

                if (!inserted)
                    SetCellText(mugTable, 0, i, "[ No Photo ]", FontSizeLabel, false);

                SetCellText(mugTable, 1, i, mugshotLabels[i], FontSizeLabel, true);
            }
            body.Append(mugTable);
            body.Append(new Paragraph());

            var stubTable = CreateTable(1, 3, new[] { 3100, 3100, 3100 });
            SetCellText(stubTable, 0, 0, "Police Station: " + (p.PoliceStation ?? ""), FontSizeField, false);
            SetCellText(stubTable, 0, 1, "Arrest Nr.: " + (p.ArrestNr ?? ""), FontSizeField, false);
            SetCellText(stubTable, 0, 2, "Barcode Number: " + (p.BarcodeNumber ?? ""), FontSizeField, false);
            body.Append(stubTable);
        }

        private static void AddPage2(Body body, PersonInfo p, ArrestInfo a, FormData fd, MainDocumentPart mainPart)
        {
            body.Append(CreateParagraph(Constants.Form.Page2Title, FontSizeHeader, true));
            body.Append(CreateParagraph(Constants.Form.Page2Revised, FontSizeLabel, false));
            body.Append(CreateCenteredParagraph(Constants.Form.RepublicHeader, FontSizeLabel));
            body.Append(CreateCenteredParagraph(Constants.Form.NpcHeader, FontSizeLabel));
            body.Append(CreateCenteredParagraph(Constants.Form.PnpHeader, FontSizeHeader));
            body.Append(CreateCenteredParagraph(Constants.Form.ForensicHeader, FontSizeLabel));
            body.Append(CreateCenteredParagraph(Constants.Form.CampHeader, FontSizeLabel));

            var ctrlTable = CreateTable(1, 2, new[] { 4650, 4650 });
            SetCellText(ctrlTable, 0, 0, "PNP Control Nr.: " + (a?.PnpControlNr ?? ""), FontSizeField, false);
            SetCellText(ctrlTable, 0, 1, "Date Taken: " + (a?.DateTaken?.ToString("MM/dd/yyyy") ?? ""), FontSizeField, false);
            body.Append(ctrlTable);

            var mainTable = CreateTable(1, 2, new[] { 4650, 4650 });

            string leftContent =
                "Region: " + (a?.Region ?? "") + "\n" +
                "Province: " + (a?.Province ?? "") + "\n" +
                "City: " + (a?.City ?? "") + "\n" +
                "District: " + (a?.District ?? "") + "\n" +
                "Barangay/Zone: " + (a?.Barangay ?? "") + "\n" +
                "Police Station No.: " + (a?.PoliceStationNo ?? "") + "\n" +
                "Business Address: " + (a?.BusinessAddress ?? "") + "\n" +
                "Signature of Person: " + (a?.SignaturePersonFingerprinted ?? "") + "\n" +
                "Signature of Official: " + (a?.SignatureOfficialTaking ?? "") + "\n" +
                "Court / Final Disposition: " + (a?.CourtDisposition ?? "");

            string rightContent =
                "APPREHENSION DATA\n" +
                "Case No.: " + (a?.CaseNo ?? "") + "\n" +
                "Arrest No.: " + (a?.ArrestNo ?? "") + "\n" +
                "Charge/Offense: " + (a?.ChargeOrOffense ?? "") + "\n" +
                "Place of Arrest: " + (a?.PlaceOfArrest ?? "") + "\n" +
                "Date of Arrest: " + (a?.DateOfArrest?.ToString("MM/dd/yyyy") ?? "") + "\n" +
                "Arresting Officer/s: " + (a?.ArrestingOfficers ?? "") + "\n" +
                "Identifying Marks: " + (a?.IdentifyingMarks ?? "");

            SetCellMultilineText(mainTable, 0, 0, leftContent, FontSizeField);
            SetCellMultilineText(mainTable, 0, 1, rightContent, FontSizeField);
            body.Append(mainTable);

            bool photoInserted = false;
            if (fd.PassportPhotoBytes != null && fd.PassportPhotoBytes.Length > 0)
            {
                photoInserted = TryAddImageBytesToBody(body, mainPart, fd.PassportPhotoBytes, 800000, 1000000, 20);
            }
            if (!photoInserted && !string.IsNullOrEmpty(a?.PassportPhotoPath) && File.Exists(a.PassportPhotoPath))
            {
                AddImage(body, mainPart, a.PassportPhotoPath, 800000, 1000000);
            }

            body.Append(new Paragraph());
            body.Append(CreateParagraph("CRIMINAL HISTORY", FontSizeHeader, true));

            string[] rowLabels = {
                "Region/Province", "Date Taken", "Date of Arrest", "Case No.",
                "Place of Arrest", "Charge/Offense", "Final Disposition",
                "Arresting Officer", "Identifying Marks"
            };

            var histTable = CreateTable(rowLabels.Length + 1, 4, new[] { 2200, 2300, 2300, 2500 });

            SetCellText(histTable, 0, 0, "", FontSizeLabel, true);
            SetCellText(histTable, 0, 1, "1st Offense", FontSizeLabel, true);
            SetCellText(histTable, 0, 2, "2nd Offense", FontSizeLabel, true);
            SetCellText(histTable, 0, 3, "Alien / Naturalized", FontSizeLabel, true);

            CriminalHistoryEntry[] entries = {
                a?.FirstOffense ?? new CriminalHistoryEntry(),
                a?.SecondOffense ?? new CriminalHistoryEntry(),
                a?.AlienNaturalized ?? new CriminalHistoryEntry()
            };

            for (int r = 0; r < rowLabels.Length; r++)
            {
                SetCellText(histTable, r + 1, 0, rowLabels[r], FontSizeLabel, true);
                for (int c = 0; c < 3; c++)
                    SetCellText(histTable, r + 1, c + 1, GetHistoryValue(entries[c], r), FontSizeField, false);
            }
            body.Append(histTable);

            body.Append(new Paragraph());
            body.Append(CreateParagraph("Remarks: " + (a?.Remarks ?? ""), FontSizeField, false));
        }

        private static Table CreateTable(int rows, int cols, int[] colWidths)
        {
            var table = new Table();
            var tblProp = new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new RightBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "000000" }
                ),
                new TableWidth { Width = "9300", Type = TableWidthUnitValues.Dxa }
            );
            table.Append(tblProp);

            var grid = new TableGrid();
            foreach (var w in colWidths)
                grid.Append(new GridColumn { Width = w.ToString() });
            table.Append(grid);

            for (int r = 0; r < rows; r++)
            {
                var tr = new TableRow();
                for (int c = 0; c < cols; c++)
                {
                    var tc = new TableCell();
                    var cellProps = new TableCellProperties(
                        new TableCellWidth { Width = colWidths[c].ToString(), Type = TableWidthUnitValues.Dxa },
                        new NoWrap { Val = OnOffOnlyValues.Off }
                    );
                    tc.Append(cellProps);
                    tc.Append(new Paragraph(new Run(new Text(""))));
                    tr.Append(tc);
                }
                table.Append(tr);
            }

            return table;
        }

        private static void SetCellText(Table table, int row, int col, string text, string fontSize, bool bold)
        {
            var tr = GetRow(table, row);
            if (tr == null) return;
            var tc = GetCell(tr, col);
            if (tc == null) return;

            tc.RemoveAllChildren<Paragraph>();
            string fittedFontSize = FitFontSizeToCell(text, fontSize, GetCellWidth(tc));
            var run = new Run();
            var rp = new RunProperties(
                new RunFonts { Ascii = FontName, HighAnsi = FontName },
                new FontSize { Val = fittedFontSize }
            );
            if (bold) rp.Append(new Bold());
            run.Append(rp);
            run.Append(new Text(text ?? "") { Space = SpaceProcessingModeValues.Preserve });
            tc.Append(new Paragraph(run));
        }

        private static void SetCellMultilineText(Table table, int row, int col, string text, string fontSize)
        {
            var tr = GetRow(table, row);
            if (tr == null) return;
            var tc = GetCell(tr, col);
            if (tc == null) return;

            tc.RemoveAllChildren<Paragraph>();
            var lines = (text ?? "").Split('\n');
            string fittedFontSize = FitFontSizeToCell(text, fontSize, GetCellWidth(tc));
            foreach (var line in lines)
            {
                var run = new Run();
                run.Append(new RunProperties(
                    new RunFonts { Ascii = FontName, HighAnsi = FontName },
                    new FontSize { Val = fittedFontSize }
                ));
                run.Append(new Text(line) { Space = SpaceProcessingModeValues.Preserve });
                tc.Append(new Paragraph(run));
            }
        }

        private static string FitFontSizeToCell(string text, string requestedFontSize, int cellWidthDxa)
        {
            if (string.IsNullOrEmpty(text) || cellWidthDxa <= 0)
                return requestedFontSize;

            int fontSize = ParseFontSize(requestedFontSize);
            while (fontSize > MinimumFontSize && EstimatedLineCount(text, cellWidthDxa, fontSize) > 1)
                fontSize -= FontSizeStep;

            return Math.Max(fontSize, MinimumFontSize).ToString();
        }

        private static int EstimatedLineCount(string text, int cellWidthDxa, int halfPointFontSize)
        {
            double cellWidthPoints = cellWidthDxa / DxaPerPoint;
            double fontPoints = halfPointFontSize / 2d;
            double averageCharacterWidth = Math.Max(1d, fontPoints * AverageCharacterWidthFactor);
            int charactersPerLine = Math.Max(1, (int)(cellWidthPoints / averageCharacterWidth));
            return (int)Math.Ceiling((text ?? "").Length / (double)charactersPerLine);
        }

        private static int ParseFontSize(string fontSize)
        {
            if (int.TryParse(fontSize, out int result))
                return result;

            return int.Parse(FontSizeField);
        }

        private static int GetCellWidth(TableCell cell)
        {
            var cellWidth = cell?.GetFirstChild<TableCellProperties>()?.GetFirstChild<TableCellWidth>()?.Width;
            if (cellWidth != null && int.TryParse(cellWidth, out int width))
                return width;

            return 0;
        }

        private static TableRow GetRow(Table table, int index)
        {
            int i = 0;
            foreach (var child in table.Elements<TableRow>())
            {
                if (i == index) return child;
                i++;
            }
            return null;
        }

        private static TableCell GetCell(TableRow row, int index)
        {
            int i = 0;
            foreach (var child in row.Elements<TableCell>())
            {
                if (i == index) return child;
                i++;
            }
            return null;
        }

        private static Paragraph CreateParagraph(string text, string fontSize, bool bold)
        {
            var run = new Run();
            var rp = new RunProperties(
                new RunFonts { Ascii = FontName, HighAnsi = FontName },
                new FontSize { Val = fontSize }
            );
            if (bold) rp.Append(new Bold());
            run.Append(rp);
            run.Append(new Text(text ?? "") { Space = SpaceProcessingModeValues.Preserve });
            return new Paragraph(run);
        }

        private static Paragraph CreateCenteredParagraph(string text, string fontSize)
        {
            var run = new Run();
            run.Append(new RunProperties(
                new RunFonts { Ascii = FontName, HighAnsi = FontName },
                new FontSize { Val = fontSize }
            ));
            run.Append(new Text(text ?? "") { Space = SpaceProcessingModeValues.Preserve });
            var para = new Paragraph(run);
            para.ParagraphProperties = new ParagraphProperties(
                new Justification { Val = JustificationValues.Center }
            );
            return para;
        }

        private static void AddImage(Body body, MainDocumentPart mainPart, string imagePath, long widthEmu, long heightEmu)
        {
            var imagePart = mainPart.AddImagePart(ImagePartType.Png);
            using (var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read))
                imagePart.FeedData(fs);

            string relId = mainPart.GetIdOfPart(imagePart);
            AppendInlineImageParagraph(body, relId, widthEmu, heightEmu, 1, "Mugshot");
        }

        private static bool TryAddImageBytesToBody(Body body, MainDocumentPart mainPart, byte[] imageBytes, long widthEmu, long heightEmu, uint docPropId)
        {
            if (imageBytes == null || imageBytes.Length == 0) return false;
            try
            {
                var imagePart = mainPart.AddImagePart(ImagePartType.Png);
                imagePart.FeedData(new MemoryStream(imageBytes));
                string relId = mainPart.GetIdOfPart(imagePart);
                AppendInlineImageParagraph(body, relId, widthEmu, heightEmu, docPropId, "PassportPhoto");
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void AppendInlineImageParagraph(Body body, string relId, long widthEmu, long heightEmu, uint docPropId, string name)
        {
            var element = CreateInlineDrawing(relId, widthEmu, heightEmu, docPropId, name);
            var para = new Paragraph(new Run(element));
            para.ParagraphProperties = new ParagraphProperties(
                new Justification { Val = JustificationValues.Center });
            body.Append(para);
        }

        private static void AddImageToCell(Table table, int row, int col,
            MainDocumentPart mainPart, string imagePath, long widthEmu, long heightEmu, int imageIndex)
        {
            var tr = GetRow(table, row);
            if (tr == null) return;
            var tc = GetCell(tr, col);
            if (tc == null) return;

            var imagePart = mainPart.AddImagePart(ImagePartType.Png);
            using (var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read))
                imagePart.FeedData(fs);

            string relId = mainPart.GetIdOfPart(imagePart);
            uint docPropId = (uint)(10 + imageIndex);

            tc.RemoveAllChildren<Paragraph>();
            var element = CreateInlineDrawing(relId, widthEmu, heightEmu, docPropId, "Mugshot" + imageIndex);
            var para = new Paragraph(new Run(element));
            para.ParagraphProperties = new ParagraphProperties(
                new Justification { Val = JustificationValues.Center });
            tc.Append(para);
        }

        private static bool AddImageBytesToCell(Table table, int row, int col,
            MainDocumentPart mainPart, byte[] imageBytes, long widthEmu, long heightEmu, int imageIndex)
        {
            if (imageBytes == null || imageBytes.Length == 0) return false;

            var tr = GetRow(table, row);
            if (tr == null) return false;
            var tc = GetCell(tr, col);
            if (tc == null) return false;

            try
            {
                var imagePart = mainPart.AddImagePart(ImagePartType.Png);
                imagePart.FeedData(new MemoryStream(imageBytes));
                string relId = mainPart.GetIdOfPart(imagePart);
                uint docPropId = (uint)(10 + imageIndex);

                tc.RemoveAllChildren<Paragraph>();
                var element = CreateInlineDrawing(relId, widthEmu, heightEmu, docPropId, "Mugshot" + imageIndex);
                var para = new Paragraph(new Run(element));
                para.ParagraphProperties = new ParagraphProperties(
                    new Justification { Val = JustificationValues.Center });
                tc.Append(para);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static Drawing CreateInlineDrawing(string relId, long widthEmu, long heightEmu, uint docPropId, string name)
        {
            return new Drawing(
                new DW.Inline(
                    new DW.Extent { Cx = widthEmu, Cy = heightEmu },
                    new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 },
                    new DW.DocProperties { Id = docPropId, Name = name },
                    new DW.NonVisualGraphicFrameDrawingProperties(
                        new A.GraphicFrameLocks { NoChangeAspect = true }),
                    new A.Graphic(
                        new A.GraphicData(
                            new PIC.Picture(
                                new PIC.NonVisualPictureProperties(
                                    new PIC.NonVisualDrawingProperties { Id = 0, Name = name + ".png" },
                                    new PIC.NonVisualPictureDrawingProperties()),
                                new PIC.BlipFill(
                                    new A.Blip { Embed = relId },
                                    new A.Stretch(new A.FillRectangle())),
                                new PIC.ShapeProperties(
                                    new A.Transform2D(
                                        new A.Offset { X = 0, Y = 0 },
                                        new A.Extents { Cx = widthEmu, Cy = heightEmu }),
                                    new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }))
                        ) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })
                ) { DistanceFromTop = 0, DistanceFromBottom = 0, DistanceFromLeft = 0, DistanceFromRight = 0 });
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
