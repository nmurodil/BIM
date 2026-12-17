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
    /// <summary>Bitta xona uchun pardozlash sozlamalari.</summary>
    public class FinishDesignRow
    {
        /// <summary>Xona elementining id raqami.</summary>
        public long RoomIdValue { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        /// <summary>Devor yuzasi, m².</summary>
        public double WallArea { get; set; }

        /// <summary>Devor perimetri, m.</summary>
        public double WallPerimeter { get; set; }

        /// <summary>Xona devorlaridagi teshiklar chegaralari.</summary>
        public List<WallOpeningRect> WallOpenings { get; set; } = new List<WallOpeningRect>();

        /// <summary>Pol yuzasi, m²: xona yuzasi + eshik osti.</summary>
        public double FloorArea { get; set; }

        /// <summary>Shift yuzasi, m²: xona yuzasi.</summary>
        public double CeilingArea { get; set; }

        /// <summary>Eshik osti maydoni, m². Pol yuzasiga qo'shilgan.</summary>
        public double ThresholdArea { get; set; }

        /// <summary>Xona balandligi, m.</summary>
        public double Height { get; set; }

        /// <summary>Devorning pastki zonasi materiali.</summary>
        public string WallBottom { get; set; } = string.Empty;

        /// <summary>Devorning yuqori zonasi materiali.</summary>
        public string WallUpper { get; set; } = string.Empty;

        /// <summary>Pastki zona balandligi, m. 0 bo'lsa butun devor bir xil.</summary>
        public double ZoneHeight { get; set; }

        public string Floor { get; set; } = string.Empty;

        public string Ceiling { get; set; } = string.Empty;

        /// <summary>Tanlangan shablon nomi.</summary>
        public string PresetName { get; set; } = string.Empty;

        /// <summary>Foydalanuvchi bu xonani o'zgartirganmi.</summary>
        public bool Done { get; set; }

        /// <summary>Pastki zona yuzasi, m².</summary>
        public double LowerArea
        {
            get
            {
                double height = Math.Max(0.1, Height);
                if (ZoneHeight <= 0 || ZoneHeight >= height)
                {
                    return WallArea;
                }

                if (WallPerimeter <= 0.001)
                {
                    return WallArea * (ZoneHeight / height);
                }

                double zone = ZoneHeight;
                double holes = 0;
                foreach (WallOpeningRect opening in WallOpenings)
                {
                    double overlap = Math.Max(0, Math.Min(opening.Top, zone) - opening.Bottom);
                    holes += opening.Width * overlap;
                }

                return Math.Max(0, (WallPerimeter * zone) - holes);
            }
        }

        /// <summary>Yuqori zona yuzasi, m².</summary>
        public double UpperArea => Math.Max(0, WallArea - LowerArea);

        public override string ToString()
        {
            string number = (string.IsNullOrEmpty(Number) ? "-" : Number).PadRight(4);
            string name = Name.Length > 16 ? Name.Substring(0, 16) : Name;

            return (Done ? "* " : "  ") + number + " " + name.PadRight(17) + Short(Floor);
        }

        private static string Short(string text)
        {
            if (text.Length <= 12)
            {
                return text;
            }

            return text.Substring(0, 12);
        }
    }

    /// <summary>
    /// Pardozlash oynasi: chapda barcha xonalar ro'yxati, o'ngda tanlangan xonaning sozlamalari.
    /// Devor ikki zonaga bo'linadi (masalan sanuzelda 1.5 m plitka, tepasi yuviladigan boyoq).
    /// Qatlamlar qalinligi, sarfi va GOST/SP me'yori bilan GOST tartibida ko'rsatiladi.
    /// </summary>
    public class FinishDesignForm : Form
    {
        private readonly List<FinishDesignRow> _rooms;

        private readonly ListBox _list = new ListBox();
        private readonly TextBox _filter = new TextBox();
        private readonly ComboBox _preset = new ComboBox();
        private readonly Label _roomTitle = new Label();
        private readonly Label _roomInfo = new Label();
        private readonly ComboBox _wallBottom = new ComboBox();
        private readonly ComboBox _wallUpper = new ComboBox();
        private readonly ComboBox _floor = new ComboBox();
        private readonly ComboBox _ceiling = new ComboBox();
        private readonly NumericUpDown _zone = new NumericUpDown();
        private readonly Label _areas = new Label();
        private readonly TextBox _layers = new TextBox();

        private bool _loading;

        public FinishDesignForm(List<FinishDesignRow> rooms)
        {
            _rooms = rooms;

            Text = "BIM - Pardozlash";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1000, 700);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            BuildUi();
            FillList();

            if (_rooms.Count > 0)
            {
                _list.SelectedIndex = 0;
            }
        }

        /// <summary>Foydalanuvchi jadvalni yangilashni so'ragan bo'lsa true.</summary>
        public bool CreateSchedule { get; private set; }

        public IReadOnlyList<FinishDesignRow> Rooms => _rooms;

        // ------------------------------------------------------------------ ko'rinish

        private void BuildUi()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = Color.White,
            };

            Label title = new Label
            {
                Text = "Pardozlash",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 10),
            };

            Label subtitle = new Label
            {
                Text = "Chapdan xonani tanlang. Shablon tanlansa darhol qo'llanadi. Qatlamlar GOST tartibida.",
                ForeColor = Color.FromArgb(107, 119, 133),
                AutoSize = true,
                Location = new Point(18, 36),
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

            Panel left = new Panel
            {
                Dock = DockStyle.Left,
                Width = 340,
                BackColor = Color.FromArgb(248, 249, 250),
                Padding = new Padding(12),
            };

            Label roomsCaption = new Label
            {
                Text = "Xonalar",
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            _filter.Dock = DockStyle.Top;
            _filter.BorderStyle = BorderStyle.FixedSingle;
            _filter.Margin = new Padding(0, 0, 0, 6);
            _filter.TextChanged += (sender, args) => FillList(Current);

            Panel gap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 6,
            };

            _list.Dock = DockStyle.Fill;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.IntegralHeight = false;
            _list.Font = new Font("Consolas", 10F);
            _list.ItemHeight = 20;
            _list.SelectedIndexChanged += (sender, args) => SelectRoom();

            left.Controls.Add(_list);
            left.Controls.Add(gap);
            left.Controls.Add(_filter);
            left.Controls.Add(roomsCaption);

            Panel right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true,
            };

            _roomTitle.Location = new Point(16, 8);
            _roomTitle.AutoSize = true;
            _roomTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            _roomTitle.ForeColor = Color.FromArgb(31, 41, 51);

            _roomInfo.Location = new Point(18, 34);
            _roomInfo.AutoSize = true;
            _roomInfo.ForeColor = Color.FromArgb(107, 119, 133);

            GroupBox template = new GroupBox
            {
                Text = "Xona turi (shablon)",
                Location = new Point(16, 56),
                Size = new Size(620, 56),
            };

            _preset.Location = new Point(12, 21);
            _preset.Width = 280;
            _preset.DropDownStyle = ComboBoxStyle.DropDownList;
            _preset.Items.AddRange(FinishCatalog.Presets);
            _preset.SelectedIndexChanged += (sender, args) => ApplyPreset();
            template.Controls.Add(_preset);

            template.Controls.Add(new Label
            {
                Text = "tanlansa darhol qo'llanadi",
                Location = new Point(302, 24),
                AutoSize = true,
                ForeColor = Color.FromArgb(107, 119, 133),
            });

            GroupBox walls = new GroupBox
            {
                Text = "Devor",
                Location = new Point(16, 118),
                Size = new Size(620, 156),
            };

            walls.Controls.Add(Caption("Pastki zona materiali", 12, 28));
            _wallBottom.Location = new Point(210, 24);
            _wallBottom.Width = 380;
            _wallBottom.DropDownStyle = ComboBoxStyle.DropDownList;
            _wallBottom.Items.AddRange(FinishCatalog.Names(FinishCatalog.Walls));
            _wallBottom.SelectedIndexChanged += (sender, args) => Changed();
            walls.Controls.Add(_wallBottom);

            walls.Controls.Add(Caption("Pastki zona balandligi, m", 12, 62));
            _zone.Location = new Point(210, 58);
            _zone.Width = 90;
            _zone.Minimum = 0;
            _zone.Maximum = 10;
            _zone.DecimalPlaces = 2;
            _zone.Increment = 0.1M;
            _zone.ValueChanged += (sender, args) => Changed();
            walls.Controls.Add(_zone);

            Button full = new Button
            {
                Text = "Butun devor",
                Location = new Point(310, 57),
                Size = new Size(120, 26),
            };
            full.Click += (sender, args) => FullWall();
            walls.Controls.Add(full);

            walls.Controls.Add(Caption("Yuqori zona materiali", 12, 96));
            _wallUpper.Location = new Point(210, 92);
            _wallUpper.Width = 380;
            _wallUpper.DropDownStyle = ComboBoxStyle.DropDownList;
            _wallUpper.Items.AddRange(FinishCatalog.Names(FinishCatalog.Walls));
            _wallUpper.SelectedIndexChanged += (sender, args) => Changed();
            walls.Controls.Add(_wallUpper);

            _areas.Location = new Point(12, 124);
            _areas.AutoSize = true;
            _areas.MaximumSize = new Size(596, 0);
            _areas.ForeColor = Color.FromArgb(107, 119, 133);
            walls.Controls.Add(_areas);

            GroupBox floorCeiling = new GroupBox
            {
                Text = "Pol va shift",
                Location = new Point(16, 282),
                Size = new Size(620, 104),
            };

            floorCeiling.Controls.Add(Caption("Pol", 12, 28));
            _floor.Location = new Point(210, 24);
            _floor.Width = 380;
            _floor.DropDownStyle = ComboBoxStyle.DropDownList;
            _floor.Items.AddRange(FinishCatalog.Names(FinishCatalog.Floors));
            _floor.SelectedIndexChanged += (sender, args) => Changed();
            floorCeiling.Controls.Add(_floor);

            floorCeiling.Controls.Add(Caption("Shift", 12, 62));
            _ceiling.Location = new Point(210, 58);
            _ceiling.Width = 380;
            _ceiling.DropDownStyle = ComboBoxStyle.DropDownList;
            _ceiling.Items.AddRange(FinishCatalog.Names(FinishCatalog.Ceilings));
            _ceiling.SelectedIndexChanged += (sender, args) => Changed();
            floorCeiling.Controls.Add(_ceiling);

            Label layersCaption = new Label
            {
                Text = "Qatlamlar (GOST bo'yicha, pastdan yuqoriga): qalinlik - sarf - me'yor",
                Location = new Point(18, 394),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            _layers.Location = new Point(16, 416);
            _layers.Size = new Size(620, 158);
            _layers.Multiline = true;
            _layers.ReadOnly = true;
            _layers.ScrollBars = ScrollBars.Vertical;
            _layers.BackColor = Color.FromArgb(248, 249, 250);
            _layers.Font = new Font("Consolas", 9F);
            _layers.BorderStyle = BorderStyle.FixedSingle;

            right.Controls.Add(_roomTitle);
            right.Controls.Add(_roomInfo);
            right.Controls.Add(template);
            right.Controls.Add(walls);
            right.Controls.Add(floorCeiling);
            right.Controls.Add(layersCaption);
            right.Controls.Add(_layers);

            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(245, 245, 245),
            };

            Button save = new Button
            {
                Text = "Saqlash",
                Location = new Point(16, 15),
                Size = new Size(110, 30),
            };
            save.Click += (sender, args) => SaveRoom();

            Button all = new Button
            {
                Text = "Barchaga",
                Location = new Point(134, 15),
                Size = new Size(110, 30),
            };
            all.Click += (sender, args) => ApplyToAll();

            Button custom = new Button
            {
                Text = "Sastav qo'lda",
                Location = new Point(252, 15),
                Size = new Size(140, 30),
            };
            custom.Click += (sender, args) => OpenCustom();

            Button csv = new Button
            {
                Text = "Spetsifikatsiya (CSV)",
                Location = new Point(400, 15),
                Size = new Size(160, 30),
            };
            csv.Click += (sender, args) => ExportCsv();

            Button table = new Button
            {
                Text = "Jadvalni yangilash",
                Location = new Point(568, 15),
                Size = new Size(170, 30),
                BackColor = Color.FromArgb(46, 111, 183),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
            };
            table.FlatAppearance.BorderSize = 0;
            table.Click += (sender, args) =>
            {
                Changed();
                CreateSchedule = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            Button close = new Button
            {
                Text = "Yopish",
                Size = new Size(110, 30),
                Location = new Point(ClientSize.Width - 126, 15),
            };
            close.Click += (sender, args) => Close();

            bottom.Controls.Add(save);
            bottom.Controls.Add(all);
            bottom.Controls.Add(custom);
            bottom.Controls.Add(csv);
            bottom.Controls.Add(table);
            bottom.Controls.Add(close);

            // Oyna o'lchami o'zgarganda tugma o'ng chetda qoladi.
            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(620, bottom.Width - close.Width - 14);
                close.BringToFront();
            };
            close.BringToFront();

            AcceptButton = table;
            CancelButton = close;

            Controls.Add(right);
            Controls.Add(left);
            Controls.Add(bottom);
            Controls.Add(header);
        }

        /// <summary>Qo'lda sastav kiritish oynasi: devor, pol, shift uchun.</summary>
        private void OpenCustom()
        {
            Changed();

            using (FinishCustomForm dialog = new FinishCustomForm())
            {
                dialog.ShowDialog(this);
            }

            FinishCatalog.ReloadCustom();
            ReloadNames();
            SelectRoom();
        }

        /// <summary>Ro'yxatlarga qo'lda kiritilgan sastavlarni qo'shadi.</summary>
        private void ReloadNames()
        {
            _loading = true;

            string[] walls = FinishCatalog.Names(FinishCatalog.Walls);
            _wallBottom.Items.Clear();
            _wallBottom.Items.AddRange(walls);
            _wallUpper.Items.Clear();
            _wallUpper.Items.AddRange(walls);

            _floor.Items.Clear();
            _floor.Items.AddRange(FinishCatalog.Names(FinishCatalog.Floors));

            _ceiling.Items.Clear();
            _ceiling.Items.AddRange(FinishCatalog.Names(FinishCatalog.Ceilings));

            _loading = false;
        }

        private static Label Caption(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y + 3),
                AutoSize = true,
            };
        }

        // ------------------------------------------------------------------ ma'lumot

        private void FillList(FinishDesignRow? keep = null)
        {
            _loading = true;

            _list.BeginUpdate();
            _list.Items.Clear();

            string search = _filter.Text.Trim().ToLowerInvariant();

            foreach (FinishDesignRow row in _rooms)
            {
                if (search.Length > 0 &&
                    !(row.Number + " " + row.Name).ToLowerInvariant().Contains(search))
                {
                    continue;
                }

                _list.Items.Add(row);
            }

            _list.EndUpdate();
            _loading = false;

            if (_list.Items.Count == 0)
            {
                _roomTitle.Text = string.Empty;
                _roomInfo.Text = "Bu filtrga mos xona yo'q.";
                return;
            }

            int index = keep is null ? 0 : _list.Items.IndexOf(keep);
            _list.SelectedIndex = index < 0 ? 0 : index;
        }

        private FinishDesignRow? Current => _list.SelectedItem as FinishDesignRow;

        /// <summary>Ro'yxatdan boshqa xona tanlananda: tanlangan xona qiymatlari ko'rsatiladi.</summary>
        private void SelectRoom()
        {
            if (_loading)
            {
                return;
            }

            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            _loading = true;

            _roomTitle.Text = row.Number + "  " + row.Name;
            _roomInfo.Text = (row.Level.Length > 0 ? row.Level + " • " : string.Empty) +
                             "Devor yuzasi " + M(row.WallArea) + " m² • pol " + M(row.FloorArea) +
                             " m² • shift " + M(row.CeilingArea) + " m² • balandlik " +
                             M(row.Height) + " m" + (row.ThresholdArea > 0.005
                                 ? " • eshik osti " + M(row.ThresholdArea) + " m²"
                                 : string.Empty);

            _wallBottom.SelectedItem = CatalogName(FinishCatalog.Walls, row.WallBottom);
            _wallUpper.SelectedItem = CatalogName(FinishCatalog.Walls, row.WallUpper);
            _floor.SelectedItem = CatalogName(FinishCatalog.Floors, row.Floor);
            _ceiling.SelectedItem = CatalogName(FinishCatalog.Ceilings, row.Ceiling);

            FinishCatalog.Preset? preset = row.PresetName.Length > 0
                ? FinishCatalog.PresetByName(row.PresetName)
                : FinishCatalog.Detect(row.Name);

            _preset.SelectedItem = preset;

            decimal zone = (decimal)Math.Round(row.ZoneHeight, 2);
            _zone.Value = Math.Min(_zone.Maximum, Math.Max(_zone.Minimum, zone));

            _loading = false;

            ShowLayers();
        }

        private static string CatalogName(FinishCatalog.Finish[] list, string name)
        {
            foreach (FinishCatalog.Finish item in list)
            {
                if (item.Name == name)
                {
                    return item.Name;
                }
            }

            return list.Length > 0 ? list[0].Name : string.Empty;
        }

        /// <summary>Katakdagi qiymatlarni xona yozuviga ko'chiradi.</summary>
        private void Changed()
        {
            if (_loading)
            {
                return;
            }

            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            row.WallBottom = (string?)_wallBottom.SelectedItem ?? row.WallBottom;
            row.WallUpper = (string?)_wallUpper.SelectedItem ?? row.WallUpper;
            row.Floor = (string?)_floor.SelectedItem ?? row.Floor;
            row.Ceiling = (string?)_ceiling.SelectedItem ?? row.Ceiling;
            row.ZoneHeight = (double)_zone.Value;

            if (_preset.SelectedItem is FinishCatalog.Preset preset)
            {
                row.PresetName = preset.Name;
            }

            row.Done = true;

            ShowLayers();
            RefreshItem(row);
        }

        private void RefreshItem(FinishDesignRow row)
        {
            int index = _list.SelectedIndex;
            if (index < 0)
            {
                return;
            }

            _loading = true;
            _list.Items[index] = row;
            _list.SelectedIndex = index;
            _loading = false;

            ShowLayers();
        }

        /// <summary>Tanlangan shablonni xonaga qo'llaydi.</summary>
        private void ApplyPreset()
        {
            if (_loading || _preset.SelectedItem is not FinishCatalog.Preset preset)
            {
                return;
            }

            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            _loading = true;

            _wallBottom.SelectedItem = CatalogName(FinishCatalog.Walls, preset.WallBottom);
            _wallUpper.SelectedItem = CatalogName(FinishCatalog.Walls, preset.WallUpper);
            _floor.SelectedItem = CatalogName(FinishCatalog.Floors, preset.Floor);
            _ceiling.SelectedItem = CatalogName(FinishCatalog.Ceilings, preset.Ceiling);
            _zone.Value = Math.Min(_zone.Maximum, Math.Max(_zone.Minimum, (decimal)preset.Zone));

            _loading = false;

            row.PresetName = preset.Name;
            Changed();
        }

        private void FullWall()
        {
            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            _zone.Value = Math.Min(_zone.Maximum, (decimal)Math.Round(Math.Max(0, row.Height), 2));
            Changed();
        }

        private void SaveRoom()
        {
            Changed();
        }

        /// <summary>Tanlangan xona sozlamasini ro'yxatdagi hamma xonaga ko'chiradi.</summary>
        private void ApplyToAll()
        {
            FinishDesignRow? source = Current;
            if (source is null)
            {
                return;
            }

            Changed();

            foreach (FinishDesignRow row in _rooms)
            {
                row.WallBottom = source.WallBottom;
                row.WallUpper = source.WallUpper;
                row.ZoneHeight = source.ZoneHeight;
                row.Floor = source.Floor;
                row.Ceiling = source.Ceiling;
                row.PresetName = source.PresetName;
                row.Done = true;
            }

            FillList(source);
        }

        /// <summary>Pardozlash spetsifikatsiyasini CSV faylga yozadi.</summary>
        private void ExportCsv()
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Pardozlash spetsifikatsiyasi",
                Filter = "CSV fayl (*.csv)|*.csv",
                FileName = "Pardozlash.csv",
            };

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("Xona raqami;Xona nomi;Qavat;Devor (pastki);Zona, m;Devor (yuqori);" +
                            "Devor yuzasi, m2;Devor qatlami, mm;Pol;Pol yuzasi, m2;Eshik osti, m2;" +
                            "Pol qatlami, mm;Shift;Shift yuzasi, m2;Shift qatlami, mm");

            foreach (FinishDesignRow row in _rooms)
            {
                FinishCatalog.Finish? wallBottom = FinishCatalog.Find(FinishCatalog.Walls, row.WallBottom);
                FinishCatalog.Finish? wallUpper = FinishCatalog.Find(FinishCatalog.Walls, row.WallUpper);
                FinishCatalog.Finish? floor = FinishCatalog.Find(FinishCatalog.Floors, row.Floor);
                FinishCatalog.Finish? ceiling = FinishCatalog.Find(FinishCatalog.Ceilings, row.Ceiling);

                text.AppendLine(string.Join(";", new[]
                {
                    Csv(row.Number),
                    Csv(row.Name),
                    Csv(row.Level),
                    Csv(row.WallBottom),
                    Csv(row.ZoneHeight.ToString("0.##", CultureInfo.CurrentCulture)),
                    Csv(row.ZoneHeight > 0 ? row.WallUpper : string.Empty),
                    Csv(row.WallArea.ToString("0.##", CultureInfo.CurrentCulture)),
                    Csv(Thickness(wallBottom, wallUpper, row)),
                    Csv(row.Floor),
                    Csv(row.FloorArea.ToString("0.##", CultureInfo.CurrentCulture)),
                    Csv(row.ThresholdArea.ToString("0.##", CultureInfo.CurrentCulture)),
                    Csv(floor?.Thickness.ToString("0.#", CultureInfo.CurrentCulture) ?? string.Empty),
                    Csv(row.Ceiling),
                    Csv(row.CeilingArea.ToString("0.##", CultureInfo.CurrentCulture)),
                    Csv(ceiling?.Thickness.ToString("0.#", CultureInfo.CurrentCulture) ?? string.Empty),
                }));
            }

            try
            {
                File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
                MessageBox.Show("Spetsifikatsiya yozildi:\n" + dialog.FileName, "BIM - Pardozlash",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fayl yozilmadi: " + ex.Message, "BIM - Pardozlash",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string Thickness(FinishCatalog.Finish? bottom, FinishCatalog.Finish? upper, FinishDesignRow row)
        {
            string text = bottom?.Thickness.ToString("0.#", CultureInfo.CurrentCulture) ?? string.Empty;

            if (upper is not null && row.ZoneHeight > 0 && row.ZoneHeight < Math.Max(0.1, row.Height) &&
                upper.Name != bottom?.Name)
            {
                text += " / " + upper.Thickness.ToString("0.#", CultureInfo.CurrentCulture);
            }

            return text;
        }

        private static string Csv(string text)
        {
            return (text ?? string.Empty).Replace(';', ',').Replace("\r", " ").Replace("\n", " ");
        }

        private void ShowLayers()
        {
            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            double zone = row.ZoneHeight;
            double height = Math.Max(0.1, row.Height);
            bool whole = zone <= 0 || zone >= height;

            FinishCatalog.Finish? bottom = FinishCatalog.Find(FinishCatalog.Walls, row.WallBottom);
            FinishCatalog.Finish? upper = FinishCatalog.Find(FinishCatalog.Walls, row.WallUpper);
            FinishCatalog.Finish? floor = FinishCatalog.Find(FinishCatalog.Floors, row.Floor);
            FinishCatalog.Finish? ceiling = FinishCatalog.Find(FinishCatalog.Ceilings, row.Ceiling);

            _areas.Text = whole
                ? "Butun devor: " + M(row.WallArea) + " m²"
                : "Pastki zona: " + M(row.LowerArea) + " m² (0 - " + M(zone) + " m) • Yuqori zona: " +
                  M(row.UpperArea) + " m² (" + M(zone) + " - " + M(height) + " m)";

            StringBuilder text = new StringBuilder();

            text.AppendLine("DEVOR - pastki zona: " + row.WallBottom +
                            (zone > 0 ? " (0 - " + M(zone) + " m)" : string.Empty));
            text.AppendLine(FinishCatalog.LayersText(bottom));
            text.AppendLine("   " + FinishCatalog.TotalText(bottom) + " • " +
                            FinishCatalog.QuantityText(bottom, row.LowerArea));
            text.AppendLine();

            if (!whole && upper is not null)
            {
                text.AppendLine("DEVOR - yuqori zona: " + row.WallUpper + " (" + M(zone) + " - " + M(height) + " m)");
                text.AppendLine(FinishCatalog.LayersText(upper));
                text.AppendLine("   " + FinishCatalog.TotalText(upper) + " • " +
                                FinishCatalog.QuantityText(upper, row.UpperArea));
                text.AppendLine();
            }

            text.AppendLine("POL: " + row.Floor);
            text.AppendLine(FinishCatalog.LayersText(floor));
            text.AppendLine("   " + FinishCatalog.TotalText(floor) + " • " +
                            FinishCatalog.QuantityText(floor, row.FloorArea));
            text.AppendLine();

            text.AppendLine("SHIFT: " + row.Ceiling);
            text.AppendLine(FinishCatalog.LayersText(ceiling));
            text.AppendLine("   " + FinishCatalog.TotalText(ceiling) + " • " +
                            FinishCatalog.QuantityText(ceiling, row.CeilingArea));

            foreach (string warning in Warnings(row, bottom, upper, floor))
            {
                text.AppendLine();
                text.AppendLine("DIQQAT: " + warning);
            }

            _layers.Text = text.ToString();
            _layers.SelectionStart = 0;
            _layers.SelectionLength = 0;
            _layers.ScrollToCaret();
        }

        /// <summary>Me'yor bo'yicha tekshiruv: ho'l xona, zona balandligi, qatlam mosligi.</summary>
        private static List<string> Warnings(FinishDesignRow row, FinishCatalog.Finish? bottom,
            FinishCatalog.Finish? upper, FinishCatalog.Finish? floor)
        {
            List<string> list = new List<string>();
            double height = Math.Max(0.1, row.Height);

            if (WetRoom(row))
            {
                if (bottom is not null && !bottom.Wet)
                {
                    list.Add("ho'l xona uchun pastki zonada keramik plitka yoki keramogranit kerak (GOST R 72260-2025).");
                }

                if (floor is not null && !floor.Wet)
                {
                    list.Add("ho'l xona polida keramik plitka yoki keramogranit kerak.");
                }
            }

            if (row.ZoneHeight > height)
            {
                list.Add("zona balandligi " + M(row.ZoneHeight) + " m, xona balandligi " + M(height) +
                         " m. Zona xona balandligidan katta bo'lmasin.");
            }

            if (row.ZoneHeight > 0 && row.ZoneHeight < 0.3)
            {
                list.Add("pastki zona 0.3 m dan past. Plitka kam chiqadi.");
            }

            if (row.ZoneHeight > 0 && row.ZoneHeight < height && upper is not null &&
                bottom is not null && upper.Name == bottom.Name)
            {
                list.Add("ikki zonada bir xil material. Zona balandligini 0 qiling yoki materialni o'zgartiring.");
            }

            return list;
        }

        /// <summary>Ho'l xona: sanuzel, vanna, hojatxona, dush.</summary>
        private static bool WetRoom(FinishDesignRow row)
        {
            string text = (row.Name + " " + row.PresetName).ToLowerInvariant();

            string[] keys = { "sanuzel", "vann", "hojat", "dush", "tuvalet", "санузел", "ванн", "туалет", "душ" };

            foreach (string key in keys)
            {
                if (text.Contains(key, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string M(double value)
        {
            return value.ToString("0.##", CultureInfo.CurrentCulture);
        }
    }
}
