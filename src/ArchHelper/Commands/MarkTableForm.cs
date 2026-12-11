using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ArchHelper.Commands
{
    public class MarkRow
    {
        public string Mark { get; set; } = "";
        public string Material { get; set; } = "";
        public string Dimensions { get; set; } = "";
        public int Count { get; set; }
        public double UnitArea { get; set; }
        public double TotalArea { get; set; }
    }

    public class MarkTableForm : Form
    {
        private readonly List<MarkRow> _rows;
        private readonly DataGridView _grid;

        public MarkTableForm(List<MarkRow> rows, string summary)
        {
            _rows = rows;

            Text = "Eshik va deraza markirovkasi - jadval";
            Width = 760;
            Height = 460;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;

            Label lbl = new Label
            {
                Text = summary,
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(8, 8, 8, 4),
                Font = new Font("Segoe UI", 9f),
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
            };

            _grid.Columns.Add("Mark", "Марка");
            _grid.Columns.Add("Material", "Материал");
            _grid.Columns.Add("Dims", "Размеры (мм)");
            _grid.Columns.Add("Count", "Кол-во");
            _grid.Columns.Add("Unit", "Площадь 1 шт (м²)");
            _grid.Columns.Add("Total", "Общая площадь (м²)");

            foreach (MarkRow r in _rows)
            {
                _grid.Rows.Add(
                    r.Mark,
                    r.Material,
                    r.Dimensions,
                    r.Count,
                    r.UnitArea.ToString("0.000"),
                    r.TotalArea.ToString("0.000"));
            }

            Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            Button export = new Button { Text = "CSV ga saqlash", Left = 8, Top = 8, Width = 140, Height = 28 };
            Button close = new Button { Text = "Yopish", Left = 156, Top = 8, Width = 100, Height = 28 };
            export.Click += Export_Click;
            close.Click += (s, e) => Close();
            buttons.Controls.Add(export);
            buttons.Controls.Add(close);

            Controls.Add(_grid);
            Controls.Add(buttons);
            Controls.Add(lbl);
        }

        private void Export_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "CSV fayl (*.csv)|*.csv",
                FileName = "eshik_deraza_markirovka.csv",
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Марка;Материал;Размеры (мм);Количество;Площадь 1 шт (м²);Общая площадь (м²)");
            foreach (MarkRow r in _rows)
            {
                sb.AppendLine($"{r.Mark};{r.Material};{r.Dimensions};{r.Count};{r.UnitArea.ToString("0.000")};{r.TotalArea.ToString("0.000")}");
            }
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("CSV saqlandi: " + dlg.FileName, "ArchHelper", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
