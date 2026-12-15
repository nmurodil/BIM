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
                _grid.Rows[index].Height = Math.Max(64, Math.Max(row.LayerCount, 1) * 13 + 26);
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

        /// <summary>Pol qirqimi rasmdagidek: shtrixli plita, nuqtali qatlam, ustki qatlam
        /// va vertikal strelka ustida 1..N raqamlar (1 - eng ustki qatlam).</summary>
        private static void DrawSection(Graphics graphics, Rectangle bounds, int layers)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int count = Math.Max(2, layers);
            int width = 50;
            int left = bounds.Left + 8;
            int bottom = bounds.Bottom - 6;
            int sectionHeight = 32;

            if (bounds.Height < (count * 10) + sectionHeight + 10)
            {
                sectionHeight = Math.Max(20, bounds.Height - (count * 10) - 10);
            }

            int top = bottom - sectionHeight;
            int center = left + (width / 2);

            Pen edge = new Pen(Color.FromArgb(55, 60, 70), 1F);
            Pen thin = new Pen(Color.FromArgb(90, 95, 105), 1F);

            float baseHeight = Math.Max(7F, sectionHeight * 0.30F);
            float coverHeight = 4F;
            float baseTop = bottom - baseHeight;
            float coverBottom = top + coverHeight;

            // Eng pastki qavat: mavjud pol plitasi (shtrixli).
            RectangleF baseRect = new RectangleF(left, baseTop, width, baseHeight);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(206, 206, 206)))
            {
                graphics.FillRectangle(fill, baseRect);
            }

            using (Pen hatch = new Pen(Color.FromArgb(110, 110, 110), 1F))
            {
                Region old = graphics.Clip;
                graphics.SetClip(baseRect);

                for (float hatchX = baseRect.Left - baseRect.Height; hatchX < baseRect.Right; hatchX += 4F)
                {
                    graphics.DrawLine(hatch, hatchX, baseRect.Bottom, hatchX + baseRect.Height, baseRect.Top);
                }

                graphics.Clip = old;
            }

            graphics.DrawRectangle(edge, baseRect.X, baseRect.Y, baseRect.Width, baseRect.Height);

            // O'rta qavat: nuqtali to'ldirish (styajka, shag'al).
            RectangleF middleRect = new RectangleF(left, coverBottom, width, Math.Max(3F, baseTop - coverBottom));
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(238, 237, 232)))
            {
                graphics.FillRectangle(fill, middleRect);
            }

            using (SolidBrush speck = new SolidBrush(Color.FromArgb(105, 105, 105)))
            {
                int row = 0;
                for (float y = middleRect.Top + 3F; y < middleRect.Bottom - 1F; y += 4F, row++)
                {
                    for (float dotX = middleRect.Left + (row % 2 == 0 ? 3F : 5F); dotX < middleRect.Right - 1F; dotX += 4F)
                    {
                        graphics.FillRectangle(speck, dotX, y, 1.2F, 1.2F);
                    }
                }
            }

            graphics.DrawRectangle(thin, middleRect.X, middleRect.Y, middleRect.Width, middleRect.Height);

            // Ustki pardoz qatlami.
            RectangleF coverRect = new RectangleF(left, top, width, coverHeight);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(95, 100, 112)))
            {
                graphics.FillRectangle(fill, coverRect);
            }

            graphics.DrawRectangle(edge, coverRect.X, coverRect.Y, coverRect.Width, coverRect.Height);

            // Pastki o'rtada uzilish belgisi.
            PointF[] zigzag =
            {
                new PointF(center - 5F, bottom),
                new PointF(center - 1F, bottom - 3F),
                new PointF(center + 2F, bottom - 0.5F),
                new PointF(center + 5F, bottom - 3F),
            };
            graphics.DrawLines(edge, zigzag);

            // Vertikal strelka: raqamlar 1 dan N gacha tepaga qarab.
            float space = top - bounds.Top - 20F;
            float step = count > 1 ? Math.Clamp(space / (count - 1), 6F, 11F) : 11F;
            float tickY = top - 7F;
            float topTick = tickY - (step * (count - 1));
            float x = center;

            using (Font font = new Font("Segoe UI", step >= 9F ? 7.5F : 6.5F, FontStyle.Regular))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(25, 30, 40)))
            using (SolidBrush paper = new SolidBrush(Color.White))
            using (StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            })
            {
                graphics.DrawLine(thin, x, topTick, x, top - 1F);

                for (int number = 1; number <= count; number++)
                {
                    float y = tickY - (step * (number - 1));
                    graphics.DrawLine(edge, x - 7F, y, x + 7F, y);

                    RectangleF textRect = new RectangleF(x - 7F, y - step, 14F, step);
                    graphics.FillRectangle(paper, textRect);
                    graphics.DrawString(number.ToString(), font, ink, textRect, format);
                }
            }

            edge.Dispose();
            thin.Dispose();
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
