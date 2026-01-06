using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace UwvMapApp
{
    public class MainForm : Form
    {
        private MapControl mapControl;

        private ComboBox uwvFileComboBox;
        private ComboBox recordTypeComboBox;
        private ComboBox professionComboBox;

        private TextBox originPostcodeTextBox;
        private NumericUpDown distanceNumericUpDown;

        private Label statusLabel;

        private PostcodeIndex postcodeIndex;
        private List<UwvRecord> uwvRecords = new List<UwvRecord>();

        private string dataFolderPath;

        public MainForm()
        {
            Text = "UWV Vacancy Map";
            Width = 1200;
            Height = 800;

            dataFolderPath = Path.Combine(AppContext.BaseDirectory, "Data");

            BuildUi();
            WireEvents();

            Shown += (s, e) => LoadEverything();
        }

        private void BuildUi()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            Panel topPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            layout.Controls.Add(topPanel, 0, 0);

            FlowLayoutPanel inputs = new FlowLayoutPanel();
            inputs.Dock = DockStyle.Fill;
            inputs.FlowDirection = FlowDirection.LeftToRight;
            inputs.WrapContents = true;
            inputs.AutoScroll = true;
            topPanel.Controls.Add(inputs);

            uwvFileComboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };

            recordTypeComboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
            recordTypeComboBox.Items.AddRange(new object[] { "Vacature", "Wensberoep", "Ervaringsberoep" });
            recordTypeComboBox.SelectedIndex = 0;

            professionComboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };

            originPostcodeTextBox = new TextBox { Width = 160, PlaceholderText = "Postcode (4 digits)" };
            distanceNumericUpDown = new NumericUpDown { Width = 120, Minimum = 0, Maximum = 500, Value = 25 };

            statusLabel = new Label
            {
                AutoSize = false,
                Width = 1100,
                Height = 40,
                Text = "Put files in the Data folder: postcodetabel.xlsx + uwv csv/zip",
                Padding = new Padding(0, 8, 0, 0)
            };

            inputs.Controls.Add(CreateBlock("UWV file", uwvFileComboBox));
            inputs.Controls.Add(CreateBlock("Record type", recordTypeComboBox));
            inputs.Controls.Add(CreateBlock("Profession", professionComboBox));
            inputs.Controls.Add(CreateBlock("Origin postcode", originPostcodeTextBox));
            inputs.Controls.Add(CreateBlock("Distance (km)", distanceNumericUpDown));
            inputs.Controls.Add(statusLabel);

            mapControl = new MapControl { Dock = DockStyle.Fill };
            layout.Controls.Add(mapControl, 0, 1);
        }

        private Control CreateBlock(string labelText, Control control)
        {
            Panel panel = new Panel();
            panel.Width = control.Width + 10;
            panel.Height = 58;

            Label label = new Label { Text = labelText, AutoSize = true, Left = 0, Top = 0 };

            control.Left = 0;
            control.Top = 22;

            panel.Controls.Add(label);
            panel.Controls.Add(control);
            return panel;
        }

        private void WireEvents()
        {
            uwvFileComboBox.SelectedIndexChanged += (s, e) =>
            {
                LoadSelectedUwvFile();
                RefreshMap();
            };

            recordTypeComboBox.SelectedIndexChanged += (s, e) => RefreshMap();
            professionComboBox.SelectedIndexChanged += (s, e) => RefreshMap();
            originPostcodeTextBox.TextChanged += (s, e) => RefreshMap();
            distanceNumericUpDown.ValueChanged += (s, e) => RefreshMap();
        }

        private void LoadEverything()
        {
            if (!Directory.Exists(dataFolderPath))
            {
                statusLabel.Text = $"Data folder not found: {dataFolderPath}";
                return;
            }

            // 1) Load postcode table
            string postcodePath = Path.Combine(dataFolderPath, "postcodetabel.xlsx");
            if (!File.Exists(postcodePath))
            {
                statusLabel.Text = "Missing file: Data/postcodetabel.xlsx";
                return;
            }

            try
            {
                statusLabel.Text = "Loading postcode table...";
                postcodeIndex = DataLoaders.LoadPostcodeTableFromXlsx(postcodePath);

                mapControl.BackgroundPoints = postcodeIndex.BackgroundPoints;
                mapControl.Invalidate();

                statusLabel.Text = $"Postcodes loaded: {postcodeIndex.PostcodeLocation.Count:N0}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Postcode error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                statusLabel.Text = "Error loading postcode table.";
                return;
            }

            // 2) Find UWV files
            List<string> uwvFiles = new List<string>();
            uwvFiles.AddRange(Directory.GetFiles(dataFolderPath, "*.csv"));
            uwvFiles.AddRange(Directory.GetFiles(dataFolderPath, "*.zip"));

            if (uwvFiles.Count == 0)
            {
                statusLabel.Text += " | No UWV file found (.csv or .zip).";
                return;
            }

            uwvFileComboBox.Items.Clear();
            foreach (string f in uwvFiles.Select(Path.GetFileName))
                uwvFileComboBox.Items.Add(f);

            uwvFileComboBox.SelectedIndex = 0;
        }

        private void LoadSelectedUwvFile()
        {
            if (uwvFileComboBox.SelectedItem == null) return;

            string fileName = uwvFileComboBox.SelectedItem.ToString() ?? "";
            string fullPath = Path.Combine(dataFolderPath, fileName);

            if (!File.Exists(fullPath))
            {
                statusLabel.Text = $"UWV file not found: {fileName}";
                return;
            }

            try
            {
                statusLabel.Text = $"Loading UWV file: {fileName} ...";
                uwvRecords = DataLoaders.LoadUwvFromCsvOrZip(fullPath);

                // Build profession list
                HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < uwvRecords.Count; i++)
                {
                    string p = uwvRecords[i].ProfessionName;
                    if (!string.IsNullOrWhiteSpace(p)) set.Add(p.Trim());
                }

                List<string> list = set.ToList();
                list.Sort(StringComparer.OrdinalIgnoreCase);

                professionComboBox.Items.Clear();
                foreach (string p in list) professionComboBox.Items.Add(p);

                if (professionComboBox.Items.Count > 0)
                    professionComboBox.SelectedIndex = 0;

                statusLabel.Text = $"UWV rows: {uwvRecords.Count:N0} | Professions: {list.Count:N0}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "UWV error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                statusLabel.Text = "Error loading UWV file.";
            }
        }

        private void RefreshMap()
        {
            if (postcodeIndex == null || uwvRecords.Count == 0 || professionComboBox.SelectedItem == null)
            {
                mapControl.OverlayPoints = new List<OverlayPoint>();
                mapControl.HasOrigin = false;
                mapControl.Invalidate();
                return;
            }

            string profession = professionComboBox.SelectedItem.ToString() ?? "";
            string recordType = recordTypeComboBox.SelectedItem?.ToString() ?? "Vacature";
            double maxDistanceKm = (double)distanceNumericUpDown.Value;

            bool useDistanceFilter = TryGetOrigin(out GeoPoint origin) && maxDistanceKm > 0;

            // Group by rounded coordinates (simple and fast)
            Dictionary<string, OverlayPoint> overlay = new Dictionary<string, OverlayPoint>();

            for (int i = 0; i < uwvRecords.Count; i++)
            {
                UwvRecord r = uwvRecords[i];

                if (!r.ProfessionName.Equals(profession, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!r.RecordType.Contains(recordType, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!DataLoaders.TryResolveLocation(r, postcodeIndex, out GeoPoint loc))
                    continue;

                if (useDistanceFilter)
                {
                    double dist = Geo.DistanceKm(origin, loc);
                    if (dist > maxDistanceKm) continue;
                }

                string key = loc.Latitude.ToString("F5") + "," + loc.Longitude.ToString("F5");

                if (!overlay.TryGetValue(key, out OverlayPoint p))
                {
                    p = new OverlayPoint(loc, 0);
                    overlay[key] = p;
                }

                p.Count += r.Count;
            }

            mapControl.OverlayPoints = overlay.Values.ToList();
            mapControl.Invalidate();

            statusLabel.Text = $"Points: {mapControl.OverlayPoints.Count:N0}";
        }

        private bool TryGetOrigin(out GeoPoint originLocation)
        {
            originLocation = new GeoPoint(0, 0);
            mapControl.HasOrigin = false;

            string text = (originPostcodeTextBox.Text ?? "").Trim();
            if (text.Length == 0) return false;

            // Must be exactly 4 digits
            if (text.Length != 4 || !text.All(char.IsDigit))
                return false;

            if (!postcodeIndex.PostcodeLocation.TryGetValue(text, out originLocation))
                return false;

            mapControl.HasOrigin = true;
            mapControl.Origin = originLocation;
            return true;
        }
    }
}
