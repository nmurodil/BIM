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
    /// List nomini, bo'limni va namuna listni so'raydi.
    /// Raqam oldingi listlarga qarab o'zi taklif qilinadi.
    /// </summary>
    internal sealed class SheetAddForm : Form
    {
        private const string NoCollection = "(bo'limsiz)";
        private const string NewCollection = "(Yangi bo'lim...)";
        private const string NoTemplate = "(bo'sh list — birinchi shtamp)";

        private const int FormWidth = 480;
        private const int FormHeight = 556;

        private static readonly Color Accent = Color.FromArgb(46, 111, 183);
        private static readonly Color Muted = Color.FromArgb(107, 119, 133);
        private static readonly Color Rule = Color.FromArgb(221, 227, 233);

        private readonly TextBox _nameBox = new TextBox();
        private readonly TextBox _numberBox = new TextBox();
        private readonly ComboBox _collectionBox = new ComboBox();
        private readonly TextBox _newCollectionBox = new TextBox();
        private readonly ComboBox _templateBox = new ComboBox();
        private readonly ListBox _existing = new ListBox();
        private readonly Label _warning = new Label();
        private readonly Button _addButton = new Button();

        private readonly List<SheetNumberRow> _rows;

        internal SheetAddForm(IReadOnlyList<SheetNumberRow> rows, string nextNumber, IReadOnlyList<string> collections)
        {
            _rows = rows.ToList();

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

            BuildUi(nextNumber, collections);
            Check();
        }

        /// <summary>Yangi list nomi.</summary>
        internal string SheetName => _nameBox.Text.Trim();

        /// <summary>Yangi list raqami.</summary>
        internal string SheetNumber => _numberBox.Text.Trim();

        /// <summary>Tanlangan bo'lim nomi. Bo'sh bo'lsa list bo'limsiz yasaladi.</summary>
        internal string CollectionName
        {
            get
            {
                if (_collectionBox.SelectedIndex <= 0)
                {
                    return string.Empty;
                }

                return _collectionBox.SelectedItem as string == NewCollection
                    ? _newCollectionBox.Text.Trim()
                    : (_collectionBox.SelectedItem as string ?? string.Empty);
            }
        }

        /// <summary>Namuna listning Id si. 0 — namuna yo'q.</summary>
        internal long TemplateSheetId { get; private set; }

        private void BuildUi(string nextNumber, IReadOnlyList<string> collections)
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
                Text = "Nomni yozing, bo'limni va namuna listni tanlang. Raqam o'zi taklif qilinadi.",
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

            Label nameLabel = FieldLabel("List nomi", 18, 86);

            _nameBox.Left = 18;
            _nameBox.Top = 106;
            _nameBox.Width = 440;
            _nameBox.TextChanged += (sender, args) => Check();

            Label numberLabel = FieldLabel("List raqami", 18, 140);

            _numberBox.Left = 18;
            _numberBox.Top = 160;
            _numberBox.Width = 120;
            _numberBox.Text = nextNumber;
            _numberBox.TextChanged += (sender, args) => Check();

            Label numberHint = new Label
            {
                Text = "Raqamni o'zgartirsangiz ham bo'ladi.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(150, 163),
                BackColor = Color.Transparent,
            };

            Label collectionLabel = FieldLabel("Qaysi bo'limga qo'shilsin (masalan AR, Betlik)", 18, 198);

            _collectionBox.Left = 18;
            _collectionBox.Top = 218;
            _collectionBox.Width = 240;
            _collectionBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _collectionBox.Items.Add(NoCollection);

            foreach (string collection in collections)
            {
                _collectionBox.Items.Add(collection);
            }

            _collectionBox.Items.Add(NewCollection);
            _collectionBox.SelectedIndex = 0;
            _collectionBox.SelectedIndexChanged += (sender, args) => CollectionChanged();

            _newCollectionBox.Left = 266;
            _newCollectionBox.Top = 218;
            _newCollectionBox.Width = 192;
            _newCollectionBox.Visible = false;
            _newCollectionBox.TextChanged += (sender, args) => Check();

            Label templateLabel = FieldLabel("Qaysi listdan namuna olinsin (shtamp)", 18, 254);

            _templateBox.Left = 18;
            _templateBox.Top = 274;
            _templateBox.Width = 440;
            _templateBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _templateBox.Items.Add(NoTemplate);

            foreach (SheetNumberRow row in _rows)
            {
                _templateBox.Items.Add(row.Number + "   " + row.Name);
            }

            _templateBox.SelectedIndex = 0;
            _templateBox.SelectedIndexChanged += (sender, args) => TemplateChanged();

            Label existingLabel = FieldLabel("Loyihadagi listlar", 18, 310);

            _existing.Left = 18;
            _existing.Top = 330;
            _existing.Width = 440;
            _existing.Height = 84;
            _existing.BorderStyle = BorderStyle.FixedSingle;
            _existing.BackColor = Color.White;
            _existing.SelectionMode = SelectionMode.None;

            foreach (SheetNumberRow row in _rows)
            {
                _existing.Items.Add(row.Number + "   " + row.Name);
            }

            if (_rows.Count == 0)
            {
                _existing.Items.Add("List yo'q. Bu birinchi list bo'ladi.");
            }

            _warning.Left = 18;
            _warning.Top = 428;
            _warning.Width = 440;
            _warning.Height = 34;
            _warning.ForeColor = Color.FromArgb(190, 70, 60);
            _warning.BackColor = Color.Transparent;

            Button cancel = new Button
            {
                Text = "Bekor qilish",
                Left = 256,
                Top = 474,
                Width = 100,
                Height = 30,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 245, 245),
            };
            cancel.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            _addButton.Text = "Qo'shish";
            _addButton.Left = 364;
            _addButton.Top = 474;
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
            Controls.Add(nameLabel);
            Controls.Add(_nameBox);
            Controls.Add(numberLabel);
            Controls.Add(_numberBox);
            Controls.Add(numberHint);
            Controls.Add(collectionLabel);
            Controls.Add(_collectionBox);
            Controls.Add(_newCollectionBox);
            Controls.Add(templateLabel);
            Controls.Add(_templateBox);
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

        private void CollectionChanged()
        {
            bool newCollection = _collectionBox.SelectedItem as string == NewCollection;

            _newCollectionBox.Visible = newCollection;

            if (newCollection && _newCollectionBox.Text.Trim().Length == 0)
            {
                _newCollectionBox.Text = "Bo'lim " + (_collectionBox.Items.Count - 1);
            }

            Check();
        }

        private void TemplateChanged()
        {
            int index = _templateBox.SelectedIndex;

            TemplateSheetId = index <= 0 || index - 1 >= _rows.Count
                ? 0
                : _rows[index - 1].Id;

            Check();
        }

        private void Check()
        {
            string error = string.Empty;

            if (SheetName.Length == 0)
            {
                error = "List nomini yozing.";
            }
            else if (SheetNumber.Length == 0)
            {
                error = "List raqamini yozing.";
            }
            else if (_collectionBox.SelectedItem as string == NewCollection && CollectionName.Length == 0)
            {
                error = "Yangi bo'lim nomini yozing.";
            }
            else if (_rows.Any(row =>
                         string.Equals(row.Number, SheetNumber, StringComparison.OrdinalIgnoreCase) &&
                         string.Equals(row.Section ?? string.Empty, CollectionName, StringComparison.CurrentCultureIgnoreCase)))
            {
                error = "Bu raqam band: " + SheetNumber + ". Boshqa raqam yozing.";
            }

            _warning.Text = error;
            _addButton.Enabled = error.Length == 0;
        }
    }
}
