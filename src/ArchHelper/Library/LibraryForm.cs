using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ExternalEvent = Autodesk.Revit.UI.ExternalEvent;
using UIApplication = Autodesk.Revit.UI.UIApplication;

namespace ArchHelper.Library
{
    /// <summary>
    /// Kutubxona oynasi: papkadagi .rfa oilalarni katta rasmi bilan ko'rsatadi.
    /// Ikki marta bosish — loyihaga yuklaydi.
    /// </summary>
    internal sealed class LibraryForm : Form
    {
        private const int ImageSize = 220;
        private const int TileWidth = 240;
        private const int TileHeight = 296;
        private const int MaxTiles = 250;
        private const string AllSections = "Hammasi";
        private const string NoSection = "(asosiy papka)";

        private readonly LibraryRequestHandler _handler;
        private readonly ExternalEvent _externalEvent;
        private readonly Font _nameFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        private readonly Font _sectionFont = new Font("Segoe UI", 7.5F, FontStyle.Regular);

        private readonly TextBox _folderBox = new TextBox();
        private readonly ComboBox _sectionBox = new ComboBox();
        private readonly TextBox _searchBox = new TextBox();
        private readonly Label _countLabel = new Label();
        private readonly Label _statusLabel = new Label();
        private readonly FlowLayoutPanel _tiles = new FlowLayoutPanel();
        private readonly Button _loadButton = new Button();
        private readonly Button _placeButton = new Button();

        private readonly List<LibraryItem> _all = new List<LibraryItem>();
        private readonly List<Image> _images = new List<Image>();

        private LibraryItem? _selectedItem;
        private Panel? _selectedTile;
        private bool _placing;
        private bool _fillingSections;

        internal LibraryForm(UIApplication application, LibraryRequestHandler handler, ExternalEvent externalEvent)
        {
            _ = application;
            _handler = handler;
            _externalEvent = externalEvent;

            Text = "BIM - Kutubxona";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(880, 600);
            Size = new Size(1240, 840);
            BackColor = Color.FromArgb(250, 250, 250);
            KeyPreview = true;

            BuildUi();

            _folderBox.Text = LibrarySettings.DefaultFolder;
            Reload();
        }

        /// <summary>Oynani Revit darchasiga bog'lash uchun.</summary>
        public IWin32Window? OwnerWindow
        {
            get
            {
                try
                {
                    IntPtr handle = Process.GetCurrentProcess().MainWindowHandle;
                    return handle == IntPtr.Zero ? null : new RevitWindow(handle);
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>Handler dan natija matni.</summary>
        public void ReportResult(string text, bool isError)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => ReportResult(text, isError)));
                return;
            }

            _placing = false;
            SetStatus(text, isError);
            UpdateButtons();
        }

