using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Pol jadvali oynasi: har bir xil pol sastavi alohida qatorda.
    /// Ustunlar: Xonalar, Satx, Chizma, Pol sastavi, Maydon.
    /// </summary>
    public class FloorScheduleForm : Form
    {
        private readonly List<FloorTableRow> _rows;
        private readonly int _roomCount;

        private readonly DataGridView _grid = new DataGridView();
        private int _drawingColumnIndex = -1;

        public FloorScheduleForm(List<FloorTableRow> rows, int roomCount)
        {
            _rows = rows;
            _roomCount = roomCount;

            Text = "BIM - Pol jadvali";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1060, 620);
            MinimumSize = new Size(860, 480);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            BuildUi();
            FillGrid();

            Shown += (sender, args) =>
            {
                _grid.ClearSelection();
                _grid.CurrentCell = null;
            };
        }

        /// <summary>Foydalanuvchi "Jadvalni yaratish" tugmasini bosgan bo'lsa true.</summary>
        public bool CreateSchedule { get; private set; }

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
                Text = "Pol jadvali",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 10),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = _rows.Count + " xil pol sastavi, " + _roomCount + " ta xona.",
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
            _grid.AllowUserToResizeRows = false;
            _grid.ReadOnly = true;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            _grid.Columns.Add(AddColumn("Xonalar", "Xonalar", 110));

            DataGridViewTextBoxColumn symbol = AddColumn("Symbol", "Satx", 60);
            symbol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(symbol);

            DataGridViewTextBoxColumn drawing = AddColumn("Drawing", "Chizma", 150);
            _drawingColumnIndex = _grid.Columns.Add(drawing);
            _grid.CellPainting += PaintDrawingCell;

            DataGridViewTextBoxColumn composition = AddColumn("Composition", "Pol sastavi", 480);
            composition.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            composition.DefaultCellStyle.Padding = new Padding(4, 4, 4, 4);
            _grid.Columns.Add(composition);

            DataGridViewTextBoxColumn area = AddColumn("Area", "Maydon, m²", 100);
            area.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(area);

            Controls.Add(_grid);
            Controls.Add(BuildBottom());
            Controls.Add(header);
        }

        private static DataGridViewTextBoxColumn AddColumn(string name, string header, int weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                FillWeight = weight,
                MinimumWidth = 55,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            };

            return column;
        }

        private Control BuildBottom()
        {
            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(245, 245, 245),
            };

            Button export = new Button
            {
                Text = "CSV ga saqlash",
                Left = 12,
                Top = 13,
                Width = 140,
                Height = 30,
            };
            export.Click += (sender, args) => ExportCsv();

            Button create = new Button
            {
                Text = "Jadvalni yaratish",
                Left = 160,
                Top = 13,
                Width = 150,
                Height = 30,
                BackColor = Color.FromArgb(46, 111, 183),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
            };
            create.FlatAppearance.BorderSize = 0;
            create.Click += (sender, args) =>
            {
                CreateSchedule = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            Button close = new Button
            {
                Text = "Bekor qilish",
                Top = 13,
                Width = 110,
                Height = 30,
            };
            close.Click += (sender, args) => Close();

            AcceptButton = create;
            CancelButton = close;

            bottom.Controls.Add(export);
            bottom.Controls.Add(create);
            bottom.Controls.Add(close);

            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(320, bottom.Width - close.Width - 14);
                create.Left = Math.Max(160, close.Left - create.Width - 8);
            };

            return bottom;
        }

        private void FillGrid()
        {
            _grid.Rows.Clear();

            foreach (FloorTableRow row in _rows)
            {
                // Chizma ustuni bo'sh qoladi: uning o'rniga qatlamli qirqim chiziladi.
                int index = _grid.Rows.Add(
                    row.Rooms,
                    row.Symbol,
                    string.Empty,
                    row.Composition ?? string.Empty,
                    Number(row.Area));

                _grid.Rows[index].Tag = row;

                // Qator balandligi qatlam soniga va sastav qatorlari soniga qarab.
                int compositionLines = (row.Composition ?? string.Empty)
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
                _grid.Rows[index].Height = Math.Max(
                    Math.Max(64, Math.Max(row.LayerCount, 1) * 13 + 26),
                    compositionLines * 16 + 12);
            }
        }

        /// <summary>"Chizma" ustuniga pol qirqimini chizadi: qatlamlar va strelkalar raqamlari.</summary>
        private void PaintDrawingCell(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.ColumnIndex != _drawingColumnIndex || e.RowIndex < 0 || e.Graphics is null)
            {
                return;
            }

            if (_grid.Rows[e.RowIndex].Tag is not FloorTableRow row)
            {
                return;
            }

            e.PaintBackground(e.CellBounds, true);
            FloorSectionDrawing.Draw(e.Graphics, e.CellBounds, Math.Max(2, row.LayerCount));
            e.Handled = true;
        }

        private void ExportCsv()
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV fayl (*.csv)|*.csv",
                FileName = "pol_jadvali.csv",
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("Pol jadvali");
            text.AppendLine(JoinCsv(new[] { "Xonalar", "Satx", "Chizma", "Pol sastavi", "Maydon, m²" }));

            foreach (FloorTableRow row in _rows)
            {
                text.AppendLine(JoinCsv(new[]
                {
                    row.Rooms,
                    row.Symbol,
                    row.Drawing,
                    row.Composition,
                    Number(row.Area),
                }));
            }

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

        private static string JoinCsv(IEnumerable<string> cells)
        {
            List<string> list = new List<string>();
            foreach (string cell in cells)
            {
                list.Add((cell ?? string.Empty).Replace(";", ","));
            }

            return string.Join(";", list);
        }

        private static string Number(double value)
        {
            return value.ToString("0.00", CultureInfo.CurrentCulture);
        }
    }
}
