using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using Color = System.Drawing.Color;
using Point = System.Drawing.Point;
using Panel = System.Windows.Forms.Panel;

namespace ArchHelper.Commands
{
    /// <summary>Eshik va deraza jadvalining bitta satri.</summary>
    public class OpeningRow
    {
        /// <summary>Tiporazmer elementi id raqami: material shu yerga yoziladi.</summary>
        public long TypeIdValue { get; set; }

        /// <summary>Bo'lim: "Eshik bloklari" yoki "Deraza bloklari".</summary>
        public string Section { get; set; } = string.Empty;

        /// <summary>Markirovka tiporazmer.</summary>
        public string Mark { get; set; } = string.Empty;

        public string Material { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }

        /// <summary>Bir dona maydoni, m².</summary>
        public double UnitArea { get; set; }

        /// <summary>Umumiy maydon, m².</summary>
        public double TotalArea { get; set; }
    }

    /// <summary>
    /// Modeldan eshik va deraza satrlarini yig'adi.
    /// Bir xil turdagi elementlar bitta satrga yig'iladi.
    /// </summary>
    internal static class OpeningScheduleData
    {
        private const string Empty = "—";

        public static List<OpeningRow> Collect(Document doc)
        {
            Dictionary<ElementId, OpeningRow> map = new Dictionary<ElementId, OpeningRow>();

            foreach (Element element in OpeningParams.All(doc))
            {
                ElementId typeId = element.GetTypeId();

                if (typeId is null || typeId == ElementId.InvalidElementId)
                {
                    continue;
                }

                if (!map.TryGetValue(typeId, out OpeningRow? row))
                {
                    (string material, double width, double height) = OpeningParams.Describe(doc, element);

                    row = new OpeningRow
                    {
                        TypeIdValue = typeId.Value,
                        Section = OpeningParams.KindName(element),
                        Mark = Text(TypeMark(doc, typeId)),
                        Material = Text(ManualMaterial(doc, typeId, material)),
                        Name = OpeningParams.ShortName(element, width, height),
                        UnitArea = SquareMeters(width, height),
                    };

                    map[typeId] = row;
                }

                row.Count++;
                row.TotalArea += row.UnitArea;
            }

            return map.Values
                .OrderBy(item => item.Section == OpeningParams.DoorSection ? 0 : 1)
                .ThenBy(item => item.Mark, StringComparer.CurrentCulture)
                .ThenBy(item => item.Name, StringComparer.CurrentCulture)
                .ToList();
        }

        /// <summary>Revit o'lchami futda: maydon m² ga o'giriladi.</summary>
        private static double SquareMeters(double width, double height)
        {
            return width * height * 0.09290304;
        }

        /// <summary>Material: avval qo'lda yozilgan qiymat, keyin modeldan olingan.</summary>
        private static string ManualMaterial(Document doc, ElementId typeId, string computed)
        {
            Element? type = doc.GetElement(typeId);
            string manual = type is null ? string.Empty : OpeningParams.ReadText(type, OpeningParams.Material);

            return manual.Length > 0 ? manual : computed;
        }

