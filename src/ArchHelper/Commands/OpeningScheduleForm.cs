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
                        Section = OpeningParams.KindName(element),
                        Mark = Text(TypeMark(doc, typeId)),
                        Material = Text(material),
                        Name = TypeName(doc, typeId),
                        UnitArea = width * height,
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

            Text = "BIM - Mavjud eshik va romlar";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(980, 620);
            MinimumSize = new Size(820, 520);
            BackColor = Color.FromArgb(250, 250, 250);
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
                BackColor = Color.FromArgb(96, 58, 124),
            };

            Label title = new Label
            {
                Text = "Mavjud eshik va romlar",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(18, 10),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = _rows.Count + " ta tur. Bir xil markirovka tiporazmer bitta satrda turadi.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(232, 224, 240),
                AutoSize = true,
                Location = new Point(20, 37),
                BackColor = Color.Transparent,
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.ReadOnly = true;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.GridColor = Color.FromArgb(216, 216, 216);

            AddColumn(_grid, "Section", "", 130);
            AddColumn(_grid, "Mark", "№", 70);
            AddColumn(_grid, "Material", "Material", 200);
            AddColumn(_grid, "Name", "Nomlanishi", 220);
            AddColumn(_grid, "Count", "Soni", 70);
            AddColumn(_grid, "UnitArea", "m² 1 dona", 90);
            AddColumn(_grid, "TotalArea", "Eslatma, m²", 100);

            _grid.RowsAdded += (sender, args) => StyleSectionRows();

            Controls.Add(_grid);
            Controls.Add(BuildBottom());
            Controls.Add(header);
        }

        private static void AddColumn(DataGridView grid, string name, string header, int width)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = width,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            });
        }

        private System.Windows.Forms.Control BuildBottom()
        {
            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(245, 245, 245),
            };

            Button create = new Button
            {
                Text = "Jadvalni yaratish",
                Left = 12,
                Top = 12,
                Width = 160,
                Height = 32,
                BackColor = Color.FromArgb(96, 58, 124),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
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
                Top = 12,
                Width = 120,
                Height = 32,
            };
            close.Click += (sender, args) => Close();

            bottom.Controls.Add(create);
            bottom.Controls.Add(close);

            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(200, bottom.Width - close.Width - 14);
                create.Left = Math.Max(12, close.Left - create.Width - 8);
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

                _grid.Rows.Add(
                    label,
                    row.Mark,
                    row.Material,
                    row.Name,
                    row.Count.ToString(CultureInfo.CurrentCulture),
                    Number(row.UnitArea),
                    Number(row.TotalArea));
            }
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
                row.DefaultCellStyle.BackColor = Color.FromArgb(226, 232, 246);
                row.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
        }

        private static string Number(double value)
        {
            return value.ToString("0.00", CultureInfo.CurrentCulture);
        }
    }
}
