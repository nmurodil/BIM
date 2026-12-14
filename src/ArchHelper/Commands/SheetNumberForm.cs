using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DialogResult = System.Windows.Forms.DialogResult;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Listlarni tartiblash" oynasi.
    /// Birinchi list qanday raqamlanishini so'raydi: 1, 01 yoki boshqa (masalan A-01).
    /// Pastdagi ro'yxatda har listning yangi raqami darhol ko'rinadi.
    /// </summary>
    internal sealed class SheetNumberForm : Form
    {
        private const int FormWidth = 620;
        private const int FormHeight = 596;

        private static readonly Color Accent = Color.FromArgb(46, 111, 183);
        private static readonly Color Muted = Color.FromArgb(107, 119, 133);
        private static readonly Color Rule = Color.FromArgb(221, 227, 233);

        private readonly ListView _list = new ListView();
        private readonly RadioButton _plain = new RadioButton();
        private readonly RadioButton _padded = new RadioButton();
        private readonly RadioButton _custom = new RadioButton();
        private readonly TextBox _startBox = new TextBox();
        private readonly Button _applyButton = new Button();
        private readonly Label _summary = new Label();
        private readonly Label _warning = new Label();

        private readonly List<SheetNumberRow> _rows;

        private bool _filling;

        internal SheetNumberForm(IReadOnlyList<SheetNumberRow> rows)
        {
            _rows = rows.ToList();

            Text = "BIM - Listlarni tartiblash";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 250, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ClientSize = new Size(FormWidth, FormHeight);
            CancelButton = null;

            BuildUi();
            UpdatePreview();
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
                Text = "Listlarni tartiblash",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 12),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = "\"00\" raqamli list (betlik) o'zgarmaydi. Qolgan listlar tartib bo'yicha raqamlanadi.",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(18, 40),
                BackColor = Color.Transparent,
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Rule,
            });

            _list.Left = 18;
            _list.Top = 84;
            _list.Width = 584;
            _list.Height = 250;
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.MultiSelect = false;
            _list.HideSelection = false;
            _list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.BackColor = Color.White;
            _list.Columns.Add("Hozirgi №", 96);
            _list.Columns.Add("Yangi №", 96);
            _list.Columns.Add("List nomi", 284);
            _list.Columns.Add("Holat", 100);

            Panel card = new Panel
            {
                Left = 18,
                Top = 346,
                Width = 584,
                Height = 150,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };

            Label question = FieldLabel("Birinchi list qanday raqamlansin?", 12, 10);

            _plain.Text = "1, 2, 3 ...";
            _plain.Left = 14;
            _plain.Top = 38;
            _plain.Width = 200;
            _plain.Checked = true;
            _plain.CheckedChanged += (sender, args) => StartChanged();

            _padded.Text = "01, 02, 03 ...";
            _padded.Left = 14;
            _padded.Top = 64;
            _padded.Width = 200;
            _padded.CheckedChanged += (sender, args) => StartChanged();

            _custom.Text = "Boshqa:";
            _custom.Left = 14;
            _custom.Top = 90;
            _custom.Width = 90;
            _custom.CheckedChanged += (sender, args) => StartChanged();

            _startBox.Left = 108;
            _startBox.Top = 88;
            _startBox.Width = 120;
            _startBox.Text = "A-01";
            _startBox.Enabled = false;
            _startBox.TextChanged += (sender, args) => StartChanged();

            Label example = new Label
            {
                Text = "Raqamni o'zingiz yozasiz:\nmasalan 1, 01, A-01, P/01.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(252, 60),
                BackColor = Color.Transparent,
            };

            Label keepInfo = new Label
            {
                Text = "List raqami takrorlanmaydi: plugin avval vaqtinchalik raqam qo'yadi.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(252, 24),
                BackColor = Color.Transparent,
            };

            card.Controls.Add(question);
            card.Controls.Add(_plain);
            card.Controls.Add(_padded);
            card.Controls.Add(_custom);
            card.Controls.Add(_startBox);
            card.Controls.Add(example);
            card.Controls.Add(keepInfo);

            _summary.Left = 18;
            _summary.Top = 506;
            _summary.Width = 584;
            _summary.Height = 20;
            _summary.ForeColor = Color.FromArgb(31, 41, 51);
            _summary.BackColor = Color.Transparent;

            _warning.Left = 18;
            _warning.Top = 526;
            _warning.Width = 584;
            _warning.Height = 20;
            _warning.ForeColor = Color.FromArgb(190, 70, 60);
            _warning.BackColor = Color.Transparent;

            Button cancel = new Button
            {
                Text = "Bekor qilish",
                Left = 396,
                Top = 552,
                Width = 100,
                Height = 30,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 245, 245),
            };
            cancel.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            _applyButton.Text = "Tartiblash";
            _applyButton.Left = 504;
            _applyButton.Top = 552;
            _applyButton.Width = 98;
            _applyButton.Height = 30;
            _applyButton.BackColor = Accent;
            _applyButton.ForeColor = Color.White;
            _applyButton.FlatStyle = FlatStyle.Flat;
            _applyButton.FlatAppearance.BorderSize = 0;
            _applyButton.Click += (sender, args) => ApplyNumbers();

            Controls.Add(header);
            Controls.Add(_list);
            Controls.Add(card);
            Controls.Add(_summary);
            Controls.Add(_warning);
            Controls.Add(cancel);
            Controls.Add(_applyButton);
        }

        private static Label FieldLabel(string text, int left, int top)
        {
            return new Label
            {
                Text = text,
                Left = left,
                Top = top,
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Muted,
                BackColor = Color.Transparent,
            };
        }

        private string StartText()
        {
            if (_custom.Checked)
            {
                return _startBox.Text;
            }

            return _padded.Checked ? "01" : "1";
        }

        private void StartChanged()
        {
            if (_filling)
            {
                return;
            }

            _startBox.Enabled = _custom.Checked;

            if (_custom.Checked && _startBox.Text.Length == 0)
            {
                _startBox.Text = "A-01";
            }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            string error = SheetNumbering.Plan(_rows, StartText());

            _filling = true;

            try
            {
                _list.BeginUpdate();
                _list.Items.Clear();

                foreach (SheetNumberRow row in _rows)
                {
                    ListViewItem item = new ListViewItem(row.Number);
                    item.SubItems.Add(error.Length == 0 ? row.NewNumber : "—");
                    item.SubItems.Add(row.Name);
                    item.SubItems.Add(error.Length == 0 ? row.State : "");

                    if (row.Kept || error.Length > 0)
                    {
                        item.ForeColor = Muted;
                    }

                    _list.Items.Add(item);
                }

                _list.EndUpdate();
            }
            finally
            {
                _filling = false;
            }

            int kept = _rows.Count(row => row.Kept);
            int change = _rows.Count(row => !row.Kept && row.NewNumber != row.Number);

            _summary.Text = _rows.Count + " list: " + kept + " list o'zgarmaydi, " +
                            change + " list yangi raqam oladi.";

            _warning.Text = error;
            _applyButton.Enabled = error.Length == 0 && change > 0;
        }

        private void ApplyNumbers()
        {
            if (_applyButton.Enabled)
            {
                DialogResult = DialogResult.OK;
            }
        }
    }
}