        private static string TypeMark(Document doc, ElementId typeId)
        {
            try
            {
                Parameter? parameter = doc.GetElement(typeId)?.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK);
                return parameter is null ? string.Empty : parameter.AsString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static string TypeName(Document doc, ElementId typeId)
        {
            try
            {
                Element? type = doc.GetElement(typeId);
                if (type is null)
                {
                    return string.Empty;
                }

                if (type is ElementType elementType && elementType.FamilyName.Length > 0)
                {
                    return elementType.FamilyName + ": " + elementType.Name;
                }

                return type.Name;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static string Text(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? Empty : value.Trim();
        }
    }

    /// <summary>
    /// Eshik va deraza jadvalini yasashdan oldin ko'rsatiladigan oyna.
    /// "Jadvalni yaratish" bosilsa Revit jadvali yasaladi.
    /// </summary>
    public class OpeningScheduleForm : System.Windows.Forms.Form
    {
        private readonly List<OpeningRow> _rows;

        private readonly DataGridView _grid = new DataGridView();

        public OpeningScheduleForm(List<OpeningRow> rows)
        {
            _rows = rows;

            Text = "BIM - Eshik va deraza jadvali";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(980, 620);
            MinimumSize = new Size(820, 520);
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
                Padding = new Padding(16, 12, 16, 0),
            };

            Label title = new Label
            {
                Text = "Eshik va deraza jadvali",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 10),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = _rows.Count + " ta tur. Bir markirovka tiporazmer — bitta satr. Materialni qo'lda yozish mumkin.",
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
            // Faqat Material ustuni tahrirlanadi.
            _grid.ReadOnly = false;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.GridColor = Color.FromArgb(216, 216, 216);

            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = 34;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 248);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(72, 82, 94);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            _grid.EnableHeadersVisualStyles = false;
            _grid.RowTemplate.Height = 28;

            AddColumn(_grid, "Section", "", 130);
            AddColumn(_grid, "Mark", "№", 70, true);
            AddColumn(_grid, "Material", "Material", 200, false, true);
            AddColumn(_grid, "Name", "Nomlanishi", 200, false, true);
            AddColumn(_grid, "Count", "Soni", 70, true);
            AddColumn(_grid, "UnitArea", "m² 1 dona", 90, true);
            AddColumn(_grid, "TotalArea", "Eslatma, m²", 100, true);

            _grid.RowsAdded += (sender, args) => StyleSectionRows();
            _grid.CellEndEdit += (sender, args) => CollectFromGrid();

            Controls.Add(_grid);
            Controls.Add(BuildBottom());
            Controls.Add(header);
        }

        private static void AddColumn(
            DataGridView grid,
            string name,
            string header,
            int width,
            bool number = false,
            bool editable = false)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = width,
                ReadOnly = !editable,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            };

            if (number)
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.DefaultCellStyle.Padding = new Padding(0, 0, 6, 0);
            }
            else
            {
                column.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            }

            grid.Columns.Add(column);
        }

        private System.Windows.Forms.Control BuildBottom()
        {
            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(247, 249, 251),
            };

            bottom.Controls.Add(new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(221, 227, 233),
            });

            Label totals = new Label
            {
                AutoSize = true,
                Location = new Point(16, 21),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(72, 82, 94),
                Text = "Jami: " + _rows.Sum(row => row.Count).ToString(CultureInfo.CurrentCulture) +
                       " dona · " + Number(_rows.Sum(row => row.TotalArea)) + " m²",
            };

            Button create = new Button
            {
                Text = "Jadvalni yaratish",
                Top = 14,
                Width = 168,
                Height = 32,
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
                Top = 14,
                Width = 120,
                Height = 32,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
            };
            close.FlatAppearance.BorderColor = Color.FromArgb(198, 207, 216);
            close.Click += (sender, args) => Close();

            bottom.Controls.Add(totals);
            bottom.Controls.Add(create);
            bottom.Controls.Add(close);

            AcceptButton = create;
            CancelButton = close;

            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(300, bottom.Width - close.Width - 16);
                create.Left = Math.Max(150, close.Left - create.Width - 8);
            };

            return bottom;
        }

        private void FillGrid()
        {
            _grid.Rows.Clear();

            string section = string.Empty;

            foreach (OpeningRow row in _rows)
            {
                string label = row.Section == section ? string.Empty : row.Section;
                section = row.Section;

                int index = _grid.Rows.Add(
                    label,
                    row.Mark,
                    row.Material,
                    row.Name,
                    row.Count.ToString(CultureInfo.CurrentCulture),
                    Number(row.UnitArea),
                    Number(row.TotalArea));

                _grid.Rows[index].Tag = row;
            }
        }

        /// <summary>Qo'lda yozilgan materialni satrlarga ko'chiradi.</summary>
        private void CollectFromGrid()
        {
            foreach (DataGridViewRow gridRow in _grid.Rows)
            {
                if (gridRow.Tag is OpeningRow row)
                {
                    row.Material = CellText(gridRow.Cells["Material"].Value);
                }
            }
        }

        private static string CellText(object? value)
        {
            return value?.ToString()?.Trim() ?? string.Empty;
        }

        /// <summary>Bo'lim sarlavhasi turadigan satrni ajratib ko'rsatadi.</summary>
        private void StyleSectionRows()
        {
            string section = string.Empty;

            foreach (DataGridViewRow row in _grid.Rows)
            {
                object? value = row.Cells["Section"].Value;
                string text = value?.ToString() ?? string.Empty;

                if (text.Length == 0)
                {
                    continue;
                }

                section = text;
                row.DefaultCellStyle.BackColor = Color.FromArgb(237, 242, 248);
                row.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 51);
            }
        }

        private static string Number(double value)
        {
            return value.ToString("0.00", CultureInfo.CurrentCulture);
        }
    }
}
