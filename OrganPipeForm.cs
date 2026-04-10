using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;


public static class AppLogger
{
    public static Action<string> Log { get; set; } = _ => { };
}

namespace OrganPipeApp
{
    public partial class OrganPipeForm : Form
    {
        // --- Invoervelden ---
        private TextBox txtMidiNumbers;
        private NumericUpDown numWidthFraction;
        private NumericUpDown numSemitoneDeviation;
        private NumericUpDown numHalvingSpeed;
        private NumericUpDown numIsingNumber;
        private NumericUpDown numWindPressure;
        private NumericUpDown numFootHeight;
        private NumericUpDown numWallThickness;
        private NumericUpDown numLeatherThickness;
        private NumericUpDown numObjectSpacing;
        private NumericUpDown numDocumentWidth;
        private NumericUpDown numDocumentHeight;
        private NumericUpDown numHandleDia;
        private Label lblHandleDia;
        private TextBox txtDirectoryPath;

        // --- Checkboxes ---
        private CheckBox chkIsOpen;
        private CheckBox chkIsCylindrical;
        private CheckBox chkFillCanvas;
        private CheckBox chkNoEars;

        // --- Onderdelen tabel ---
        private GroupBox grpParts;
        private Dictionary<string, CheckBox> partCheckboxes = new Dictionary<string, CheckBox>();

        private static readonly string[] AvailableParts = {
            "fb0", "fb1", "fb2", "fb c 0", "fb c 1", "fb c 2",
            "fbb", "lab", "frt", "stp0", "stp1", "stp2", "stp3", "stp4",
            "TH 0", "TH 1", "S1", "S2", "Bck", "ft_f", "ft_fs",
            "rig0", "rig1", "rig2", "rig3", "rig4", "rig5", "rc0", "rc1"
        };

        // GLOBAAL BESCHIKBAAR: Geeft een lijst van de namen van alle aangevinkte onderdelen
        public List<string> SelectedParts
        {
            get
            {
                return partCheckboxes
                    .Where(kvp => kvp.Value.Checked)
                    .Select(kvp => kvp.Key)
                    .ToList();
            }
        }

        public OrganPipeForm()
        {
            InitializeComponent();
            SetupDynamicInputFields();
            
            AppLogger.Log = msg => {
                if (txtLog.InvokeRequired)
                    txtLog.Invoke(new Action(() => Log(msg)));
                else
                    Log(msg);
            };
        }

        private void SetupDynamicInputFields()
        {
            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10)
            };

