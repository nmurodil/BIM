using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DialogResult = System.Windows.Forms.DialogResult;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Qavatlarni sozlash" oynasi.
    /// Chapda mavjud qavatlar ro'yxati, pastda qavatlar orasidagi masofa.
    /// "Qo'shish" tugmasi yangi qavatni shu masofada yuqoriga qo'yadi.
    /// "Saqlash" bosilganda yangi qavatlar loyihaga yoziladi.
    /// </summary>
    internal sealed class LevelsForm : Form
    {
        private const int FormWidth = 580;
        private const int FormHeight = 554;

        private static readonly Color Accent = Color.FromArgb(46, 111, 183);
        private static readonly Color Muted = Color.FromArgb(107, 119, 133);
        private static readonly Color Rule = Color.FromArgb(221, 227, 233);

        private readonly ListView _list = new ListView();
        private readonly ComboBox _baseBox = new ComboBox();
        private readonly NumericUpDown _spacing = new NumericUpDown();
        private readonly TextBox _nameBox = new TextBox();
        private readonly Button _addButton = new Button();
        private readonly Button _removeButton = new Button();
        private readonly Button _activateButton = new Button();
        private readonly Button _clearButton = new Button();
        private readonly Button _saveButton = new Button();
        private readonly Label _summary = new Label();

        private readonly List<LevelRow> _existing;
        private readonly List<LevelRow> _pending = new List<LevelRow>();
        private readonly Func<LevelRow, string?> _activate;
        private readonly Func<LevelRow, string?> _removeView;

        internal LevelsForm(
            IReadOnlyList<LevelRow> existing,
            long? activeLevelId,
            Func<LevelRow, string?> activate,
            Func<LevelRow, string?> removeView)
        {
            _existing = existing.ToList();
            _activate = activate;
            _removeView = removeView;

            foreach (LevelRow row in _existing)
            {
                row.IsActive = activeLevelId is not null && row.LevelId == activeLevelId;
            }

            Text = "BIM - Qavatlarni sozlash";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 250, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ClientSize = new Size(FormWidth, FormHeight);

            BuildUi();
            FillBaseBox();
            FillList();
        }

        /// <summary>Oynada qo'shilgan qavatlar.</summary>
        internal IReadOnlyList<LevelRow> NewLevels
        {
            get { return _pending; }
        }

        private void BuildUi()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White,
            };

            Label title = new Label
            {
                Text = "Qavatlarni sozlash",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 12),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = "Qavatni tanlab faollashtiring yoki masofani yozib yangi qavat qo'shing.",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(18, 40),
                BackColor = Color.Transparent,
            };

            Panel rule = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Rule,
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(rule);

            _list.Left = 18;
            _list.Top = 84;
            _list.Width = 544;
            _list.Height = 216;
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.MultiSelect = false;
            _list.HideSelection = false;
            _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.BackColor = Color.White;
            _list.Columns.Add("№", 44);
            _list.Columns.Add("Qavat nomi", 256);
            _list.Columns.Add("Balandlik, m", 124);
            _list.Columns.Add("Holat", 100);
            _list.DoubleClick += (sender, args) => ActivateSelected();

            Panel card = new Panel
            {
                Left = 18,
                Top = 312,
                Width = 544,
                Height = 136,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };

            Label baseLabel = FieldLabel("Pastdagi qavat", 12, 10);
            _baseBox.Left = 12;
            _baseBox.Top = 32;
            _baseBox.Width = 250;
            _baseBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _baseBox.BackColor = Color.White;
            _baseBox.SelectedIndexChanged += (sender, args) => UpdateSummary();

            Label spacingLabel = FieldLabel("Masofa, m", 282, 10);
            _spacing.Left = 282;
            _spacing.Top = 32;
            _spacing.Width = 110;
            _spacing.DecimalPlaces = 2;
            _spacing.Minimum = 0.5M;
            _spacing.Maximum = 50M;
            _spacing.Increment = 0.1M;
            _spacing.Value = 3.00M;
            _spacing.TextAlign = HorizontalAlignment.Right;
            _spacing.ValueChanged += (sender, args) => UpdateSummary();

            Label nameLabel = FieldLabel("Yangi qavat nomi", 12, 68);
            _nameBox.Left = 12;
            _nameBox.Top = 90;
            _nameBox.Width = 250;
            _nameBox.Text = NextName();

            _addButton.Text = "Qo'shish";
            _addButton.Left = 282;
            _addButton.Top = 84;
            _addButton.Width = 118;
            _addButton.Height = 30;
            _addButton.BackColor = Accent;
            _addButton.ForeColor = Color.White;
            _addButton.FlatStyle = FlatStyle.Flat;
            _addButton.FlatAppearance.BorderSize = 0;
            _addButton.Click += (sender, args) => AddLevel();

            _removeButton.Text = "O'chirish";
            _removeButton.Left = 410;
            _removeButton.Top = 84;
            _removeButton.Width = 118;
            _removeButton.Height = 30;
            _removeButton.BackColor = Color.FromArgb(245, 245, 245);
            _removeButton.FlatStyle = FlatStyle.Flat;
            _removeButton.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            _removeButton.Click += (sender, args) => RemoveLevel();

            card.Controls.Add(baseLabel);
            card.Controls.Add(_baseBox);
            card.Controls.Add(spacingLabel);
            card.Controls.Add(_spacing);
            card.Controls.Add(nameLabel);
            card.Controls.Add(_nameBox);
            card.Controls.Add(_addButton);
            card.Controls.Add(_removeButton);

            _activateButton.Text = "Faollashtirish";
            _activateButton.Left = 18;
            _activateButton.Top = 502;
            _activateButton.Width = 140;
            _activateButton.Height = 34;
            _activateButton.BackColor = Color.FromArgb(232, 240, 250);
            _activateButton.ForeColor = Color.FromArgb(28, 74, 128);
            _activateButton.FlatStyle = FlatStyle.Flat;
            _activateButton.FlatAppearance.BorderColor = Color.FromArgb(176, 200, 228);
            _activateButton.Click += (sender, args) => ActivateSelected();

            _clearButton.Text = "Olib tashlash";
            _clearButton.Left = 166;
            _clearButton.Top = 502;
            _clearButton.Width = 132;
            _clearButton.Height = 34;
            _clearButton.BackColor = Color.FromArgb(245, 245, 245);
            _clearButton.ForeColor = Color.FromArgb(60, 70, 80);
            _clearButton.FlatStyle = FlatStyle.Flat;
            _clearButton.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            _clearButton.Click += (sender, args) => RemoveSelectedView();

            _summary.Left = 20;
            _summary.Top = 460;
            _summary.Width = 540;
            _summary.Height = 20;
            _summary.ForeColor = Muted;
            _summary.AutoEllipsis = true;

            Panel line = new Panel
            {
                Left = 0,
                Top = 488,
                Width = FormWidth,
                Height = 1,
                BackColor = Rule,
            };

            Button cancelButton = new Button
            {
                Text = "Bekor qilish",
                Width = 112,
                Height = 34,
                Location = new Point(FormWidth - 18 - 130 - 10 - 112, 502),
                BackColor = Color.FromArgb(245, 245, 245),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel,
            };
            cancelButton.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            _saveButton.Text = "Saqlash";
            _saveButton.Width = 130;
            _saveButton.Height = 34;
            _saveButton.Location = new Point(FormWidth - 18 - _saveButton.Width, 502);
            _saveButton.BackColor = Accent;
            _saveButton.ForeColor = Color.White;
            _saveButton.FlatStyle = FlatStyle.Flat;
            _saveButton.FlatAppearance.BorderSize = 0;
            _saveButton.Click += (sender, args) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(header);
            Controls.Add(_list);
            Controls.Add(card);
            Controls.Add(_summary);
            Controls.Add(line);
            Controls.Add(_activateButton);
            Controls.Add(_clearButton);
            Controls.Add(_saveButton);
            Controls.Add(cancelButton);

            AcceptButton = _addButton;
            CancelButton = cancelButton;
        }

        private static Label FieldLabel(string text, int left, int top)
        {
            return new Label
            {
                Text = text,
                Left = left,
                Top = top,
                AutoSize = true,
                ForeColor = Color.FromArgb(60, 70, 80),
                BackColor = Color.White,
            };
        }

        private void FillBaseBox()
        {
            _baseBox.Items.Clear();

            foreach (LevelRow row in _existing)
            {
                _baseBox.Items.Add(row);
            }

            if (_baseBox.Items.Count == 0)
            {
                _baseBox.Items.Add(new LevelRow { Name = "Model asosi", Elevation = 0 });
                _baseBox.Enabled = false;
            }

            // Eng yuqori qavat tanlangan turadi.
            _baseBox.SelectedIndex = _baseBox.Items.Count - 1;
        }

        private string NextName()
        {
            return "Qavat " + (_existing.Count + _pending.Count + 1);
        }

        private void AddLevel()
        {
            LevelRow? baseRow = _baseBox.SelectedItem as LevelRow;
            double baseElevation = baseRow?.Elevation ?? 0;

            if (_pending.Count > 0)
            {
                baseElevation = _pending[_pending.Count - 1].Elevation;
            }

            string name = _nameBox.Text.Trim();
            if (name.Length == 0)
            {
                name = NextName();
            }

            _pending.Add(new LevelRow
            {
                Name = name,
                Elevation = Math.Round(baseElevation + (double)_spacing.Value, 3),
                IsNew = true,
            });

            _nameBox.Text = NextName();
            FillList();
        }

        private void RemoveLevel()
        {
            if (_list.SelectedItems.Count == 0)
            {
                return;
            }

            if (_list.SelectedItems[0].Tag is LevelRow row && row.IsNew)
            {
                _pending.Remove(row);
                _nameBox.Text = NextName();
                FillList();
            }
        }

        private void FillList()
        {
            _list.BeginUpdate();
            _list.Items.Clear();

            int number = 1;
            foreach (LevelRow row in _existing)
            {
                AddRow(number++, row, row.IsActive ? "faol" : "mavjud", row.IsActive);
            }

            foreach (LevelRow row in _pending)
            {
                AddRow(number++, row, "yangi", true);
            }

            _list.EndUpdate();

            if (_pending.Count > 0 && _list.Items.Count > 0)
            {
                _list.Items[_list.Items.Count - 1].Selected = true;
                _list.EnsureVisible(_list.Items.Count - 1);
            }

            _saveButton.Enabled = _pending.Count > 0;
            UpdateSummary();
        }

        private void AddRow(int number, LevelRow row, string state, bool bold)
        {
            ListViewItem item = new ListViewItem(number.ToString());
            item.SubItems.Add(row.Name);
            item.SubItems.Add(row.Elevation.ToString("0.00"));
            item.SubItems.Add(state);
            item.Tag = row;

            if (bold)
            {
                item.Font = new Font(_list.Font, FontStyle.Bold);
            }

            _list.Items.Add(item);
        }

        /// <summary>Tanlangan qavatni aktiv qiladi; oyna ochiq qoladi.</summary>
        private void ActivateSelected()
        {
            if (_list.SelectedItems.Count == 0)
            {
                SetStatus("Avval ro'yxatdan qavat tanlang.");
                return;
            }

            if (_list.SelectedItems[0].Tag is not LevelRow row)
            {
                return;
            }

            if (row.IsActive)
            {
                SetStatus("Bu qavat allaqachon faol: " + row.Name);
                return;
            }

            string? error = _activate(row);
            if (error is not null)
            {
                SetStatus(error);
                return;
            }

            foreach (LevelRow existing in _existing)
            {
                existing.IsActive = existing == row;
            }

            FillList();
            SetStatus("Faollashtirildi: " + row.Name);
        }

        /// <summary>Tanlangan qavatning reja ko'rinishini Project Browser'dan olib tashlaydi.</summary>
        private void RemoveSelectedView()
        {
            if (_list.SelectedItems.Count == 0)
            {
                SetStatus("Avval ro'yxatdan qavat tanlang.");
                return;
            }

            if (_list.SelectedItems[0].Tag is not LevelRow row)
            {
                return;
            }

            if (row.LevelId is null)
            {
                SetStatus("Bu qavat hali saqlanmagan.");
                return;
            }

            DialogResult answer = MessageBox.Show(
                this,
                "\"" + row.Name + "\" qavatining reja ko'rinishi (Project Browser'dan) o'chiriladi." + Environment.NewLine +
                    "Ko'rinishdagi chizmalar ham o'chadi. Davom etasizmi?",
                "BIM - Qavatlarni sozlash",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
            {
                return;
            }

            string? error = _removeView(row);
            if (error is not null)
            {
                SetStatus(error);
                return;
            }

            row.IsActive = false;
            FillList();
            SetStatus("Ko'rinish olib tashlandi: " + row.Name);
        }

        private void SetStatus(string text)
        {
            _summary.Text = text;
        }

        private void UpdateSummary()
        {
            string text = "Mavjud qavat: " + _existing.Count + " ta. Qo'shiladi: " + _pending.Count + " ta.";

            if (_pending.Count > 0)
            {
                double top = _pending[_pending.Count - 1].Elevation;
                text += "  Oxirgi yangi qavat: " + top.ToString("0.00") + " m.";
            }

            _summary.Text = text;
        }
    }
}
