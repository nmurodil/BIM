using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DialogResult = System.Windows.Forms.DialogResult;
using FolderBrowserDialog = System.Windows.Forms.FolderBrowserDialog;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Sheets PDF" uchun saqlash joyini tanlash oynasi.
    /// Ikki tanlov: loyiha yonidagi PDF papkasi yoki o'zi tanlagan papka.
    /// </summary>
    internal sealed class PdfExportForm : Form
    {
        private const int FormWidth = 560;
        private const int FormHeight = 380;

        private readonly string _projectFolder;
        private readonly RadioButton _projectRadio = new RadioButton();
        private readonly RadioButton _customRadio = new RadioButton();
        private readonly Label _projectInfo = new Label();
        private readonly Label _customInfo = new Label();
        private readonly Button _exportButton = new Button();

        private string? _chosenFolder;
        private bool _asking;

        internal PdfExportForm(int sheetCount, string projectFolder)
        {
            _projectFolder = projectFolder ?? string.Empty;

            Text = "BIM - Sheets PDF";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 250, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ClientSize = new Size(FormWidth, FormHeight);

            BuildUi(sheetCount);
            UpdateState();
        }

        /// <summary>Tanlangan papka. Oyna bekor qilinsa null.</summary>
        internal string? SelectedFolder { get; private set; }

        /// <summary>Revit darchasiga bog'lash uchun.</summary>
        internal IWin32Window? OwnerWindow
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

        private void BuildUi(int sheetCount)
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White,
            };

            Label title = new Label
            {
                Text = "Sheets PDF",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 12),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = sheetCount + " ta sheet bitta PDF faylga chiqariladi.",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(107, 119, 133),
                AutoSize = true,
                Location = new Point(18, 40),
                BackColor = Color.Transparent,
            };

            Panel headerRule = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(221, 227, 233),
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(headerRule);

            Label question = new Label
            {
                Text = "PDF qayerga saqlansin?",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 86),
            };

            Panel projectCard = BuildCard(
                18,
                112,
                _projectRadio,
                "Loyiha yonidagi PDF papkasi",
                _projectInfo);

            if (_projectFolder.Length > 0)
            {
                _projectInfo.Text = Path.Combine(_projectFolder, "PDF");
                _projectRadio.Checked = true;
            }
            else
            {
                _projectInfo.Text = "Loyiha hali saqlanmagan. Avval .rvt faylni saqlang.";
                _projectRadio.Enabled = false;
            }

            Panel customCard = BuildCard(
                18,
                212,
                _customRadio,
                "Boshqa joyni tanlash",
                _customInfo);

            _customInfo.Text = "Papka hali tanlanmagan. Tanlash uchun shu yerga bosing.";

            Panel line = new Panel
            {
                Left = 0,
                Top = 308,
                Width = FormWidth,
                Height = 1,
                BackColor = Color.FromArgb(225, 225, 225),
            };

            Button cancelButton = new Button
            {
                Text = "Bekor qilish",
                Width = 112,
                Height = 34,
                Location = new Point(FormWidth - 18 - 130 - 10 - 112, 324),
                BackColor = Color.FromArgb(245, 245, 245),
                FlatStyle = FlatStyle.Flat,
            };
            cancelButton.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            cancelButton.DialogResult = DialogResult.Cancel;

            _exportButton.Text = "PDF chiqarish";
            _exportButton.Width = 130;
            _exportButton.Height = 34;
            _exportButton.Location = new Point(FormWidth - 18 - _exportButton.Width, 324);
            _exportButton.BackColor = Color.FromArgb(46, 111, 183);
            _exportButton.ForeColor = Color.White;
            _exportButton.FlatStyle = FlatStyle.Flat;
            _exportButton.FlatAppearance.BorderSize = 0;
            _exportButton.Click += (sender, args) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(header);
            Controls.Add(question);
            Controls.Add(projectCard);
            Controls.Add(customCard);
            Controls.Add(line);
            Controls.Add(_exportButton);
            Controls.Add(cancelButton);

            AcceptButton = _exportButton;
            CancelButton = cancelButton;

            _projectRadio.CheckedChanged += (sender, args) => UpdateState();
            _customRadio.CheckedChanged += (sender, args) =>
            {
                if (_customRadio.Checked && !_asking)
                {
                    BeginInvoke(new Action(PickFolder));
                }

                UpdateState();
            };

            Shown += (sender, args) =>
            {
                if (!_projectRadio.Enabled)
                {
                    BeginInvoke(new Action(PickFolder));
                }
            };
        }

        /// <summary>Bitta tanlov kartasi: belgi, nom va manzil.</summary>
        private Panel BuildCard(
            int left,
            int top,
            RadioButton radio,
            string title,
            Label info)
        {
            Panel card = new Panel
            {
                Left = left,
                Top = top,
                Width = FormWidth - 36,
                Height = 88,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };

            radio.Text = title;
            radio.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            radio.AutoSize = true;
            radio.Location = new Point(10, 10);
            radio.BackColor = Color.White;

            info.AutoSize = false;
            info.Left = 30;
            info.Top = 38;
            info.Width = card.Width - 44;
            info.Height = 40;
            info.ForeColor = Color.DimGray;
            info.BackColor = Color.White;

            card.Controls.Add(radio);
            card.Controls.Add(info);
            card.Click += (sender, args) => radio.Checked = true;
            info.Click += (sender, args) =>
            {
                if (ReferenceEquals(radio, _customRadio))
                {
                    PickFolder();
                }
                else
                {
                    radio.Checked = true;
                }
            };

            return card;
        }

        private void PickFolder()
        {
            if (_asking || !_customRadio.Enabled)
            {
                return;
            }

            _asking = true;

            try
            {
                using (FolderBrowserDialog dialog = new FolderBrowserDialog())
                {
                    dialog.Description = "PDF saqlanadigan papkani tanlang";
                    dialog.UseDescriptionForTitle = true;
                    dialog.SelectedPath = GetStartFolder();

                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _chosenFolder = dialog.SelectedPath;
                        _customInfo.Text = _chosenFolder;
                        _customRadio.Checked = true;
                    }
                    else if (_projectRadio.Enabled)
                    {
                        _projectRadio.Checked = true;
                    }
                    else
                    {
                        _customRadio.Checked = false;
                    }
                }
            }
            finally
            {
                _asking = false;
            }

            UpdateState();
        }

        private string GetStartFolder()
        {
            if (!string.IsNullOrEmpty(_chosenFolder) && Directory.Exists(_chosenFolder))
            {
                return _chosenFolder;
            }

            if (_projectFolder.Length > 0 && Directory.Exists(_projectFolder))
            {
                return _projectFolder;
            }

            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        private void UpdateState()
        {
            if (_projectRadio.Checked && _projectFolder.Length > 0)
            {
                SelectedFolder = Path.Combine(_projectFolder, "PDF");
            }
            else if (_customRadio.Checked && !string.IsNullOrEmpty(_chosenFolder))
            {
                SelectedFolder = _chosenFolder;
            }
            else
            {
                SelectedFolder = null;
            }

            _exportButton.Enabled = SelectedFolder is not null;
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
