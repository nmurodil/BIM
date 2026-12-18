using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ArchHelper.Commands
{
    /// <summary>Devor teshigi (eshik/deraza): poldan pastki va yuqori chegarasi, m.</summary>
    public class WallOpeningRect
    {
        public double Width { get; set; }

        public double Bottom { get; set; }

        public double Top { get; set; }
    }

    /// <summary>Bitta xona satri.</summary>
    public class FinishRow
    {
        /// <summary>Xona elementining id raqami.</summary>
        public long RoomIdValue { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        public string CeilingFinish { get; set; } = string.Empty;

        public string WallFinish { get; set; } = string.Empty;

        public string FloorFinish { get; set; } = string.Empty;

        /// <summary>Devorning yuqori zonasi pardoz sastavi (zona bo'lsa).</summary>
        public string WallUpperFinish { get; set; } = string.Empty;

        /// <summary>Devorning pastki zonasi balandligi, m.</summary>
        public double ZoneHeight { get; set; }

        /// <summary>Devorning pastki zonasi maydoni, m².</summary>
        public double WallLowerArea { get; set; }

        /// <summary>Devorning yuqori zonasi maydoni, m².</summary>
        public double WallUpperArea { get; set; }

        /// <summary>Shift maydoni, m².</summary>
        public double CeilingArea { get; set; }

        /// <summary>Devor maydoni, m².</summary>
        public double WallArea { get; set; }

        /// <summary>Devor perimetri, m.</summary>
        public double WallPerimeter { get; set; }

        /// <summary>Xona devorlaridagi teshiklar chegaralari.</summary>
        public List<WallOpeningRect> WallOpenings { get; set; } = new List<WallOpeningRect>();

        /// <summary>Pol maydoni, m²: xona yuzasi + eshik osti yuzasi.</summary>
        public double FloorArea { get; set; }

        /// <summary>Eshik osti (ostona) maydoni, m². Pol maydoniga qo'shilgan.</summary>
        public double ThresholdArea { get; set; }

        /// <summary>Xona balandligi, m.</summary>
        public double Height { get; set; }

        /// <summary>Plintus uzunligi, m: perimetr minus eshik kengliklari.</summary>
        public double PlintusLength { get; set; }

        /// <summary>Otkos uzunligi, m: har teshik uchun 2 x balandlik + kenglik.</summary>
        public double OtkosLength { get; set; }
        /// <summary>Xonadagi eshik markalari (modelda qo'yilgan "Марка").</summary>
        public string DoorMarks { get; set; } = string.Empty;

        /// <summary>Xonadagi deraza markalari.</summary>
        public string WindowMarks { get; set; } = string.Empty;
    }

    /// <summary>Bir pardoz turi bo'yicha maydon.</summary>
    public class FinishSummaryRow
    {
        public string Finish { get; set; } = string.Empty;

        public string Surface { get; set; } = string.Empty;

        public int Rooms { get; set; }

        public double Area { get; set; }
    }

    /// <summary>
    /// Ichki pardozlash jadvali oynasi: xonalar jadvali, xulosa va CSV saqlash.
    /// Pardoz kodlari katakda qo'lda tahrirlanadi.
    /// </summary>
    public class FinishScheduleForm : Form
    {
        private const string EmptyFinish = "—";

        private readonly List<FinishRow> _rows;
        private readonly List<FinishSummaryRow> _summary;

        private readonly DataGridView _grid = new DataGridView();
        private readonly DataGridView _summaryGrid = new DataGridView();
        private readonly Label _summaryLabel = new Label();
        private readonly TextBox _ceilingBox = new TextBox();
        private readonly TextBox _wallBox = new TextBox();
        private readonly TextBox _floorBox = new TextBox();

        public FinishScheduleForm(List<FinishRow> rows)
        {
            _rows = rows;
            _summary = BuildSummary(rows);

            Text = "BIM - Ichki pardozlash jadvali";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1080, 700);
            MinimumSize = new Size(900, 600);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            BuildUi();
            FillGrids();

            Shown += (sender, args) =>
            {
                _grid.ClearSelection();
                _grid.CurrentCell = null;
                _summaryGrid.ClearSelection();
                _summaryGrid.CurrentCell = null;
            };
        }

        /// <summary>Foydalanuvchi "Jadvalni yaratish" tugmasini bosgan bo'lsa true.</summary>
        public bool CreateSchedule { get; private set; }

        // ---------------------------------------------------------------- ko'rinish

        private void BuildUi()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.White,
            };

            Label title = new Label
            {
                Text = "Ichki pardozlash jadvali",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 10),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = _rows.Count + " ta xona. Pardoz kodini katakda o'zgartirish mumkin.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(107, 119, 133),
                AutoSize = true,
                Location = new Point(18, 36),
                BackColor = Color.Transparent,
            };

            Panel rule = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(221, 227, 233),
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(rule);

            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;

            AddColumn(_grid, "Number", "№ пом.", 70, true, 60);
            AddColumn(_grid, "Name", "Наименование", 220, true, 150);
            AddColumn(_grid, "Level", "Этаж", 100, true, 80);
            AddColumn(_grid, "Ceiling", "Потолок", 120, false, 90);
            AddColumn(_grid, "CeilingArea", "S потолка, м²", 100, true, 80);
            AddColumn(_grid, "Wall", "Стены", 120, false, 90);
            AddColumn(_grid, "WallArea", "S стен, м²", 100, true, 80);
            AddColumn(_grid, "Floor", "Пол", 120, false, 90);
            AddColumn(_grid, "FloorArea", "S пола, м²", 100, true, 80);
            AddColumn(_grid, "Plintus", "Плинтус, м", 90, true, 70);
            AddColumn(_grid, "Otkos", "Откос, м", 90, true, 70);
            AddColumn(_grid, "Height", "H, м", 70, true, 60);

            _summaryGrid.Dock = DockStyle.Fill;
            _summaryGrid.AllowUserToAddRows = false;
            _summaryGrid.AllowUserToDeleteRows = false;
            _summaryGrid.ReadOnly = true;
            _summaryGrid.RowHeadersVisible = false;
            _summaryGrid.BackgroundColor = Color.White;
            _summaryGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _summaryGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            AddColumn(_summaryGrid, "Finish", "Отделка", 260, true, 160);
            AddColumn(_summaryGrid, "Surface", "Элемент", 160, true, 120);
            AddColumn(_summaryGrid, "Rooms", "Помещений", 120, true, 90);
            AddColumn(_summaryGrid, "Area", "Площадь, м²", 160, true, 120);

            // Raqamlar o'ng chetda turadi, o'qish oson bo'lsin.
            foreach (string name in new[] { "CeilingArea", "WallArea", "FloorArea", "Plintus", "Otkos", "Height", "Rooms", "Area" })
            {
                AlignRight(_grid, name);
                AlignRight(_summaryGrid, name);
            }

            _summaryLabel.Dock = DockStyle.Bottom;
            _summaryLabel.Height = 34;
            _summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
            _summaryLabel.Padding = new Padding(8, 0, 0, 0);
            _summaryLabel.ForeColor = Color.DimGray;

            Panel summaryHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            summaryHost.Controls.Add(_summaryGrid);
            summaryHost.Controls.Add(_summaryLabel);

            TabPage roomsPage = new TabPage("Xonalar") { BackColor = Color.White, Padding = new Padding(6) };
            roomsPage.Controls.Add(_grid);

            TabPage summaryPage = new TabPage("Xulosa") { BackColor = Color.White, Padding = new Padding(6) };
            summaryPage.Controls.Add(summaryHost);

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(roomsPage);
            tabs.TabPages.Add(summaryPage);

            Controls.Add(tabs);
            Controls.Add(BuildBottom());
            Controls.Add(header);
        }

        private static void AlignRight(DataGridView grid, string name)
        {
            if (grid.Columns[name] is not DataGridViewColumn column)
            {
                return;
            }

            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            column.DefaultCellStyle.Padding = new Padding(0, 0, 6, 0);
        }

        private static void AddColumn(DataGridView grid, string name, string header, int width, bool readOnly, int minimum)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = minimum,
                ReadOnly = readOnly,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            });
        }

        private Control BuildBottom()
        {
            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 92,
                BackColor = Color.FromArgb(245, 245, 245),
            };

            Label caption = new Label
            {
                Text = "Barcha xonalar uchun:",
                AutoSize = true,
                Location = new Point(12, 14),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            Label ceilingLabel = new Label { Text = "Потолок", AutoSize = true, Location = new Point(180, 14) };
            _ceilingBox.Location = new Point(240, 11);
            _ceilingBox.Width = 130;

            Label wallLabel = new Label { Text = "Стены", AutoSize = true, Location = new Point(384, 14) };
            _wallBox.Location = new Point(434, 11);
            _wallBox.Width = 130;

            Label floorLabel = new Label { Text = "Пол", AutoSize = true, Location = new Point(578, 14) };
            _floorBox.Location = new Point(612, 11);
            _floorBox.Width = 130;

            Button apply = new Button
            {
                Text = "Hammasiga qo'llash",
                Left = 758,
                Top = 9,
                Width = 150,
                Height = 28,
            };
            apply.Click += (sender, args) => ApplyToAll();

            Button export = new Button
            {
                Text = "CSV ga saqlash",
                Left = 12,
                Top = 50,
                Width = 140,
                Height = 30,
            };
            export.Click += (sender, args) => ExportCsv();

            Button create = new Button
            {
                Text = "Jadvalni yaratish",
                Left = 160,
                Top = 50,
                Width = 140,
                Height = 30,
                BackColor = Color.FromArgb(46, 111, 183),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
            };
            create.FlatAppearance.BorderSize = 0;
            create.Click += (sender, args) =>
            {
                CollectFromGrid();
                CreateSchedule = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            Button close = new Button
            {
                Text = "Bekor qilish",
                Top = 50,
                Width = 110,
                Height = 30,
            };
            close.Click += (sender, args) => Close();

            AcceptButton = create;
            CancelButton = close;

            bottom.Controls.Add(caption);
            bottom.Controls.Add(ceilingLabel);
            bottom.Controls.Add(_ceilingBox);
            bottom.Controls.Add(wallLabel);
            bottom.Controls.Add(_wallBox);
            bottom.Controls.Add(floorLabel);
            bottom.Controls.Add(_floorBox);
            bottom.Controls.Add(apply);
            bottom.Controls.Add(export);
            bottom.Controls.Add(create);
            bottom.Controls.Add(close);

            // Oyna o'lchami o'zgarganda tugmalar o'ng chetda qoladi.
            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(280, bottom.Width - close.Width - 14);
                create.Left = Math.Max(160, close.Left - create.Width - 8);
                apply.Left = Math.Max(600, bottom.Width - apply.Width - 14);
            };

            return bottom;
        }

        // ------------------------------------------------------------------ jadval

        private void FillGrids()
        {
            _grid.Rows.Clear();

            foreach (FinishRow row in _rows)
            {
                int index = _grid.Rows.Add(
                    row.Number,
                    row.Name,
                    row.Level,
                    row.CeilingFinish,
                    Number(row.CeilingArea),
                    row.WallFinish,
                    Number(row.WallArea),
                    row.FloorFinish,
                    Number(row.FloorArea),
                    Number(row.PlintusLength),
                    Number(row.OtkosLength),
                    row.Height.ToString("0.00", CultureInfo.CurrentCulture));

                _grid.Rows[index].Tag = row;
            }

            _grid.ClearSelection();
            _grid.CurrentCell = null;
            FillSummary();
        }

        private void FillSummary()
        {
            _summary.Clear();
            _summary.AddRange(BuildSummary(_rows));

            _summaryGrid.Rows.Clear();
            foreach (FinishSummaryRow row in _summary)
            {
                _summaryGrid.Rows.Add(row.Finish, row.Surface, row.Rooms, Number(row.Area));
            }

            _summaryGrid.ClearSelection();
            _summaryGrid.CurrentCell = null;

            double floor = _rows.Sum(row => row.FloorArea);
            double wall = _rows.Sum(row => row.WallArea);
            double ceiling = _rows.Sum(row => row.CeilingArea);

            _summaryLabel.Text = "Pol: " + Number(floor) + " м²   ·   Devor: " + Number(wall) +
                                 " м²   ·   Shift: " + Number(ceiling) + " м²";
        }

        private void CollectFromGrid()
        {
            // Tahrir tugagan bo'lsin: hozir yozilgan qiymat o'qilsin.
            _grid.EndEdit();

            foreach (DataGridViewRow gridRow in _grid.Rows)
            {
                if (gridRow.Tag is not FinishRow row)
                {
                    continue;
                }

                row.CeilingFinish = CellText(gridRow.Cells["Ceiling"].Value);
                row.WallFinish = CellText(gridRow.Cells["Wall"].Value);
                row.FloorFinish = CellText(gridRow.Cells["Floor"].Value);
            }
        }

        private void ApplyToAll()
        {
            CollectFromGrid();

            string ceiling = _ceilingBox.Text.Trim();
            string wall = _wallBox.Text.Trim();
            string floor = _floorBox.Text.Trim();

            foreach (FinishRow row in _rows)
            {
                if (ceiling.Length > 0) row.CeilingFinish = ceiling;
                if (wall.Length > 0) row.WallFinish = wall;
                if (floor.Length > 0) row.FloorFinish = floor;
            }

            FillGrids();
        }

        // ------------------------------------------------------------------ eksport

        private void ExportCsv()
        {
            CollectFromGrid();

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV fayl (*.csv)|*.csv",
                FileName = "ichki_pardozlash.csv",
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            // Excel uchun jadval: xonalar qatorlarda, har bir pardoz sastavi alohida ustunda,
            // oxirida "Jami" qatori.
            List<FinishMatrixColumn> columns = FinishMatrix.Columns(_rows);
            StringBuilder text = new StringBuilder();

            text.AppendLine("Ichki pardozlash ishlari");

            // 1-satr: yuza turi (Shift, Devor, Pol) va Plintus/Otkos guruh sarlavhasi.
            text.Append(JoinCsv(new[] { "№", "Xona" }));
            text.Append(";");
            text.Append(GroupRow(columns));
            text.AppendLine(";Plintus, m;Otkos, m");

            // 2-satr: har bir ustunning pardoz sastavi.
            text.Append(JoinCsv(new[] { string.Empty, string.Empty }));
            text.Append(";");
            text.Append(JoinCsv(columns.Select(column => column.Finish)));
            text.AppendLine(";;");

            Dictionary<FinishMatrixColumn, double> totals =
                columns.ToDictionary(column => column, column => 0d);
            double plintusTotal = 0;
            double otkosTotal = 0;

            foreach (FinishRow row in _rows)
            {
                List<string> cells = new List<string> { row.Number, row.Name };

                foreach (FinishMatrixColumn column in columns)
                {
                    double area = FinishParams.MatrixArea(row, column);
                    totals[column] += area;
                    cells.Add(area > 0 ? Number(area) : string.Empty);
                }

                cells.Add(Number(row.PlintusLength));
                cells.Add(Number(row.OtkosLength));
                plintusTotal += row.PlintusLength;
                otkosTotal += row.OtkosLength;
                text.AppendLine(JoinCsv(cells));
            }

            List<string> totalCells = new List<string> { "Jami", string.Empty };
            foreach (FinishMatrixColumn column in columns)
            {
                totalCells.Add(Number(totals[column]));
            }

            totalCells.Add(Number(plintusTotal));
            totalCells.Add(Number(otkosTotal));
            text.AppendLine(JoinCsv(totalCells));

            try
            {
                File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
                MessageBox.Show(this, "CSV saqlandi: " + dialog.FileName, "BIM", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "CSV yozilmadi: " + ex.Message, "BIM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ------------------------------------------------------------------ yordamchi

        /// <summary>Yuza turi sarlavhasi: faqat guruhning birinchi ustunida turadi.</summary>
        private static string GroupRow(List<FinishMatrixColumn> columns)
        {
            List<string> cells = new List<string>();

            foreach (FinishMatrixColumn column in columns)
            {
                bool first = !columns.Any(other =>
                    !ReferenceEquals(other, column) &&
                    other.Surface == column.Surface &&
                    columns.IndexOf(other) < columns.IndexOf(column));

                cells.Add(first ? column.Group : string.Empty);
            }

            return JoinCsv(cells);
        }

        private static string JoinCsv(IEnumerable<string> cells)
        {
            return string.Join(";", cells.Select(cell => cell.Replace(";", ",")));
        }

        /// <summary>Pardoz turi bo'yicha maydonlarni yig'adi.</summary>
        internal static List<FinishSummaryRow> BuildSummary(List<FinishRow> rows)
        {
            Dictionary<(string Finish, string Surface), FinishSummaryRow> map =
                new Dictionary<(string, string), FinishSummaryRow>();

            foreach (FinishRow row in rows)
            {
                Add(map, row.CeilingFinish, "Потолок", row.CeilingArea);

                // Devor ikki zonaga bo'linsa, har zona o'z sastaviga yoziladi.
                if (row.WallUpperArea > 0.001)
                {
                    Add(map, row.WallFinish, "Стены", row.WallLowerArea);
                    Add(map, row.WallUpperFinish, "Стены", row.WallUpperArea);
                }
                else
                {
                    Add(map, row.WallFinish, "Стены", row.WallArea);
                }

                Add(map, row.FloorFinish, "Пол", row.FloorArea);
            }

            return map.Values
                .OrderBy(row => row.Finish, StringComparer.CurrentCulture)
                .ThenBy(row => row.Surface, StringComparer.CurrentCulture)
                .ToList();
        }

        private static void Add(Dictionary<(string Finish, string Surface), FinishSummaryRow> map, string finish, string surface, double area)
        {
            if (area <= 0)
            {
                return;
            }

            string key = finish.Length > 0 ? finish : EmptyFinish;
            (string, string) pair = (key, surface);

            if (!map.TryGetValue(pair, out FinishSummaryRow? row))
            {
                row = new FinishSummaryRow { Finish = key, Surface = surface };
                map[pair] = row;
            }

            row.Rooms++;
            row.Area += area;
        }

        private static string Finish(string value)
        {
            return value.Length > 0 ? value : EmptyFinish;
        }

        private static string Number(double value)
        {
            return value.ToString("0.00", CultureInfo.CurrentCulture);
        }

        private static string CellText(object? value)
        {
            return value?.ToString()?.Trim() ?? string.Empty;
        }
    }
}
