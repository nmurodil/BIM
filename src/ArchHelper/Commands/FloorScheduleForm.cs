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
                    row.Composition,
                    Number(row.Area));

                _grid.Rows[index].Tag = row;

                // Chizma raqamlari sig'ishi uchun qator balandligi qatlam soniga qarab.
                _grid.Rows[index].Height = Math.Max(62, Math.Max(row.LayerCount, 1) * 13 + 20);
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
            DrawSection(e.Graphics, e.CellBounds, Math.Max(2, row.LayerCount));
            e.Handled = true;
        }

        /// <summary>Pol qatlamlari qirqimi: pastda mavjud pol, tepada pardoz qatlamlari.</summary>
        private static void DrawSection(Graphics graphics, Rectangle bounds, int layers)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int left = bounds.Left + 6;
            int stackWidth = 32;
            int bottom = bounds.Bottom - 6;
            int stackHeight = Math.Min(34, Math.Max(16, bounds.Height / 3));
            int top = bottom - stackHeight;

            // Qatlam balandliklari: pastki qavat (mavjud pol) qalinroq.
            int count = Math.Max(2, layers);
            float baseHeight = Math.Max(5F, stackHeight * 0.28F);
            float finishHeight = (stackHeight - baseHeight) / (count - 1);

            Pen edge = new Pen(Color.FromArgb(70, 75, 85), 1F);
            Color[] fills =
            {
                Color.FromArgb(140, 105, 70),
                Color.FromArgb(205, 185, 145),
                Color.FromArgb(180, 198, 220),
                Color.FromArgb(226, 220, 205),
                Color.FromArgb(200, 200, 200),
                Color.FromArgb(214, 214, 214),
            };

            // Mavjud pol (eng pastki qatlam) - kulrang, shtrix bilan.
            RectangleF baseRect = new RectangleF(left, bottom - baseHeight, stackWidth, baseHeight);

            using (SolidBrush baseBrush = new SolidBrush(Color.FromArgb(205, 205, 205)))
            {
                graphics.FillRectangle(baseBrush, baseRect);
            }

            using (Pen hatch = new Pen(Color.FromArgb(120, 120, 120), 1F))
            {
                Region old = graphics.Clip;
                graphics.SetClip(baseRect);

                for (float x = baseRect.Left - baseRect.Height; x < baseRect.Right; x += 4F)
                {
                    graphics.DrawLine(hatch, x, baseRect.Bottom, x + baseRect.Height, baseRect.Top);
                }

                graphics.Clip = old;
            }

            graphics.DrawRectangle(edge, baseRect.X, baseRect.Y, baseRect.Width, baseRect.Height);

            // Pardoz qatlamlari: pastdan tepaga.
            float y = baseRect.Top;
            for (int index = 0; index < count - 1; index++)
            {
                float height = Math.Max(2F, finishHeight);
                RectangleF layerRect = new RectangleF(left, y - height, stackWidth, height);

                using (SolidBrush brush = new SolidBrush(fills[index % fills.Length]))
                {
                    graphics.FillRectangle(brush, layerRect);
                }

                graphics.DrawRectangle(edge, layerRect.X, layerRect.Y, layerRect.Width, layerRect.Height);
                y -= height;
            }

            int stackTop = (int)Math.Round(y);

            // O'ng tomonda raqamli strelka: 1 - ustki qatlam, oxirgisi - mavjud pol.
            int leaderX = left + stackWidth + 10;
            float labelStep = count > 1
                ? Math.Min(12F, (stackTop - bounds.Top - 10F) / (count - 1))
                : 12F;
            float labelY = stackTop - 4F;

            using (Pen leader = new Pen(Color.FromArgb(40, 45, 55), 1F))
            using (Font font = new Font("Segoe UI", 7.5F, FontStyle.Regular))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(30, 35, 45)))
            {
                float topLabelY = labelY - (labelStep * (count - 1));
                graphics.DrawLine(leader, leaderX, topLabelY - 5F, leaderX, stackTop - 4F);

                for (int number = 1; number <= count; number++)
                {
                    float cy = labelY - (labelStep * (number - 1));
                    graphics.DrawLine(leader, leaderX, cy, leaderX + 5F, cy);
                    graphics.DrawString(number.ToString(), font, ink, leaderX + 7F, cy - 7F);
                }
            }

            edge.Dispose();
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

            File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
            MessageBox.Show(this, "CSV saqlandi: " + dialog.FileName, "BIM", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
