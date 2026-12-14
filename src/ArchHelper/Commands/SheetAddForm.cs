using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DialogResult = System.Windows.Forms.DialogResult;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "List qo'shish" oynasi.
    /// Yangi list oxirgi listdan nusxa oladi (shtamp, bo'lim, parametrlar),
    /// faqat nomi va raqami boshqa bo'ladi.
    /// </summary>
    internal sealed class SheetAddForm : Form
    {
        private const int FormWidth = 480;
        private const int FormHeight = 430;

        private static readonly Color Accent = Color.FromArgb(46, 111, 183);
        private static readonly Color Muted = Color.FromArgb(107, 119, 133);
        private static readonly Color Rule = Color.FromArgb(221, 227, 233);

        private readonly TextBox _nameBox = new TextBox();
        private readonly TextBox _numberBox = new TextBox();
        private readonly ListBox _existing = new ListBox();
        private readonly Label _warning = new Label();
        private readonly Button _addButton = new Button();

        private readonly List<SheetNumberRow> _rows;
        private readonly SheetNumberRow? _template;

        internal SheetAddForm(IReadOnlyList<SheetNumberRow> rows, string nextNumber)
        {
            _rows = rows.ToList();
            _template = _rows.Count > 0 ? _rows[_rows.Count - 1] : null;

            Text = "BIM - List qo'shish";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 250, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            ClientSize = new Size(FormWidth, FormHeight);

            BuildUi(nextNumber);
            Check();
        }

        /// <summary>Yangi list nomi.</summary>
        internal string SheetName => _nameBox.Text.Trim();

        /// <summary>Yangi list raqami.</summary>
        internal string SheetNumber => _numberBox.Text.Trim();

        /// <summary>Namuna listning Id si (oxirgi list). 0 — list yo'q.</summary>
        internal long TemplateSheetId => _template?.Id ?? 0;

        private void BuildUi(string nextNumber)
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White,
            };

            Label title = new Label
            {
                Text = "List qo'shish",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 12),
                BackColor = Color.Transparent,
            };

            Label subtitle = new Label
            {
                Text = "Yangi list oxirgi listning ostiga tushadi. Nomni va raqamni yozing.",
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

            Label templateLabel = FieldLabel("Namuna list (o'shandan nusxa olinadi)", 18, 86);

            Label template = new Label
            {
                Text = _template is null
                    ? "List yo'q. Birinchi list yasaladi."
                    : _template.Number + "   " + _template.Name +
                      (_template.Section.Length > 0 ? "   (" + _template.Section + ")" : string.Empty),
                Left = 18,
                Top = 106,
                Width = 440,
                Height = 22,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
            };

            Label nameLabel = FieldLabel("List nomi", 18, 140);

            _nameBox.Left = 18;
            _nameBox.Top = 160;
            _nameBox.Width = 440;
            _nameBox.TextChanged += (sender, args) => Check();

            Label numberLabel = FieldLabel("List raqami", 18, 194);

            _numberBox.Left = 18;
            _numberBox.Top = 214;
            _numberBox.Width = 120;
            _numberBox.Text = nextNumber;
            _numberBox.TextChanged += (sender, args) => Check();

            Label numberHint = new Label
            {
                Text = "Raqam oxirgi listdan keyingi raqam. O'zgartirsangiz ham bo'ladi.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(150, 217),
                BackColor = Color.Transparent,
            };

            Label existingLabel = FieldLabel("Loyihadagi listlar", 18, 250);

            _existing.Left = 18;
            _existing.Top = 270;
            _existing.Width = 440;
            _existing.Height = 72;
            _existing.BorderStyle = BorderStyle.FixedSingle;
            _existing.BackColor = Color.White;
            _existing.SelectionMode = SelectionMode.None;

            foreach (SheetNumberRow row in _rows)
            {
                _existing.Items.Add(row.Number + "   " + row.Name);
            }

            _existing.TopIndex = Math.Max(0, _existing.Items.Count - 1);

            if (_rows.Count == 0)
            {
                _existing.Items.Add("List yo'q. Bu birinchi list bo'ladi.");
            }

            _warning.Left = 18;
            _warning.Top = 348;
            _warning.Width = 440;
            _warning.Height = 32;
            _warning.ForeColor = Color.FromArgb(190, 70, 60);
            _warning.BackColor = Color.Transparent;

            Button cancel = new Button
            {
                Text = "Bekor qilish",
                Left = 256,
                Top = 386,
                Width = 100,
                Height = 30,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 245, 245),
            };
            cancel.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            _addButton.Text = "Qo'shish";
            _addButton.Left = 364;
            _addButton.Top = 386;
            _addButton.Width = 94;
            _addButton.Height = 30;
            _addButton.BackColor = Accent;
            _addButton.ForeColor = Color.White;
            _addButton.FlatStyle = FlatStyle.Flat;
            _addButton.FlatAppearance.BorderSize = 0;
            _addButton.Click += (sender, args) =>
            {
                if (_addButton.Enabled)
                {
                    DialogResult = DialogResult.OK;
                }
            };

            Controls.Add(header);
            Controls.Add(templateLabel);
            Controls.Add(template);
            Controls.Add(nameLabel);
            Controls.Add(_nameBox);
            Controls.Add(numberLabel);
            Controls.Add(_numberBox);
            Controls.Add(numberHint);
            Controls.Add(existingLabel);
            Controls.Add(_existing);
            Controls.Add(_warning);
            Controls.Add(cancel);
            Controls.Add(_addButton);

            AcceptButton = _addButton;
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

        private void Check()
        {
            string error = string.Empty;
            string section = _template?.Section ?? string.Empty;

            if (SheetName.Length == 0)
            {
                error = "List nomini yozing.";
            }
            else if (SheetNumber.Length == 0)
            {
                error = "List raqamini yozing.";
            }
            else if (_rows.Any(row =>
                         string.Equals(row.Number, SheetNumber, StringComparison.OrdinalIgnoreCase) &&
                         string.Equals(row.Section ?? string.Empty, section, StringComparison.CurrentCultureIgnoreCase)))
            {
                error = "Bu raqam band: " + SheetNumber + ". Boshqa raqam yozing.";
            }

            _warning.Text = error;
            _addButton.Enabled = error.Length == 0;
        }
    }
}
