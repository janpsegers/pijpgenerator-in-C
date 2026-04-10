using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace OrganPipeApp
{
    // --- 0. ALGORITHM ENUM ---

    public enum PackingAlgorithm
    {
        BinaryTree,
        Skyline
    }

    // --- 1. DATA MODELS ---

    public class PackableRect
    {
        public string Id { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        public PackableRect(string id, int width, int height)
        {
            Id = id;
            Width = width;
            Height = height;
        }
    }

    // --- 2. BIN ---

    public class Bin
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public List<PackableRect> PackedRects { get; private set; }
        private PackingAlgorithm _algorithm;

        // BinaryTree
        private class Node
        {
            public int X, Y, Width, Height;
            public Node Right;
            public Node Down;
            public bool IsOccupied;
        }
        private Node _rootNode;

        // Skyline
        private List<(int X, int Y)> _skyline;

        public Bin(int width, int height, PackingAlgorithm algorithm = PackingAlgorithm.Skyline)
        {
            Width = width;
            Height = height;
            PackedRects = new List<PackableRect>();
            _algorithm = algorithm;

            _rootNode = new Node { X = 0, Y = 0, Width = width, Height = height };
            _skyline = new List<(int X, int Y)> { (0, 0), (width, height) };
        }

        public bool TryInsert(PackableRect rect)
        {
            return _algorithm == PackingAlgorithm.Skyline
                ? TryInsertSkyline(rect)
                : TryInsertBinaryTree(rect);
        }

        // --- BinaryTree ---

        private bool TryInsertBinaryTree(PackableRect rect)
        {
            Node placementNode = FindNode(_rootNode, rect.Width, rect.Height);
            if (placementNode != null)
            {
                rect.X = placementNode.X;
                rect.Y = placementNode.Y;
                PackedRects.Add(rect);

                placementNode.IsOccupied = true;
                placementNode.Down = new Node
                {
                    X = placementNode.X,
                    Y = placementNode.Y + rect.Height,
                    Width = placementNode.Width,
                    Height = placementNode.Height - rect.Height
                };
                placementNode.Right = new Node
                {
                    X = placementNode.X + rect.Width,
                    Y = placementNode.Y,
                    Width = placementNode.Width - rect.Width,
                    Height = rect.Height
                };
                return true;
            }
            return false;
        }

        private Node FindNode(Node currentNode, int w, int h)
        {
            if (currentNode == null) return null;
            if (currentNode.IsOccupied)
            {
                Node nextNode = FindNode(currentNode.Right, w, h);
                return nextNode ?? FindNode(currentNode.Down, w, h);
            }
            else if (w <= currentNode.Width && h <= currentNode.Height)
                return currentNode;
            return null;
        }

        // --- Skyline ---
        // Gebruikt een hoogtes-array: per x-positie de huidige hoogte.

        private int[] _heights;

        private bool TryInsertSkyline(PackableRect rect)
        {
            if (_heights == null) _heights = new int[Width];

            int bestX = -1, bestY = int.MaxValue;

            for (int x = 0; x <= Width - rect.Width; x++)
            {
                int y = 0;
                for (int dx = 0; dx < rect.Width; dx++)
                    y = Math.Max(y, _heights[x + dx]);

                if (y + rect.Height <= Height && y < bestY)
                {
                    bestY = y;
                    bestX = x;
                }
            }

            if (bestX == -1) return false;

            rect.X = bestX;
            rect.Y = bestY;
            PackedRects.Add(rect);

            for (int dx = 0; dx < rect.Width; dx++)
                _heights[bestX + dx] = bestY + rect.Height;

            return true;
        }

        private int GetMaxY(int x, int width)
        {
            int maxY = 0;
            for (int i = 0; i < _skyline.Count - 1; i++)
            {
                int segX = _skyline[i].X;
                int segEnd = _skyline[i + 1].X;
                if (segEnd <= x) continue;
                if (segX >= x + width) break;
                maxY = Math.Max(maxY, _skyline[i].Y);
            }
            return maxY;
        }

        private void UpdateSkyline(int x, int newY, int width)
        {
            var newSkyline = new List<(int X, int Y)>();
            bool insertedLeft = false, insertedRight = false;

            foreach (var seg in _skyline)
            {
                if (seg.X < x)
                {
                    newSkyline.Add(seg);
                }
                else if (seg.X == x)
                {
                    newSkyline.Add((x, newY));
                    insertedLeft = true;
                }
                else if (seg.X > x && seg.X < x + width)
                {
                    if (!insertedLeft) { newSkyline.Add((x, newY)); insertedLeft = true; }
                }
                else if (seg.X == x + width)
                {
                    if (!insertedLeft) { newSkyline.Add((x, newY)); insertedLeft = true; }
                    newSkyline.Add((x + width, seg.Y));
                    insertedRight = true;
                }
                else
                {
                    if (!insertedLeft) { newSkyline.Add((x, newY)); insertedLeft = true; }
                    if (!insertedRight)
                    {
                        int fallbackY = _skyline.First(s => s.X >= x + width).Y;
                        newSkyline.Add((x + width, fallbackY));
                        insertedRight = true;
                    }
                    newSkyline.Add(seg);
                }
            }

            if (!insertedLeft) newSkyline.Add((x, newY));
            if (!insertedRight) newSkyline.Add((x + width, 0));

            _skyline = newSkyline.OrderBy(s => s.X).Distinct().ToList();

            for (int i = _skyline.Count - 2; i >= 0; i--)
            {
                if (_skyline[i].Y == _skyline[i + 1].Y)
                    _skyline.RemoveAt(i + 1);
            }
        }
    }

    // --- 3. MULTI BIN PACKER ---

    public class MultiBinPacker
    {
        public int BinWidth { get; private set; }
        public int BinHeight { get; private set; }
        public List<Bin> Bins { get; private set; }
        private PackingAlgorithm _algorithm;

        public MultiBinPacker(int binWidth, int binHeight, PackingAlgorithm algorithm = PackingAlgorithm.Skyline)
        {
            BinWidth = binWidth;
            BinHeight = binHeight;
            Bins = new List<Bin>();
            _algorithm = algorithm;
        }




        public void Pack(List<PackableRect> rectanglesToPack)
        {
            var sortedRects = rectanglesToPack
                .OrderByDescending(r => r.Height)
                .ThenByDescending(r => r.Width)
                .ToList();

            foreach (var rect in sortedRects)
            {
                if (rect.Width > BinWidth || rect.Height > BinHeight)
                {
                    AppLogger.Log($"WAARSCHUWING: '{rect.Id}' ({rect.Width}x{rect.Height}) past niet in bin ({BinWidth}x{BinHeight}), overgeslagen.");
                    continue;
                }
                bool isPacked = false;
                foreach (var bin in Bins)
                {
                    if (bin.TryInsert(rect)) { isPacked = true; break; }
                }

                if (!isPacked)
                {
                    var newBin = new Bin(BinWidth, BinHeight, _algorithm);
                    newBin.TryInsert(rect);
                    Bins.Add(newBin);
                }
            }
        }
    }

    // --- 4. SVG PACKER CLASS ---

    public class RectanglePacker
    {
        private double _dx;
        private double _dy;
        private double _canvasWidth;
        private double _canvasHeight;
        private bool _debug;
        private PackingAlgorithm _algorithm;

        public MultiBinPacker LastPacker { get; private set; }

        public RectanglePacker(double dx = 0, double dy = 0,
            double canvasWidth = 297, double canvasHeight = 210,
            bool debug = false,
            PackingAlgorithm algorithm = PackingAlgorithm.Skyline)
        {
            _dx = dx;
            _dy = dy;
            _canvasWidth = canvasWidth;
            _canvasHeight = canvasHeight;
            _debug = debug;
            _algorithm = algorithm;
        }

        public List<XElement> PackRectangles(XElement root)
        {
            var blueRects = root.Descendants()
                .Where(e => e.Name.LocalName == "rect" &&
                            e.Attribute("style")?.Value.Contains("stroke:blue") == true)
                .ToList();

            if (!blueRects.Any())
            {
                AppLogger.Log("WAARSCHUWING: Geen blauwe rechthoeken gevonden.");
                return new List<XElement> { new XElement(root) };
            }

            AppLogger.Log($"{blueRects.Count} blauwe rechthoeken gevonden.");



            var itemsToPack = blueRects.Select(rect =>
            {
                double w = ParseSvgUnit(rect.Attribute("width")?.Value);
                double h = ParseSvgUnit(rect.Attribute("height")?.Value);
                string id = rect.Attribute("id")?.Value ?? Guid.NewGuid().ToString();
                return new PackableRect(id, (int)Math.Ceiling(w), (int)Math.Ceiling(h));
            }).ToList();

            var packer = new MultiBinPacker((int)_canvasWidth, (int)_canvasHeight, _algorithm);
            packer.Pack(itemsToPack);
            LastPacker = packer;

            List<XElement> newRoots = new List<XElement>();

            foreach (var bin in packer.Bins)
            {
                XElement newRoot = CreateCleanRoot(root);
                newRoot.SetAttributeValue("width",   $"{_canvasWidth}mm");
                newRoot.SetAttributeValue("height",  $"{_canvasHeight}mm");
                newRoot.SetAttributeValue("viewBox", $"0 0 {_canvasWidth} {_canvasHeight}");

                foreach (var packedRect in bin.PackedRects)
                {
                    var originalRect = blueRects.FirstOrDefault(
                        r => r.Attribute("id")?.Value == packedRect.Id);

                    if (originalRect?.Parent != null)
                    {
                        XElement copiedGroup = new XElement(originalRect.Parent);

                        foreach (var el in copiedGroup.DescendantsAndSelf())
                        {
                            el.Attributes()
                                .Where(a => a.IsNamespaceDeclaration && a.Value == "")
                                .ToList()
                                .ForEach(a => a.Remove());
                        }

                        double originalX = double.TryParse(
                            originalRect.Attribute("x")?.Value,
                            System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out double ox) ? ox : 0;
                        double originalY = double.TryParse(
                            originalRect.Attribute("y")?.Value,
                            System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out double oy) ? oy : 0;

                        double translateX = packedRect.X - originalX;
                        double translateY = packedRect.Y - originalY;

                        copiedGroup.SetAttributeValue("transform",
                            $"translate({translateX.ToString(System.Globalization.CultureInfo.InvariantCulture)}, " +
                            $"{translateY.ToString(System.Globalization.CultureInfo.InvariantCulture)})");

                        newRoot.Add(copiedGroup);
                    }
                }
                newRoots.Add(newRoot);
            }

            return newRoots;
        }

        public string GenerateIndex()
        {
            if (LastPacker == null)
                return "Geen packing uitgevoerd.";

            var sb = new StringBuilder();
            sb.AppendLine("INHOUDSOPGAVE BINS");
            sb.AppendLine($"Binmaat   : {LastPacker.BinWidth} x {LastPacker.BinHeight} mm");
            sb.AppendLine($"Algoritme : {_algorithm}");
            sb.AppendLine($"Aantal    : {LastPacker.Bins.Count} bin(s)");

            for (int i = 0; i < LastPacker.Bins.Count; i++)
            {
                var bin = LastPacker.Bins[i];
                sb.AppendLine();
                sb.AppendLine($"Bin {i + 1}  —  {bin.PackedRects.Count} onderdelen");

                foreach (var r in bin.PackedRects.OrderBy(r => r.Y).ThenBy(r => r.X))
                    sb.AppendLine($"  {r.Id}");
            }

            return sb.ToString();
        }

        public void SaveSvgFiles(List<XElement> roots, string basePath = "output/")
        {
            if (!Directory.Exists(basePath)) Directory.CreateDirectory(basePath);
            for (int i = 0; i < roots.Count; i++)
            {
                string filePath = Path.Combine(basePath, $"output_bin_{i+1}.svg");
                roots[i].Save(filePath);
                AppLogger.Log($"Opgeslagen: {filePath}");
            }
        }

        private XElement CreateCleanRoot(XElement root)
        {
            XNamespace svgNs = "http://www.w3.org/2000/svg";
            XElement clean = new XElement(svgNs + root.Name.LocalName);
            foreach (var attr in root.Attributes())
            {
                string name = attr.Name.LocalName;
                if (name != "width" && name != "height" && name != "viewBox" && name != "xmlns")
                    clean.Add(attr);
            }
            return clean;
        }

        private double ParseSvgUnit(string val)
        {
            if (string.IsNullOrEmpty(val)) return 0;
            string clean = new string(val.Where(c => char.IsDigit(c) || c == '.' || c == '-').ToArray());
            return double.TryParse(clean, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double result) ? result : 0;
        }
    }
}
