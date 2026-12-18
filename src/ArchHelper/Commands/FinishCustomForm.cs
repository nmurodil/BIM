using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Qo'lda sastav kiritish oynasi: sirt (devor, pol, shift), nomi va qatlamlar.
    /// Har bir qatlam alohida qatorda: nomi va qalinligi (mm).
    /// Qatlamlar soni cheklanmagan: 3, 4, 5... xohlagancha.
    /// </summary>
    public class FinishCustomForm : Form
    {
        private readonly ComboBox _surface = new ComboBox();
        private readonly TextBox _name = new TextBox();
        private readonly DataGridView _grid = new DataGridView();
        private readonly ListBox _saved = new ListBox();

        private sealed class SurfaceItem
        {
            public SurfaceItem(string key, string title)
            {
                Key = key;
                Title = title;
            }

            public string Key { get; }

            public string Title { get; }

            public override string ToString() => Title;
        }

        public FinishCustomForm()
        {
            Text = "BIM - Sastav qo'lda kiritish";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(660, 560);
            MinimumSize = new Size(560, 460);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            MinimizeBox = false;

            BuildUi();
            ReloadSaved();
        }

        private void BuildUi()
        {
            Label kindCaption = new Label { Text = "Sirt", Location = new Point(16, 18), AutoSize = true };
            _surface.Location = new Point(90, 14);
            _surface.Width = 140;
            _surface.DropDownStyle = ComboBoxStyle.DropDownList;
            _surface.Items.AddRange(new object[]
            {
                new SurfaceItem(CustomFinishStore.Wall, "Devor"),
                new SurfaceItem(CustomFinishStore.Floor, "Pol"),
                new SurfaceItem(CustomFinishStore.Ceiling, "Shift"),
            });
            _surface.SelectedIndex = 1;

            Label nameCaption = new Label { Text = "Nomi", Location = new Point(248, 18), AutoSize = true };
            _name.Location = new Point(300, 14);
            _name.Width = 320;

            Label savedCaption = new Label
            {
                Text = "Saqlangan qo'lda sastavlar",
                Location = new Point(16, 54),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            _saved.Location = new Point(16, 78);
            _saved.Size = new Size(240, 110);
            _saved.IntegralHeight = false;
            _saved.SelectedIndexChanged += (sender, args) => LoadSelected();

            Button remove = new Button
            {
                Text = "Tanlanganini o'chirish",
                Location = new Point(16, 194),
                Size = new Size(160, 28),
            };
            remove.Click += (sender, args) => DeleteSelected();

            Label hint = new Label
            {
                Text = "Qatlamlar: 1-qator — ustki (ko'rinadigan) qatlam, oxirgi qator — pastki.\r\n" +
                       "Har bir qator alohida qatlam. Qatlamlar soni cheklanmagan.\r\n" +
                       "Pol sastavida \"Существующий пол, состав\" pastki qator bo'lib qo'shiladi.",
                Location = new Point(276, 54),
                Size = new Size(344, 56),
                ForeColor = Color.FromArgb(80, 90, 100),
            };

            _grid.Location = new Point(16, 232);
            _grid.Size = new Size(604, 236);
            _grid.AllowUserToAddRows = true;
            _grid.AllowUserToDeleteRows = true;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.EditingControlShowing += (sender, args) =>
            {
                // Qalinlikka vergul ham yozish mumkin.
                if (_grid.CurrentCell is DataGridViewTextBoxCell &&
                    _grid.CurrentCell.ColumnIndex == 1 && args.Control is TextBox box)
                {
                    box.KeyPress -= ThicknessKeyPress;
                    box.KeyPress += ThicknessKeyPress;
                }
            };

            DataGridViewTextBoxColumn layerName = new DataGridViewTextBoxColumn
            {
                Name = "Name",
                HeaderText = "Qatlam nomi",
                FillWeight = 80,
            };

            DataGridViewTextBoxColumn thickness = new DataGridViewTextBoxColumn
            {
                Name = "Thickness",
                HeaderText = "Qalinlik, mm",
                FillWeight = 20,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight },
            };

            _grid.Columns.Add(layerName);
            _grid.Columns.Add(thickness);

            Button save = new Button
            {
                Text = "Saqlash",
                Location = new Point(16, 480),
                Size = new Size(140, 34),
                BackColor = Color.FromArgb(46, 111, 183),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
            };
            save.FlatAppearance.BorderSize = 0;
            save.Click += (sender, args) => SaveFinish();

            Button close = new Button
            {
                Text = "Yopish",
                Location = new Point(170, 480),
                Size = new Size(110, 34),
            };
            close.Click += (sender, args) => Close();

            AcceptButton = save;
            CancelButton = close;

            Controls.Add(kindCaption);
            Controls.Add(_surface);
            Controls.Add(nameCaption);
            Controls.Add(_name);
            Controls.Add(savedCaption);
            Controls.Add(_saved);
            Controls.Add(remove);
            Controls.Add(hint);
            Controls.Add(_grid);
            Controls.Add(save);
            Controls.Add(close);
        }

        private static void ThicknessKeyPress(object? sender, KeyPressEventArgs e)
        {
            if (char.IsDigit(e.KeyChar) || e.KeyChar == ',' || e.KeyChar == '.' ||
                e.KeyChar == (char)Keys.Back || char.IsControl(e.KeyChar))
            {
                return;
            }

            e.Handled = true;
        }

        private static string SurfaceTitle(string key)
        {
            switch (key)
            {
                case CustomFinishStore.Wall:
                    return "Devor";
                case CustomFinishStore.Ceiling:
                    return "Shift";
                default:
                    return "Pol";
            }
        }

        private void ReloadSaved()
        {
            _saved.Items.Clear();
            foreach (CustomFinishStore.FinishData item in CustomFinishStore.All)
            {
                _saved.Items.Add(item);
            }
        }

        private void LoadSelected()
        {
            if (_saved.SelectedItem is not CustomFinishStore.FinishData data)
            {
                return;
            }

            string key = data.Surface;
            foreach (object item in _surface.Items)
            {
                if (item is SurfaceItem surface && string.Equals(surface.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    _surface.SelectedItem = item;
                    break;
                }
            }

            _name.Text = data.Name;
            FillGrid(data);
        }

        private void FillGrid(CustomFinishStore.FinishData data)
        {
            _grid.Rows.Clear();

            // Faylda pastdan yuqoriga saqlanadi; oynada ustki qatlam birinchi turadi.
            foreach (CustomFinishStore.LayerData layer in data.Layers.AsEnumerable().Reverse())
            {
                _grid.Rows.Add(layer.Name, layer.Thickness.ToString("0.##", CultureInfo.InvariantCulture));
            }
        }

        private void DeleteSelected()
        {
            if (_saved.SelectedItem is not CustomFinishStore.FinishData data)
            {
                return;
            }

            if (MessageBox.Show(this, "\"" + data.Name + "\" o'chirilsinmi?", "BIM",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            if (!CustomFinishStore.Remove(data))
            {
                MessageBox.Show(this, "Sastav o'chirilmadi: " + CustomFinishStore.FilePath(),
                    "BIM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            FinishCatalog.ReloadCustom();
            ReloadSaved();
            _grid.Rows.Clear();
            _name.Text = string.Empty;
        }

        private void SaveFinish()
        {
            string name = _name.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show(this, "Sastav nomini yozing.", "BIM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _name.Focus();
                return;
            }

            // Qatlamlar oynada ustidan pastga; faylga pastdan yuqoriga yozamiz.
            List<CustomFinishStore.LayerData> layers = new List<CustomFinishStore.LayerData>();

            for (int index = _grid.Rows.Count - 1; index >= 0; index--)
            {
                DataGridViewRow row = _grid.Rows[index];
                string layerName = Cell(row, 0).Trim();
                if (layerName.Length == 0)
                {
                    continue;
                }

                layers.Add(new CustomFinishStore.LayerData
                {
                    Name = layerName,
                    Thickness = ParseThickness(Cell(row, 1)),
                });
            }

            if (layers.Count == 0)
            {
                MessageBox.Show(this, "Kamida bitta qatlam yozing: qatlam nomi va qalinligi (mm).",
                    "BIM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string surface = (_surface.SelectedItem as SurfaceItem)?.Key ?? CustomFinishStore.Floor;

            bool saved = CustomFinishStore.Save(new CustomFinishStore.FinishData
            {
                Surface = surface,
                Name = name,
                Layers = layers,
            });

            if (!saved)
            {
                MessageBox.Show(this, "Sastav faylga yozilmadi: " + CustomFinishStore.FilePath(),
                    "BIM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            FinishCatalog.ReloadCustom();
            ReloadSaved();

            MessageBox.Show(this,
                "Sastav saqlandi: " + SurfaceTitle(surface) + " - " + name +
                " (" + layers.Count + " qatlam).\r\n\r\n" +
                "Endi u \"Pardozlash\" oynasidagi ro'yxatda paydo bo'ladi.",
                "BIM", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private string Cell(DataGridViewRow row, int index)
        {
            object? value = row.Cells[index].Value;
            return value is null ? string.Empty : value.ToString() ?? string.Empty;
        }

        private static double ParseThickness(string text)
        {
            string value = (text ?? string.Empty).Trim().Replace(',', '.');
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
            {
                return Math.Max(0, result);
            }

            return 0;
        }
    }
}
