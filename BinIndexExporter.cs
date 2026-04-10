using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace OrganPipeApp
{
    public static class BinIndexExporter
    {
        public static void Export(
            MultiBinPacker packer,
            List<(int PipeIndex, int Midi, string Label)> pipes,
            string outputDir)
        {
            ExcelPackage.License.SetNonCommercialOrganization("My Noncommercial organization");

            // Bouw opzoektabel: id → bin nummer (1-based)
            // id formaat: {pipenummer}{onderdeel}bbox  bijv. "1S1bbox" = pipe 1, onderdeel "S1"
            var idToBin = new Dictionary<string, int>();
            for (int b = 0; b < packer.Bins.Count; b++)
                foreach (var r in packer.Bins[b].PackedRects)
                    idToBin[r.Id] = b + 1;

            // Extraheer unieke onderdeel-namen
            // Splits op eerste niet-cijfer karakter na het pijpnummer prefix
            var partNames = new HashSet<string>();

            foreach (var id in idToBin.Keys)
            {
                // Verwijder "bbox" suffix
                if (!id.EndsWith("bbox")) continue;
                string withoutBbox = id.Substring(0, id.Length - 4);

                // Sla cijfers aan het begin over (= pijpnummer)
                int i = 0;
                while (i < withoutBbox.Length && char.IsDigit(withoutBbox[i])) i++;

                string partName = withoutBbox.Substring(i);
                if (!string.IsNullOrEmpty(partName))
                    partNames.Add(partName);
            }

            var sortedParts = partNames.OrderBy(p => p).ToList();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Bin Index");

            var clrHeader = Color.FromArgb(0x2E, 0x40, 0x57);
            var clrAlt = Color.FromArgb(0xF2, 0xF6, 0xFA);
            var clrEmpty = Color.FromArgb(0xF8, 0xD7, 0xDA);

            // ── Rij 1: kolomhoofden ──────────────────────────────────
            ws.Cells[1, 1].Value = "Pijp #";
            ws.Cells[1, 2].Value = "Noot";

            foreach (int col in new[] { 1, 2 })
            {
                var cell = ws.Cells[1, col];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Name = "Arial";
                cell.Style.Font.Size = 10;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(clrHeader);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                SetBorder(cell);
            }

            for (int c = 0; c < sortedParts.Count; c++)
            {
                var cell = ws.Cells[1, c + 3];
                cell.Value = sortedParts[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Name = "Arial";
                cell.Style.Font.Size = 10;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(clrHeader);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.WrapText = true;
                SetBorder(cell);
            }
            ws.Row(1).Height = 36;

            // ── Rijen 2+: data ───────────────────────────────────────
            for (int i = 0; i < pipes.Count; i++)
            {
                var (pipeIndex, midi, label) = pipes[i];
                int row = i + 2;
                bool alt = i % 2 == 0;

                ws.Cells[row, 1].Value = pipeIndex;
                ws.Cells[row, 2].Value = label;

                foreach (int col in new[] { 1, 2 })
                {
                    var cell = ws.Cells[row, col];
                    cell.Style.Font.Name = "Arial";
                    cell.Style.Font.Size = 10;
                    cell.Style.Font.Bold = true;
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    SetBorder(cell);
                    if (alt)
                    {
                        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        cell.Style.Fill.BackgroundColor.SetColor(clrAlt);
                    }
                }

                for (int c = 0; c < sortedParts.Count; c++)
                {
                    // id = {pipenummer}{onderdeel}bbox
                    string partId = pipeIndex.ToString() + sortedParts[c] + "bbox";
                    var cell = ws.Cells[row, c + 3];
                    cell.Style.Font.Name = "Arial";
                    cell.Style.Font.Size = 10;
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    SetBorder(cell);

                    if (idToBin.TryGetValue(partId, out int binNr))
                    {
                        cell.Value = binNr;
                        if (alt)
                        {
                            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(clrAlt);
                        }
                    }
                    else
                    {
                        cell.Value = "-";
                        cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        cell.Style.Fill.BackgroundColor.SetColor(clrEmpty);
                    }
                }
            }

            // ── Kolombreedtes ────────────────────────────────────────
            ws.Column(1).Width = 8;
            ws.Column(2).Width = 8;
            for (int c = 0; c < sortedParts.Count; c++)
                ws.Column(c + 3).Width = 7;

            // ── Bevroren rij + autofilter ─────────────────────────────
            ws.View.FreezePanes(2, 3);
            ws.Cells[1, 1, 1, sortedParts.Count + 2].AutoFilter = true;

            // ── Opslaan ──────────────────────────────────────────────
            string path = Path.Combine(outputDir, "bin_index.xlsx");
            package.SaveAs(new FileInfo(path));
        }

        private static void SetBorder(ExcelRange cell)
        {
            var b = cell.Style.Border;
            b.Left.Style = b.Right.Style =
            b.Top.Style = b.Bottom.Style = ExcelBorderStyle.Thin;
            b.Left.Color.SetColor(Color.LightGray);
            b.Right.Color.SetColor(Color.LightGray);
            b.Top.Color.SetColor(Color.LightGray);
            b.Bottom.Color.SetColor(Color.LightGray);
        }
    }
}