            var mainLayout = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false,
                Padding = new Padding(10)
            };

            // --- 1. MIDI nummers ---
            mainLayout.Controls.Add(MakeLabel("MIDI nummers (komma-gescheiden):"));
            txtMidiNumbers = new TextBox { Width = 700, Text = "53,58,60,62,63,64,65,67,69,70,72,74,75,76,77,79,81,82,84,86" };
            mainLayout.Controls.Add(txtMidiNumbers);

            // --- 2. Numerieke velden in Twee Kolommen ---
            var grid = new TableLayoutPanel
            {
                ColumnCount = 4,
                AutoSize = true,
                Margin = new Padding(0, 15, 0, 15)
            };

            // Kolombreedtes instellen
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); // Label 1
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220)); // Input 1
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); // Label 2
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220)); // Input 2

            // Initialiseer controls
            numWidthFraction = MakeNumeric(0.01m, 0.99m, 0.25m, 2);
            numWallThickness = MakeNumeric(0.1m, 20, 2.75m, 2);
            numSemitoneDeviation = MakeNumeric(-24, 24, 10, 0);
            numLeatherThickness = MakeNumeric(0.1m, 5, 0.5m, 1);
            numHalvingSpeed = MakeNumeric(1, 30, 17, 0);
            numWindPressure = MakeNumeric(10, 500, 110, 0);
            numIsingNumber = MakeNumeric(0.1m, 10, 2.5m, 1);
            numFootHeight = MakeNumeric(1, 200, 30, 0);
            numDocumentWidth = MakeNumeric(50, 2000, 210, 0);
            numDocumentHeight = MakeNumeric(50, 2000, 297, 0);
            numObjectSpacing = MakeNumeric(0, 50, 5, 0);

            lblHandleDia = MakeLabel("Greep diameter (mm):");
            numHandleDia = MakeNumeric(1, 30, 6, 0);
            lblHandleDia.Visible = false;
            numHandleDia.Visible = false;

            // Voeg rijen toe aan het grid
            AddGridRow(grid, "Breedte fractie (0-1):", numWidthFraction, "Wanddikte (mm):", numWallThickness);
            AddGridRow(grid, "Halftoon afwijking:", numSemitoneDeviation, "Leerdikte (mm):", numLeatherThickness);
            AddGridRow(grid, "Halveringssnelheid:", numHalvingSpeed, "Winddruk (mm H2O):", numWindPressure);
            AddGridRow(grid, "Ising getal:", numIsingNumber, "Voethoogte (mm):", numFootHeight);
            AddGridRow(grid, "Doc. breedte (mm):", numDocumentWidth, "Doc. hoogte (mm):", numDocumentHeight);
            AddGridRow(grid, "Objectafstand (mm):", numObjectSpacing, lblHandleDia, numHandleDia);

            mainLayout.Controls.Add(grid);

            // --- 3. Output map kiezen ---
            mainLayout.Controls.Add(MakeLabel("Output map:"));
            var dirPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            txtDirectoryPath = new TextBox { Width = 550, Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
            dirPanel.Controls.Add(txtDirectoryPath);
            dirPanel.Controls.Add(btnChooseDir);
            mainLayout.Controls.Add(dirPanel);

            // --- 4. Checkboxes netjes gegroepeerd ---
            var cbPanel = new TableLayoutPanel
            {
                ColumnCount = 3,
                AutoSize = true,
                Width = 700,
                Margin = new Padding(0, 15, 0, 15)
            };

            chkIsOpen = new CheckBox { Text = "Open pijp", AutoSize = true };
            chkIsCylindrical = new CheckBox { Text = "Cilindrisch", AutoSize = true };
            chkNoEars = new CheckBox { Text = "Geen oren", AutoSize = true };
            chkFillCanvas = new CheckBox { Text = "Canvas vullen", AutoSize = true };

            cbPanel.Controls.Add(chkIsOpen, 0, 0);
            cbPanel.Controls.Add(chkIsCylindrical, 0, 1);
            cbPanel.Controls.Add(chkNoEars, 1, 0);
            cbPanel.Controls.Add(chkRoundHandle, 1, 1);
            cbPanel.Controls.Add(chkFillCanvas, 2, 0);
            cbPanel.Controls.Add(chkMakePartsOnly, 2, 1); // "Alle onderdelen" checkbox

            mainLayout.Controls.Add(cbPanel);

            // --- 5. Onderdelen Groep (Verborgen als "Alle" aan staat) ---
            grpParts = new GroupBox
            {
                Text = "Specifieke onderdelen uitschakelen",
                AutoSize = true,
                Visible = false,
                Width = 700
            };

            var partsFlow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            foreach (var part in AvailableParts)
            {
                var cb = new CheckBox { Text = part, Checked = true, Width = 90 };
                partCheckboxes[part] = cb;
                partsFlow.Controls.Add(cb);
            }
            grpParts.Controls.Add(partsFlow);
            mainLayout.Controls.Add(grpParts);

            scroll.Controls.Add(mainLayout);
            this.Controls.Add(scroll);
        }

        // Helper methode om het grid netjes te vullen
        private void AddGridRow(TableLayoutPanel table, string label1, Control control1, string label2, Control control2)
        {
            table.Controls.Add(MakeLabel(label1));
            table.Controls.Add(control1);
            table.Controls.Add(MakeLabel(label2));
            table.Controls.Add(control2);
        }

        private void AddGridRow(TableLayoutPanel table, string label1, Control control1, Label label2, Control control2)
        {
            table.Controls.Add(MakeLabel(label1));
            table.Controls.Add(control1);
            table.Controls.Add(label2);
            table.Controls.Add(control2);
        }

        private void ChkRoundHandle_CheckedChanged(object sender, EventArgs e)
        {
            lblHandleDia.Visible = chkRoundHandle.Checked;
            numHandleDia.Visible = chkRoundHandle.Checked;
        }

        private void ChkMakePartsOnly_CheckedChanged(object sender, EventArgs e)
        {
            // Omdat de knop nu "Alle onderdelen meenemen" is, 
            // tonen we het selectieveld als hij NIET is aangevinkt.
            grpParts.Visible = !chkMakePartsOnly.Checked;
        }

        private void BtnChooseDir_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Kies output map";
                dlg.SelectedPath = txtDirectoryPath.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtDirectoryPath.Text = dlg.SelectedPath;
                }
            }
        }

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            Log("Start generatie...");
            try
            {
                ExecuteGeneration();
                Log("Gereed!");
            }
            catch (Exception ex)
            {
                Log("FOUT: " + ex.Message);
            }
        }

        private void ExecuteGeneration()
        {
            string dir = txtDirectoryPath.Text;
            if (!Directory.Exists(dir))
            {
                throw new Exception("Output map bestaat niet.");
            }

            var midiNumbers = txtMidiNumbers.Text
                .Split(',')
                .Select(s => int.Parse(s.Trim()))
                .ToList();

            double docWidth = (double)numDocumentWidth.Value;
            double docHeight = (double)numDocumentHeight.Value;
            double spacing = (double)numObjectSpacing.Value;
            bool fillCanvas = chkFillCanvas.Checked;

            // Lijst voor Excel export
            var pipesForExport = new List<(int PipeIndex, int Midi, OrganPipe Pipe)>();

            // Gedeelde generator over alle pijpen als fillCanvas actief is
            OrganPipeGenerator sharedGenerator = null;

            // Haal de lijst op met onderdelen die we echt willen genereren
            List<string> activePartsList = chkMakePartsOnly.Checked
                ? AvailableParts.ToList() // Alles
                : this.SelectedParts;     // Alleen de vinkjes

            for (int i = 0; i < midiNumbers.Count; i++)
            {
                int midi = midiNumbers[i];

                var pipe = new OrganPipe(
                    midiNumber: midi,
                    widthFraction: (double)numWidthFraction.Value,
                    semitoneDeviation: (double)numSemitoneDeviation.Value,
                    halvingSpeed: (double)numHalvingSpeed.Value,
                    isOpen: chkIsOpen.Checked,
                    isingNumber: (double)numIsingNumber.Value,
                    windPressure: (double)numWindPressure.Value,
                    isCylindrical: chkIsCylindrical.Checked
                );

                pipe.CalculateDimensions();
                pipesForExport.Add((i + 1, midi, pipe));

                string noteLabel = MidiToLabel(midi);
                Log($"Pijp {i + 1} | MIDI {midi} ({noteLabel}) | {pipe.Frequency:F1} Hz | L={pipe.PipeLength:F1}mm | W={pipe.WidthRectangular:F1}mm | D={pipe.DepthRectangular:F1}mm");

                // We laten hier de IF-makePartsOnly weg, we genereren nu de SVG en tabel altijd 
                // op basis van de vinkjes, maar de logica van het canvas blijft hetzelfde.

                if (fillCanvas)
                {
                    // Alle pijpen in één gedeeld SVG-document
                    if (sharedGenerator == null)
                    {
                        sharedGenerator = CreateGenerator(pipe, noteLabel, i + 1, spacing, docWidth, docHeight, fillCanvas: true);

                        // HIER KUN JE DE LIJST MEEGEVEN AAN JE GENERATOR (indien de class dat ondersteunt)
                        // sharedGenerator.FilterParts(activePartsList);

                        sharedGenerator.generate_svg(docWidth, docHeight, "mm", dir, i + 1);
                    }
                    else
                    {
                        // Hergebruik het gedeelde document
                        var gen = CreateGenerator(pipe, noteLabel, i + 1, spacing, docWidth, docHeight, fillCanvas: true);
                        gen.document = sharedGenerator.document;
                        gen.x_offset = sharedGenerator.x_offset;
                        gen.y_offset = sharedGenerator.y_offset;
                        gen.max_x_offset = sharedGenerator.max_x_offset;
                        gen.canvas_length = sharedGenerator.canvas_length;

                        // gen.FilterParts(activePartsList);

                        gen.generate_svg(docWidth, docHeight, "mm", dir, i + 1);

                        // Terug schrijven zodat volgende pijp de juiste offsets heeft
                        sharedGenerator.document = gen.document;
                        sharedGenerator.x_offset = gen.x_offset;
                        sharedGenerator.y_offset = gen.y_offset;
                        sharedGenerator.max_x_offset = gen.max_x_offset;
                    }
                    Log($"  → Pijp {i + 1} toegevoegd aan gedeeld canvas");
                }
                else
                {
                    // Elke pijp krijgt een eigen SVG-bestand
                    var gen = CreateGenerator(pipe, noteLabel, i + 1, spacing, docWidth, docHeight, fillCanvas: false);

                    // gen.FilterParts(activePartsList);

                    gen.generate_svg(docWidth, docHeight, "mm", dir, i + 1);
                    Log($"  → SVG opgeslagen: organ_pipes_{noteLabel.Replace(" ", "_").ToLower()}.svg");
                }
            }

            // Excel export van alle pijpdimensies
            PipeDimensionsExporter.Export(
                pipesForExport,
                footHeight: (double)numFootHeight.Value,
                wallThickness: (double)numWallThickness.Value,
                leatherThickness: (double)numLeatherThickness.Value,
                isOpen: chkIsOpen.Checked,
                outputDir: dir
            );
            Log($"Excel opgeslagen: pijp_dimensies.xlsx ({pipesForExport.Count} pijpen)");

            // Sla het gedeelde canvas op aan het einde
            if (fillCanvas && sharedGenerator?.document != null)
            {
                string sharedPath = Path.Combine(dir, "organ_pipes_all.svg");
                sharedGenerator.document.Save(sharedPath);
                Log($"Gedeeld canvas opgeslagen: organ_pipes_all.svg");

                // Pas rectangle packing toe als gewenst
                var root = sharedGenerator.document.Root;
                var packer = new RectanglePacker(
                   canvasWidth: docWidth, canvasHeight: docHeight,
                   algorithm:PackingAlgorithm.Skyline
               );

                var packed = packer.PackRectangles(root);
                packer.SaveSvgFiles(packed, dir);
                Log($"Rectangle packing toegepast: {packed.Count} bin(s) aangemaakt.");

                // Inhoudsopgave per bin
                // Vervang de bin_index.txt code door:
                BinIndexExporter.Export(
                   packer.LastPacker,
                   pipesForExport.Select(p => (p.PipeIndex, p.Midi, MidiToLabel(p.Midi))).ToList(),
                   dir);
                Log("Bin index opgeslagen: bin_index.xlsx");
            }
        }

        // --- Helpermethoden ---

        private OrganPipeGenerator CreateGenerator(OrganPipe pipe, string label, int pipeNumber,
                                                    double spacing, double docWidth, double docHeight,
                                                    bool fillCanvas)
        {
            return new OrganPipeGenerator(
                width: pipe.WidthRectangular,
                length: pipe.PipeLength,
                foot_height: (double)numFootHeight.Value,
                wall_thickness: (double)numWallThickness.Value,
                leather_thickness: (double)numLeatherThickness.Value,
                depth: pipe.DepthRectangular,
                mouth_height: pipe.MouthHeight,
                object_spacing: spacing,
                label: label,
                frequency: pipe.Frequency,
                document_unit: "mm",
                document_width: docWidth,
                document_height: docHeight,
                fill_canvas: fillCanvas,
                no_ears: chkNoEars.Checked,
                round_handle: chkRoundHandle.Checked,
                handle_dia: (double)numHandleDia.Value,
                pipe_number: pipeNumber
            );
        }

        private static string MidiToLabel(int midi)
        {
            string[] noteNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            int octave = (midi / 12) - 1;
            string note = noteNames[midi % 12];
            return $"{note}{octave}";
        }

        private void Log(string message)
        {
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            txtLog.ScrollToCaret();
        }

        private Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 2)
            };
        }

        private NumericUpDown MakeNumeric(decimal min, decimal max, decimal value, int decimals)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = value,
                DecimalPlaces = decimals,
                Width = 200
            };
        }
    }
}