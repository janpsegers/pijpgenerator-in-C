using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace OrganPipeApp
{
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

    // --- 2. PACKING LOGIC ---

    public class Bin
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public List<PackableRect> PackedRects { get; private set; }

        private class Node
        {
            public int X, Y, Width, Height;
            public Node Right;
            public Node Down;
            public bool IsOccupied;
        }

        private Node _rootNode;

        public Bin(int width, int height)
        {
            Width = width;
            Height = height;
            PackedRects = new List<PackableRect>();
            _rootNode = new Node { X = 0, Y = 0, Width = width, Height = height };
        }

        public bool TryInsert(PackableRect rect)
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
    }

    public class MultiBinPacker
    {
        public int BinWidth { get; private set; }
        public int BinHeight { get; private set; }
        public List<Bin> Bins { get; private set; }

        public MultiBinPacker(int binWidth, int binHeight)
        {
            BinWidth = binWidth;
            BinHeight = binHeight;
            Bins = new List<Bin>();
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
                    throw new Exception($"Rechthoek '{rect.Id}' ({rect.Width}x{rect.Height}) is groter dan de bin.");

                bool isPacked = false;
                foreach (var bin in Bins)
                {
                    if (bin.TryInsert(rect)) { isPacked = true; break; }
                }

                if (!isPacked)
                {
                    var newBin = new Bin(BinWidth, BinHeight);
                    newBin.TryInsert(rect);
                    Bins.Add(newBin);
                }
            }
        }
    }

    // --- 3. SVG PACKER CLASS ---

    public class RectanglePacker
    {
        private double _dx;
        private double _dy;
        private double _canvasWidth;
        private double _canvasHeight;
        private bool _debug;

        // Beschikbaar na PackRectangles() voor GenerateIndex()
        private MultiBinPacker _lastPacker;

        public RectanglePacker(double dx = 0, double dy = 0,
            double canvasWidth = 297, double canvasHeight = 210, bool debug = false)
        {
            _dx = dx;
            _dy = dy;
            _canvasWidth = canvasWidth;
            _canvasHeight = canvasHeight;
            _debug = debug;
        }

        public List<XElement> PackRectangles(XElement root)
        {
            var blueRects = root.Descendants()
                .Where(e => e.Name.LocalName == "rect" &&
                            e.Attribute("style")?.Value.Contains("stroke:blue") == true)
                .ToList();

            if (!blueRects.Any())
            {
                if (_debug) Console.WriteLine("Geen blauwe rechthoeken gevonden.");
                return new List<XElement> { new XElement(root) };
            }

            if (_debug) Console.WriteLine($"{blueRects.Count} blauwe rechthoeken gevonden.");

            var itemsToPack = blueRects.Select(rect =>
            {
                double w = ParseSvgUnit(rect.Attribute("width")?.Value) + _dx;
                double h = ParseSvgUnit(rect.Attribute("height")?.Value) + _dy;
                string id = rect.Attribute("id")?.Value ?? Guid.NewGuid().ToString();
                return new PackableRect(id, (int)Math.Ceiling(w), (int)Math.Ceiling(h));
            }).ToList();

            var packer = new MultiBinPacker((int)_canvasWidth, (int)_canvasHeight);
            packer.Pack(itemsToPack);
            _lastPacker = packer;  // bewaar voor GenerateIndex()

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

                        // Verwijder lege xmlns
                        copiedGroup.Attributes()
                            .Where(a => a.IsNamespaceDeclaration && a.Value == "")
                            .ToList()
                            .ForEach(a => a.Remove());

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

        // --- Inhoudsopgave ---

        public string GenerateIndex()
        {
            if (_lastPacker == null)
                return "Geen packing uitgevoerd.";

            var sb = new StringBuilder();
            sb.AppendLine("INHOUDSOPGAVE BINS");
            sb.AppendLine($"Binmaat : {_lastPacker.BinWidth} x {_lastPacker.BinHeight} mm");
            sb.AppendLine($"Aantal  : {_lastPacker.Bins.Count} bin(s)");

            for (int i = 0; i < _lastPacker.Bins.Count; i++)
            {
                var bin = _lastPacker.Bins[i];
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
                string filePath = Path.Combine(basePath, $"output_bin_{i}.svg");
                roots[i].Save(filePath);
                if (_debug) Console.WriteLine($"Opgeslagen: {filePath}");
            }
        }

        private XElement CreateCleanRoot(XElement root)
        {
            XElement clean = new XElement(root.Name);
            foreach (var attr in root.Attributes())
            {
                string name = attr.Name.LocalName;
                if (name != "width" && name != "height" && name != "viewBox")
                    clean.Add(attr);
            }
            return clean;
        }

        private double ParseSvgUnit(string val)
        {
            if (string.IsNullOrEmpty(val)) return 0;
            string clean = new string(val.Where(c => char.IsDigit(c) || c == '.').ToArray());
            return double.TryParse(clean, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double result) ? result : 0;
        }
    }
}
