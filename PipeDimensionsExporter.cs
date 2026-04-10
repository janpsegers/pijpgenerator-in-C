using System;
using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace OrganPipeApp
{
    /// <summary>
    /// Schrijft de berekende pijpdimensies naar een Excel-bestand.
    /// Aanroepen tussen OrganPipe.CalculateDimensions() en OrganPipeGenerator.
    /// Vereist: NuGet pakket EPPlus (OfficeOpenXml).
    /// </summary>
    public static class PipeDimensionsExporter
    {
        // Kolom-definities: (header, eenheid, breedte, is_invoer)
        private static readonly (string Header, string Unit, double Width, bool IsInput)[] Columns =
        {
            ("Pijp #",          "",      6,  true),
            ("MIDI",            "",      7,  true),
            ("Noot",            "",      8,  true),
            ("Frequentie",      "Hz",   11,  false),
            ("Pijplengte",      "mm",   13,  false),
            ("Gecorr. lengte",  "mm",   15,  false),
            ("Diameter",        "mm",   11,  false),
            ("Breedte W",       "mm",   11,  false),
            ("Diepte D",        "mm",   11,  false),
            ("Mondhoogte",      "mm",   12,  false),
            ("Mondbreedte",     "mm",   13,  false),
            ("Windsheet",       "mm",   13,  false),
            ("Luchtstroom",     "mm³/s",13,  false),
            ("Voethoogte",      "mm",   11,  true),
            ("Wanddikte",       "mm",   10,  true),
            ("Leerdikte",       "mm",   10,  true),
            ("Open pijp",       "",      9,  true),
        };

        public static void Export(
            List<(int PipeIndex, int Midi, OrganPipe Pipe)> pipes,
            double footHeight,
            double wallThickness,
            double leatherThickness,
            bool isOpen,
            string outputDir)
        {
            ExcelPackage.License.SetNonCommercialOrganization("My Noncommercial organization");

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Pijp Dimensies");

            // Kleuren
            var clrHeader   = Color.FromArgb(0x2E, 0x40, 0x57);   // donkerblauw
            var clrAlt      = Color.FromArgb(0xF2, 0xF6, 0xFA);   // lichtblauw
            var clrInput    = Color.FromArgb(0x00, 0x00, 0xCC);   // blauw = invoer
            var clrCalc     = Color.FromArgb(0x00, 0x00, 0x00);   // zwart = berekend

            // ── Rij 1: eenheden ──────────────────────────────────────
            for (int c = 0; c < Columns.Length; c++)
            {
                var cell = ws.Cells[1, c + 1];
                cell.Value = Columns[c].Unit;
                cell.Style.Font.Name  = "Arial";
                cell.Style.Font.Size  = 8;
                cell.Style.Font.Italic = true;
                cell.Style.Font.Color.SetColor(Color.Gray);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            // ── Rij 2: kolomhoofden ──────────────────────────────────
            for (int c = 0; c < Columns.Length; c++)
            {
                var cell = ws.Cells[2, c + 1];
                cell.Value = Columns[c].Header;
                cell.Style.Font.Name  = "Arial";
                cell.Style.Font.Size  = 10;
                cell.Style.Font.Bold  = true;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(clrHeader);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.VerticalAlignment   = ExcelVerticalAlignment.Center;
                cell.Style.WrapText = true;
                SetBorder(cell);
            }
            ws.Row(2).Height = 36;

            // ── Rijen 3+: data ───────────────────────────────────────
            var noteNames = new[] { "C","C#","D","D#","E","F","F#","G","G#","A","A#","B" };

            for (int i = 0; i < pipes.Count; i++)
            {
                var (pipeIndex, midi, pipe) = pipes[i];
                int row = 3 + i;
                bool alt = i % 2 == 0;

                string note   = noteNames[midi % 12] + (midi / 12 - 1);
                double corrLen = isOpen
                    ? pipe.PipeLength - 2 * pipe.DepthRectangular
                    : pipe.PipeLength - pipe.DepthRectangular;

                var values = new object[]
                {
                    pipeIndex,
                    midi,
                    note,
                    Math.Round(pipe.Frequency,        2),
                    Math.Round(pipe.PipeLength,       1),
                    Math.Round(corrLen,               1),
                    Math.Round(pipe.PipeDiameter,     2),
                    Math.Round(pipe.WidthRectangular, 2),
                    Math.Round(pipe.DepthRectangular, 2),
                    Math.Round(pipe.MouthHeight,      3),
                    Math.Round(pipe.MouthWidth,       2),
                    Math.Round(pipe.Windsheet,        5),
                    Math.Round(pipe.Airflow,          2),
                    Math.Round(footHeight,            2),
                    Math.Round(wallThickness,         2),
                    Math.Round(leatherThickness,      2),
                    isOpen ? "Open" : "Gesloten",
                };

                for (int c = 0; c < Columns.Length; c++)
                {
                    var cell = ws.Cells[row, c + 1];
                    cell.Value = values[c];
                    cell.Style.Font.Name = "Arial";
                    cell.Style.Font.Size = 10;
                    cell.Style.Font.Color.SetColor(Columns[c].IsInput ? clrInput : clrCalc);
                    cell.Style.HorizontalAlignment = values[c] is string
                        ? ExcelHorizontalAlignment.Center
                        : ExcelHorizontalAlignment.Right;
                    SetBorder(cell);

                    if (alt)
                    {
                        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        cell.Style.Fill.BackgroundColor.SetColor(clrAlt);
                    }

                    // Getalopmaak
                    string unit = Columns[c].Unit;
                    if (unit == "Hz" || unit == "mm")    cell.Style.Numberformat.Format = "0.00";
                    if (unit == "mm³/s")                 cell.Style.Numberformat.Format = "0.00";
                    if (Columns[c].Header == "Windsheet") cell.Style.Numberformat.Format = "0.00000";
                }
            }

            // ── Kolombreedtes ────────────────────────────────────────
            for (int c = 0; c < Columns.Length; c++)
                ws.Column(c + 1).Width = Columns[c].Width;

            // ── Bevroren rijen + autofilter ──────────────────────────
            ws.View.FreezePanes(3, 1);
            ws.Cells[2, 1, 2, Columns.Length].AutoFilter = true;

            // ── Opslaan ──────────────────────────────────────────────
            string path = Path.Combine(outputDir, "pijp_dimensies.xlsx");
            package.SaveAs(new FileInfo(path));
        }

        private static void SetBorder(ExcelRange cell)
        {
            var b = cell.Style.Border;
            b.Left.Style   = b.Right.Style  =
            b.Top.Style    = b.Bottom.Style = ExcelBorderStyle.Thin;
            b.Left.Color.SetColor(Color.LightGray);
            b.Right.Color.SetColor(Color.LightGray);
            b.Top.Color.SetColor(Color.LightGray);
            b.Bottom.Color.SetColor(Color.LightGray);
        }
    }
}
