using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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

        /// <summary>Foydalanuvchi bu xonani o'zgartirganmi.</summary>
        public bool Done { get; set; }
    }

    /// <summary>
    /// Pardozlash oynasi: chapda barcha xonalar ro'yxati, o'ngda tanlangan xonaning sozlamalari.
    /// Devor ikki zonaga bo'linadi (masalan sanuzelda 1.5 m plitka, tepasi emulsiya).
    /// Qatlamlar GOST tartibida ko'rsatiladi.
    /// </summary>
    public class FinishDesignForm : Form
    {
        private readonly List<FinishDesignRow> _rooms;

        private readonly ListBox _list = new ListBox();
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
            ClientSize = new Size(1000, 690);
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
                Text = "Chapdan xonani tanlang, o'ngda pardozni sozlang. Qatlamlar GOST tartibida.",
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
                Width = 320,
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

            _list.Dock = DockStyle.Fill;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.IntegralHeight = false;
            _list.Font = new Font("Consolas", 10F);
            _list.ItemHeight = 20;
            _list.SelectedIndexChanged += (sender, args) => SelectRoom();

            left.Controls.Add(_list);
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

            GroupBox walls = new GroupBox
            {
                Text = "Devor",
                Location = new Point(16, 60),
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

            _areas.Location = new Point(12, 126);
            _areas.AutoSize = true;
            _areas.ForeColor = Color.FromArgb(107, 119, 133);
            walls.Controls.Add(_areas);

            GroupBox floorCeiling = new GroupBox
            {
                Text = "Pol va shift",
                Location = new Point(16, 228),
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
                Text = "Qatlamlar (GOST bo'yicha, pastdan yuqoriga):",
                Location = new Point(18, 344),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            _layers.Location = new Point(16, 368);
            _layers.Size = new Size(620, 200);
            _layers.Multiline = true;
            _layers.ReadOnly = true;
            _layers.ScrollBars = ScrollBars.Vertical;
            _layers.BackColor = Color.FromArgb(248, 249, 250);
            _layers.Font = new Font("Consolas", 9F);
            _layers.BorderStyle = BorderStyle.FixedSingle;

            right.Controls.Add(_roomTitle);
            right.Controls.Add(_roomInfo);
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
                Size = new Size(130, 30),
            };
            save.Click += (sender, args) => SaveRoom();

            Button table = new Button
            {
                Text = "Jadvalni yangilash",
                Location = new Point(154, 15),
                Size = new Size(180, 30),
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
            bottom.Controls.Add(table);
            bottom.Controls.Add(close);

            // Oyna o'lchami o'zgarganda tugma o'ng chetda qoladi.
            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(340, bottom.Width - close.Width - 14);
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

        private void FillList()
        {
            _loading = true;
            _list.Items.Clear();

            foreach (FinishDesignRow row in _rooms)
            {
                _list.Items.Add(Label(row));
            }

            _loading = false;
        }

        private static string Label(FinishDesignRow row)
        {
            string number = (string.IsNullOrEmpty(row.Number) ? "-" : row.Number).PadRight(4);
            string name = row.Name.Length > 18 ? row.Name.Substring(0, 18) : row.Name;

            return (row.Done ? "* " : "  ") + number + " " + name.PadRight(19) + row.Floor;
        }

        private FinishDesignRow? Current => _list.SelectedIndex >= 0 && _list.SelectedIndex < _rooms.Count
            ? _rooms[_list.SelectedIndex]
            : null;

        /// <summary>Ro'yxatdan boshqa xona tanlananda: eski xona qiymati saqlanadi.</summary>
        private void SelectRoom()
        {
            if (_loading)
            {
                return;
            }

            _loading = true;

            FinishDesignRow? row = Current;
            if (row is null)
            {
                _loading = false;
                return;
            }

            _roomTitle.Text = row.Number + "  " + row.Name;
            _roomInfo.Text = (row.Level.Length > 0 ? row.Level + " • " : string.Empty) +
                             "Devor yuzasi " + M(row.WallArea) + " m² • balandlik " + M(row.Height) + " m";

            _wallBottom.SelectedItem = CatalogName(FinishCatalog.Walls, row.WallBottom);
            _wallUpper.SelectedItem = CatalogName(FinishCatalog.Walls, row.WallUpper);
            _floor.SelectedItem = CatalogName(FinishCatalog.Floors, row.Floor);
            _ceiling.SelectedItem = CatalogName(FinishCatalog.Ceilings, row.Ceiling);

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
            row.Done = true;

            ShowLayers();

            _loading = true;
            int index = _list.SelectedIndex;
            _list.Items[index] = Label(row);
            _list.SelectedIndex = index;
            _loading = false;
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

        private void ShowLayers()
        {
            FinishDesignRow? row = Current;
            if (row is null)
            {
                return;
            }

            double zone = row.ZoneHeight;
            double height = Math.Max(0.1, row.Height);
            double lower = zone <= 0 || zone >= height ? row.WallArea : row.WallArea * (zone / height);
            double upper = Math.Max(0, row.WallArea - lower);

            _areas.Text = zone <= 0 || zone >= height
                ? "Butun devor: " + M(row.WallArea) + " m²"
                : "Pastki zona: " + M(lower) + " m² (0 - " + M(zone) + " m) • Yuqori zona: " + M(upper) +
                  " m² (" + M(zone) + " - " + M(height) + " m)";

            _layers.Text =
                "DEVOR - pastki zona: " + row.WallBottom + (row.ZoneHeight > 0 ? " (0 - " + M(row.ZoneHeight) + " m)" : string.Empty) + "\r\n" +
                FinishCatalog.LayersText(FinishCatalog.Find(FinishCatalog.Walls, row.WallBottom)) + "\r\n\r\n" +
                (row.ZoneHeight > 0 && row.ZoneHeight < height
                    ? "DEVOR - yuqori zona: " + row.WallUpper + " (" + M(row.ZoneHeight) + " - " + M(height) + " m)\r\n" +
                      FinishCatalog.LayersText(FinishCatalog.Find(FinishCatalog.Walls, row.WallUpper)) + "\r\n\r\n"
                    : string.Empty) +
                "POL: " + row.Floor + "\r\n" +
                FinishCatalog.LayersText(FinishCatalog.Find(FinishCatalog.Floors, row.Floor)) + "\r\n\r\n" +
                "SHIFT: " + row.Ceiling + "\r\n" +
                FinishCatalog.LayersText(FinishCatalog.Find(FinishCatalog.Ceilings, row.Ceiling));

            _layers.SelectionStart = 0;
            _layers.SelectionLength = 0;
            _layers.ScrollToCaret();
        }

        private static string M(double value)
        {
            return value.ToString("0.##", CultureInfo.CurrentCulture);
        }
    }
}
