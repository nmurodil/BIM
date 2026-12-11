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
        private readonly TreeView _folderTree = new TreeView();
        private readonly ImageList _treeImages = new ImageList();
        private readonly TextBox _searchBox = new TextBox();
        private readonly Label _countLabel = new Label();
        private readonly Label _statusLabel = new Label();
        private readonly FlowLayoutPanel _tiles = new FlowLayoutPanel();
        private readonly Button _loadButton = new Button();
        private readonly Button _placeButton = new Button();

        private readonly List<LibraryItem> _all = new List<LibraryItem>();
        private readonly List<Image> _images = new List<Image>();

        private Font? _topFont;
        private LibraryItem? _selectedItem;
        private Panel? _selectedTile;
        private bool _placing;
        private bool _fillingTree;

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
                _treeImages.Dispose();
                _topFont?.Dispose();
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

            Panel right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(250, 250, 250),
            };
            right.Controls.Add(_tiles);
            right.Controls.Add(BuildSearchRow());

            SplitContainer split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel1,
                SplitterWidth = 6,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(232, 232, 232),
            };
            split.Panel1.BackColor = Color.White;
            split.Panel1.Controls.Add(BuildTree());
            split.Panel2.Controls.Add(right);

            // Bo'linish o'lchami faqat oyna o'z o'lchamini olgandan keyin qo'yiladi.
            Load += (sender, args) =>
            {
                split.Panel1MinSize = 170;
                split.Panel2MinSize = 420;
                split.SplitterDistance = 290;
            };

            Controls.Add(split);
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

        /// <summary>Chap tomon: papkalar daraxti (rasmdagi tartibda).</summary>
        private Control BuildTree()
        {
            _folderTree.Dock = DockStyle.Fill;
            _folderTree.BorderStyle = BorderStyle.None;
            _folderTree.HideSelection = false;
            _folderTree.FullRowSelect = true;
            _folderTree.ShowLines = true;
            _folderTree.ShowRootLines = true;
            _folderTree.ShowPlusMinus = true;
            _folderTree.ItemHeight = 24;
            _folderTree.Indent = 18;
            _folderTree.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            _folderTree.BackColor = Color.White;
            _folderTree.Margin = new Padding(0);
            _folderTree.ShowRootLines = true;

            // Belgilar: 0 - Hammasi, 1 - ichki papka, 2 - asosiy papka.
            _treeImages.ImageSize = new Size(16, 16);
            _treeImages.ColorDepth = ColorDepth.Depth32Bit;
            _treeImages.TransparentColor = Color.Transparent;
            _treeImages.Images.Add(RibbonIcons.Hammasi(16));
            _treeImages.Images.Add(RibbonIcons.Folder(16, false));
            _treeImages.Images.Add(RibbonIcons.Folder(16, true));
            _folderTree.ImageList = _treeImages;

            _folderTree.AfterSelect += (sender, args) =>
            {
                if (args.Node is not null && !_fillingTree)
                {
                    ShowBranch(args.Node);
                    ApplyFilter();
                }
            };

            Label caption = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "  Papkalar",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _nameFont,
                BackColor = Color.FromArgb(245, 245, 245),
                ForeColor = Color.FromArgb(60, 60, 60),
            };

            Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            host.Controls.Add(_folderTree);
            host.Controls.Add(caption);
            return host;
        }

        /// <summary>O'ng tomon: qidiruv va oilalar soni.</summary>
        private Control BuildSearchRow()
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(10, 4, 10, 6),
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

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

            row.Controls.Add(searchCaption, 0, 0);
            row.Controls.Add(_searchBox, 1, 0);
            row.Controls.Add(_countLabel, 2, 0);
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
                FillTree();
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

            FillTree();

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

        /// <summary>
        /// Papkalar daraxtini quradi. Har bir tugun — bitta papka.
        /// Tugun ichida shu papka va uning ichki papkalaridagi oilalar chiqadi.
        /// </summary>
        private void FillTree()
        {
            _fillingTree = true;
            _folderTree.BeginUpdate();

            try
            {
                string? previous = _folderTree.SelectedNode?.Tag as string;
                _folderTree.Nodes.Clear();

                _topFont?.Dispose();
                _topFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);

                _folderTree.Nodes.Add(new TreeNode(AllSections)
                {
                    Tag = AllSections,
                    ImageIndex = 0,
                    SelectedImageIndex = 0,
                });

                Dictionary<string, TreeNode> map =
                    new Dictionary<string, TreeNode>(StringComparer.CurrentCultureIgnoreCase);

                foreach (string section in _all
                             .Select(item => item.Section)
                             .Distinct(StringComparer.CurrentCultureIgnoreCase)
                             .OrderBy(section => section, StringComparer.CurrentCultureIgnoreCase))
                {
                    if (string.Equals(section, NoSection, StringComparison.CurrentCultureIgnoreCase))
                    {
                        continue;
                    }

                    string path = string.Empty;
                    TreeNodeCollection parents = _folderTree.Nodes;

                    foreach (string part in section.Split('\\'))
                    {
                        path = path.Length == 0 ? part : path + "\\" + part;

                        if (!map.TryGetValue(path, out TreeNode? node))
                        {
                            bool isMain = path.IndexOf('\\') < 0;

                            node = new TreeNode(part)
                            {
                                Tag = path,
                                ImageIndex = isMain ? 2 : 1,
                                SelectedImageIndex = isMain ? 2 : 1,
                                NodeFont = isMain ? _topFont : null,
                            };

                            parents.Add(node);
                            map[path] = node;
                        }

                        parents = node.Nodes;
                    }
                }

                if (_all.Any(item => string.Equals(item.Section, NoSection, StringComparison.CurrentCultureIgnoreCase)))
                {
                    _folderTree.Nodes.Add(new TreeNode(NoSection)
                    {
                        Tag = NoSection,
                        ImageIndex = 1,
                        SelectedImageIndex = 1,
                    });
                }

                _folderTree.CollapseAll();

                TreeNode? target = null;
                if (previous is not null)
                {
                    target = FindNode(_folderTree.Nodes, previous);
                }

                target ??= _folderTree.Nodes.Count > 0 ? _folderTree.Nodes[0] : null;

                if (target is not null)
                {
                    _folderTree.SelectedNode = target;
                    ShowBranch(target);
                }
            }
            finally
            {
                _folderTree.EndUpdate();
                _fillingTree = false;
            }

            ApplyFilter();
        }

        /// <summary>
        /// Tanlangan papkaning ichki papkalarini ochadi.
        /// Boshqa barcha papkalar yopiladi, shuning uchun ro'yxat qisqa qoladi.
        /// </summary>
        private void ShowBranch(TreeNode node)
        {
            _folderTree.BeginUpdate();

            try
            {
                List<TreeNode> branch = new List<TreeNode>();
                for (TreeNode? current = node; current is not null; current = current.Parent)
                {
                    branch.Add(current);
                }

                CollapseOthers(_folderTree.Nodes, branch);

                foreach (TreeNode current in branch)
                {
                    current.Expand();
                }

                node.EnsureVisible();
            }
            finally
            {
                _folderTree.EndUpdate();
            }
        }

        private static void CollapseOthers(TreeNodeCollection nodes, List<TreeNode> branch)
        {
            foreach (TreeNode node in nodes)
            {
                if (branch.Contains(node))
                {
                    CollapseOthers(node.Nodes, branch);
                }
                else
                {
                    node.Collapse();
                }
            }
        }

        private static TreeNode? FindNode(TreeNodeCollection nodes, string path)
        {
            foreach (TreeNode node in nodes)
            {
                if (string.Equals(node.Tag as string, path, StringComparison.CurrentCultureIgnoreCase))
                {
                    return node;
                }

                TreeNode? found = FindNode(node.Nodes, path);
                if (found is not null)
                {
                    return found;
                }
            }

            return null;
        }

        private void ApplyFilter()
        {
            string section = _folderTree.SelectedNode?.Tag as string ?? AllSections;
            string search = _searchBox.Text.Trim();

            List<LibraryItem> filtered = _all
                .Where(item => section == AllSections ||
                               string.Equals(item.Section, section, StringComparison.CurrentCultureIgnoreCase) ||
                               item.Section.StartsWith(section + "\\", StringComparison.CurrentCultureIgnoreCase))
                .Where(item => search.Length == 0 ||
                               item.Name.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0)
                .ToList();

            ShowTiles(filtered);

            _countLabel.Text = filtered.Count + " / " + _all.Count + " ta";

            if (filtered.Count > MaxTiles)
            {
                SetStatus(
                    "Birinchi " + MaxTiles + " ta ko'rsatildi. Chapdan papka tanlang yoki qidiruvni ishlating.",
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
                Text = item.Folder,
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