        /// <summary>Revit modelda joylashtirishni boshlaganda oynani yashiradi.</summary>
        public void BeforePlacement()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(BeforePlacement));
                return;
            }

            _placing = true;
            UpdateButtons();
            Hide();
        }

        /// <summary>Joylashtirish tugagach oynani qaytaradi.</summary>
        public void AfterPlacement()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(AfterPlacement));
                return;
            }

            _placing = false;
            IWin32Window? owner = OwnerWindow;
            if (owner is null)
            {
                Show();
            }
            else
            {
                Show(owner);
            }

            Activate();
            UpdateButtons();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Image image in _images)
                {
                    image.Dispose();
                }

                _images.Clear();
                _nameFont.Dispose();
                _sectionFont.Dispose();
            }

            base.Dispose(disposing);
        }

        // ---------------------------------------------------------------- UI

        private void BuildUi()
        {
            _tiles.Dock = DockStyle.Fill;
            _tiles.AutoScroll = true;
            _tiles.WrapContents = true;
            _tiles.FlowDirection = FlowDirection.LeftToRight;
            _tiles.BackColor = Color.FromArgb(250, 250, 250);
            _tiles.Padding = new Padding(6);

            Controls.Add(_tiles);
            Controls.Add(BuildFilterRow());
            Controls.Add(BuildFolderRow());
            Controls.Add(BuildBottomBar());

            KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Escape)
                {
                    Close();
                }
            };
        }

        private Control BuildFolderRow()
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(10, 8, 10, 2),
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label caption = new Label
            {
                Text = "Papka:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 10, 0),
                Font = _nameFont,
            };

            _folderBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _folderBox.Margin = new Padding(0, 4, 10, 0);
            _folderBox.ReadOnly = true;

            Button browse = new Button
            {
                Text = "Papka tanlash...",
                AutoSize = true,
                Margin = new Padding(0, 2, 8, 0),
            };
            browse.Click += (sender, args) => ChooseFolder();

            Button refresh = new Button
            {
                Text = "Yangilash",
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 0),
            };
            refresh.Click += (sender, args) =>
            {
                LibrarySettings.Save(_folderBox.Text.Trim());
                Reload();
            };

            row.Controls.Add(caption, 0, 0);
            row.Controls.Add(_folderBox, 1, 0);
            row.Controls.Add(browse, 2, 0);
            row.Controls.Add(refresh, 3, 0);
            return row;
        }

        private Control BuildFilterRow()
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(10, 4, 10, 6),
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label sectionCaption = new Label
            {
                Text = "Bo'lim:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 10, 0),
                Font = _nameFont,
            };

            _sectionBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _sectionBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _sectionBox.Margin = new Padding(0, 3, 16, 0);
            _sectionBox.SelectedIndexChanged += (sender, args) =>
            {
                if (!_fillingSections)
                {
                    ApplyFilter();
                }
            };

            Label searchCaption = new Label
            {
                Text = "Qidiruv:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 10, 0),
                Font = _nameFont,
            };

            _searchBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _searchBox.Margin = new Padding(0, 3, 16, 0);
            _searchBox.TextChanged += (sender, args) => ApplyFilter();

            _countLabel.AutoSize = true;
            _countLabel.Anchor = AnchorStyles.Right;
            _countLabel.Margin = new Padding(0, 8, 0, 0);
            _countLabel.ForeColor = Color.DimGray;

            row.Controls.Add(sectionCaption, 0, 0);
            row.Controls.Add(_sectionBox, 1, 0);
            row.Controls.Add(searchCaption, 2, 0);
            row.Controls.Add(_searchBox, 3, 0);
            row.Controls.Add(_countLabel, 4, 0);
            return row;
        }

        private Control BuildBottomBar()
        {
            TableLayoutPanel bar = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 62,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10, 8, 10, 10),
                BackColor = Color.FromArgb(245, 245, 245),
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _statusLabel.AutoEllipsis = true;
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.ForeColor = Color.DimGray;
            _statusLabel.Text = "Rasmni tanlang, keyin yuklang yoki joylashtiring. Ikki marta bosish - loyihaga yuklash.";

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0),
            };

            _loadButton.Text = "Loyihaga yuklash";
            _loadButton.AutoSize = true;
            _loadButton.Padding = new Padding(8, 2, 8, 2);
            _loadButton.Click += (sender, args) => RunJob(LibraryAction.Load);

            _placeButton.Text = "Modelda joylashtirish";
            _placeButton.AutoSize = true;
            _placeButton.Padding = new Padding(8, 2, 8, 2);
            _placeButton.Click += (sender, args) => RunJob(LibraryAction.Place);

            Button openFolder = new Button
            {
                Text = "Papkani ochish",
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
            };
            openFolder.Click += (sender, args) => OpenFolder();

            Button close = new Button
            {
                Text = "Yopish",
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
            };
            close.Click += (sender, args) => Close();

            buttons.Controls.Add(_loadButton);
            buttons.Controls.Add(_placeButton);
            buttons.Controls.Add(openFolder);
            buttons.Controls.Add(close);

            bar.Controls.Add(_statusLabel, 0, 0);
            bar.Controls.Add(buttons, 1, 0);

            UpdateButtons();
            return bar;
        }

        // ------------------------------------------------------------ ma'lumot

        private void ChooseFolder()
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "Revit oilalari (.rfa) papkasini tanlang",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false,
                SelectedPath = Directory.Exists(_folderBox.Text) ? _folderBox.Text : LibrarySettings.DefaultFolder,
            };

            if (dialog.ShowDialog(this) == DialogResult.OK && Directory.Exists(dialog.SelectedPath))
            {
                _folderBox.Text = dialog.SelectedPath;
                LibrarySettings.Save(dialog.SelectedPath);
                Reload();
            }
        }

        private void OpenFolder()
        {
            try
            {
                string folder = _folderBox.Text.Trim();
                if (!Directory.Exists(folder))
                {
                    SetStatus("Papka topilmadi: " + folder, true);
                    return;
                }

                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"")
                {
                    UseShellExecute = true,
                });
            }
            catch (Exception ex)
            {
                SetStatus("Papka ochilmadi: " + ex.Message, true);
            }
        }

        private void Reload()
        {
            string folder = _folderBox.Text.Trim();
            _all.Clear();
            _selectedItem = null;
            _selectedTile = null;

            if (!Directory.Exists(folder))
            {
                SetStatus("Papka topilmadi: " + folder, true);
                FillSections();
                return;
            }

            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;

            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*.rfa", SearchOption.AllDirectories))
                {
                    _all.Add(new LibraryItem(
                        Path.GetFileNameWithoutExtension(file),
                        file,
                        GetSection(folder, file)));
                }
            }
            catch (Exception ex)
            {
                SetStatus("Papka o'qilmadi: " + ex.Message, true);
            }
            finally
            {
                Cursor = previous;
            }

            _all.Sort((left, right) => string.Compare(
                left.Name,
                right.Name,
                StringComparison.CurrentCultureIgnoreCase));

            FillSections();

            SetStatus(_all.Count + " ta oila topildi: " + folder, false);
        }

        private static string GetSection(string rootFolder, string file)
        {
            try
            {
                string? directory = Path.GetDirectoryName(file);
                if (directory is null)
                {
                    return NoSection;
                }

                string relative = Path.GetRelativePath(rootFolder, directory);
                return relative == "." ? NoSection : relative;
            }
            catch (Exception)
            {
                return NoSection;
            }
        }

        private void FillSections()
        {
            _fillingSections = true;

            try
            {
                string? previous = _sectionBox.SelectedItem as string;

                List<string> sections = _all
                    .Select(item => item.Section)
                    .Distinct(StringComparer.CurrentCultureIgnoreCase)
                    .OrderBy(section => section, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                _sectionBox.Items.Clear();
                _sectionBox.Items.Add(AllSections);
                foreach (string section in sections)
                {
                    _sectionBox.Items.Add(section);
                }

                int index = previous is null ? 0 : _sectionBox.Items.IndexOf(previous);
                _sectionBox.SelectedIndex = index < 0 ? 0 : index;
            }
            finally
            {
                _fillingSections = false;
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string section = _sectionBox.SelectedItem as string ?? AllSections;
            string search = _searchBox.Text.Trim();

            List<LibraryItem> filtered = _all
                .Where(item => section == AllSections ||
                               string.Equals(item.Section, section, StringComparison.CurrentCultureIgnoreCase))
                .Where(item => search.Length == 0 ||
                               item.Name.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0)
                .ToList();

            ShowTiles(filtered);

            _countLabel.Text = filtered.Count + " / " + _all.Count + " ta";

            if (filtered.Count > MaxTiles)
            {
                SetStatus(
                    "Birinchi " + MaxTiles + " ta ko'rsatildi. Qidiruv yoki bo'lim bilan toraytiring.",
                    false);
            }
        }

        private void ShowTiles(List<LibraryItem> items)
        {
            _tiles.SuspendLayout();

            try
            {
                foreach (Control control in _tiles.Controls.Cast<Control>().ToArray())
                {
                    control.Dispose();
                }

                _tiles.Controls.Clear();

                foreach (Image image in _images)
                {
                    image.Dispose();
                }

                _images.Clear();

                _selectedItem = null;
                _selectedTile = null;
                UpdateButtons();

                foreach (LibraryItem item in items.Take(MaxTiles))
                {
                    _tiles.Controls.Add(CreateTile(item));
                }
            }
            finally
            {
                _tiles.ResumeLayout();
            }
        }

        private Control CreateTile(LibraryItem item)
        {
            Panel tile = new Panel
            {
                Width = TileWidth,
                Height = TileHeight,
                Margin = new Padding(7),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand,
            };

            PictureBox picture = new PictureBox
            {
                Left = 8,
                Top = 8,
                Width = ImageSize,
                Height = ImageSize,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(246, 246, 246),
                Cursor = Cursors.Hand,
            };

            Image image = FamilyThumbnail.Load(item.Path, ImageSize);
            _images.Add(image);
            picture.Image = image;

            Label name = new Label
            {
                Left = 8,
                Top = ImageSize + 14,
                Width = ImageSize,
                Height = 36,
                Text = item.Name,
                TextAlign = ContentAlignment.TopCenter,
                AutoEllipsis = true,
                Font = _nameFont,
                Cursor = Cursors.Hand,
            };

            Label section = new Label
            {
                Left = 8,
                Top = ImageSize + 52,
                Width = ImageSize,
                Height = 18,
                Text = item.Section,
                TextAlign = ContentAlignment.TopCenter,
                AutoEllipsis = true,
                Font = _sectionFont,
                ForeColor = Color.DimGray,
                Cursor = Cursors.Hand,
            };

            tile.Controls.Add(picture);
            tile.Controls.Add(name);
            tile.Controls.Add(section);

            EventHandler select = (sender, args) => SelectTile(item, tile);
            EventHandler load = (sender, args) =>
            {
                SelectTile(item, tile);
                RunJob(LibraryAction.Load);
            };

            foreach (Control control in new Control[] { tile, picture, name, section })
            {
                control.Click += select;
                control.DoubleClick += load;
            }

            return tile;
        }

        private void SelectTile(LibraryItem item, Panel tile)
        {
            if (_selectedTile is not null && !_selectedTile.IsDisposed)
            {
                _selectedTile.BackColor = Color.White;
            }

            _selectedItem = item;
            _selectedTile = tile;
            tile.BackColor = Color.FromArgb(218, 236, 255);

            UpdateButtons();
            SetStatus(item.Name + "   |   " + item.Path, false);
        }

        private void UpdateButtons()
        {
            bool enabled = _selectedItem is not null && !_placing;
            _loadButton.Enabled = enabled;
            _placeButton.Enabled = enabled;
        }

        private void RunJob(LibraryAction action)
        {
            if (_placing || _selectedItem is null)
            {
                return;
            }

            _placing = true;
            UpdateButtons();
            SetStatus(
                (action == LibraryAction.Place ? "Joylashtirish: " : "Loyihaga yuklash: ") + _selectedItem.Name,
                false);

            _handler.Queue(new LibraryJob { Path = _selectedItem.Path, Action = action });
            _externalEvent.Raise();

            // Handler ishni boshladi. Yuklashda oyna ochiq qoladi, joylashtirishda yashiriladi.
            if (action == LibraryAction.Load)
            {
                _placing = false;
                UpdateButtons();
            }
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isError ? Color.Firebrick : Color.DimGray;
        }

        /// <summary>Revit darchasini oynaga ega qilib berish uchun oddiy qobiq.</summary>
        private sealed class RevitWindow : IWin32Window
        {
            public RevitWindow(IntPtr handle)
            {
                Handle = handle;
            }

            public IntPtr Handle { get; }
        }
    }
}
