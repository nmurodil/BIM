using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ArchHelper.Commands
{
    /// <summary>
    /// AI Render oynasi: foydalanuvchi binoni matnda tasvirlaydi
    /// (nimalar bor, qanday ko'rinishi kerak), AI shu tavsif bo'yicha rasm chizadi.
    /// Bepul xizmat (Pollinations), API kalit shart emas.
    /// </summary>
    public class AiRenderForm : Form
    {
        private sealed class SizeItem
        {
            public SizeItem(string title, int width, int height)
            {
                Title = title;
                Width = width;
                Height = height;
            }

            public string Title { get; }

            public int Width { get; }

            public int Height { get; }

            public override string ToString() => Title + "  (" + Width + " x " + Height + ")";
        }

        private sealed class StyleItem
        {
            public StyleItem(string title, string phrase)
            {
                Title = title;
                Phrase = phrase;
            }

            public string Title { get; }

            public string Phrase { get; }

            public override string ToString() => Title;
        }

        private readonly TextBox _prompt = new TextBox();
        private readonly ComboBox _style = new ComboBox();
        private readonly ComboBox _size = new ComboBox();
        private readonly TextBox _key = new TextBox();
        private readonly Button _render = new Button();
        private readonly Button _save = new Button();
        private readonly Label _status = new Label();
        private readonly PictureBox _preview = new PictureBox();
        private readonly Label _placeholder = new Label();

        private byte[]? _imageBytes;
        private Bitmap? _image;
        private CancellationTokenSource? _cancel;

        public AiRenderForm()
        {
            Text = "BIM - AI Render";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1060, 720);
            MinimumSize = new Size(900, 620);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            MinimizeBox = false;

            BuildUi();

            _key.Text = AiRenderSettings.LoadKey();
            FormClosing += (sender, args) => CancelRender();
        }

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
                Text = "AI Render",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 51),
                AutoSize = true,
                Location = new Point(16, 10),
            };

            Label subtitle = new Label
            {
                Text = "Binoni matnda tasvirlang: nimalar bor va qanday ko'rinishi kerak. AI shu ko'rinishda rasm chizadi.",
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
                Width = 420,
                BackColor = Color.FromArgb(248, 249, 250),
                Padding = new Padding(14),
            };

            Label promptCaption = new Label
            {
                Text = "Tavsif",
                Location = new Point(14, 12),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };

            _prompt.Location = new Point(14, 36);
            _prompt.Size = new Size(384, 200);
            _prompt.Multiline = true;
            _prompt.ScrollBars = ScrollBars.Vertical;
            _prompt.BorderStyle = BorderStyle.FixedSingle;
            _prompt.Font = new Font("Segoe UI", 10F);
            _prompt.Text = "Zamonaviy 2 qavatli uy, katta panoramali derazalar, " +
                           "terrasa, yog'och va tosh fasad, kechki yoritish, yashil hovli";
            _prompt.TextChanged += (sender, args) => UpdateState();

            Label promptHint = new Label
            {
                Text = "Nimalar bor: xonalar, qavatlar, materiallar, mebel, hovli. " +
                       "Qanday ko'rinishi: uslub, yorug'lik, ob-havo, vaqt.",
                Location = new Point(14, 242),
                Size = new Size(384, 34),
                ForeColor = Color.FromArgb(107, 119, 133),
            };

            Label styleCaption = new Label
            {
                Text = "Tayyor uslub (tavsifga qo'shadi)",
                Location = new Point(14, 286),
                AutoSize = true,
            };

            _style.Location = new Point(14, 308);
            _style.Width = 310;
            _style.DropDownStyle = ComboBoxStyle.DropDownList;
            _style.Items.AddRange(new object[]
            {
                new StyleItem("— tanlang —", string.Empty),
                new StyleItem("Zamonaviy eksteryer", "zamonaviy uslub, toza geometriya, katta oynalar, fotorealistik render, kunduzgi yorug'lik"),
                new StyleItem("Minimalistik eksteryer", "minimalistik uslub, sodda shakllar, monoxrom ranglar, fotorealistik render"),
                new StyleItem("Klassik eksteryer", "klassik uslub, simmetriya, ustunlar va bezaklar, fotorealistik render"),
                new StyleItem("Kechki yoritish", "kechki vaqt, iliq ichki va fasad chiroqlari, qorong'i osmon, fotorealistik render"),
                new StyleItem("Interyer — zamonaviy", "zamonaviy interyer, tabiiy yorug'lik, mebel va detallar, fotorealistik render"),
                new StyleItem("Interyer — klassik", "klassik interyer, parket, gips bezaklar, lyustra, fotorealistik render"),
                new StyleItem("Yog'och va tosh", "yog'och va tosh materiallar, tabiiylik, arxitektura renderi"),
            });
            _style.SelectedIndex = 0;

            Button addStyle = new Button
            {
                Text = "Qo'shish",
                Location = new Point(330, 307),
                Size = new Size(68, 26),
            };
            addStyle.Click += (sender, args) => AddStyle();

            Label sizeCaption = new Label
            {
                Text = "O'lcham",
                Location = new Point(14, 348),
                AutoSize = true,
            };

            _size.Location = new Point(14, 370);
            _size.Width = 200;
            _size.DropDownStyle = ComboBoxStyle.DropDownList;
            _size.Items.AddRange(new object[]
            {
                new SizeItem("Kvadrat", 1024, 1024),
                new SizeItem("Yotiq", 1024, 768),
                new SizeItem("Tik", 768, 1024),
                new SizeItem("Keng", 1280, 720),
            });
            _size.SelectedIndex = 1;

            Label keyCaption = new Label
            {
                Text = "API kalit (ixtiyoriy)",
                Location = new Point(14, 410),
                AutoSize = true,
            };

            _key.Location = new Point(14, 432);
            _key.Width = 324;
            _key.UseSystemPasswordChar = true;
            _key.BorderStyle = BorderStyle.FixedSingle;

            Label keyHint = new Label
            {
                Text = "Kalitsiz bepul: 45 soniyada 1 rasm, cheklangan model. " +
                       "Ko'proq va tezroq uchun enter.pollinations.ai dan kalit oling.",
                Location = new Point(14, 460),
                Size = new Size(384, 34),
                ForeColor = Color.FromArgb(107, 119, 133),
            };

            _render.Text = "Render qilish";
            _render.Location = new Point(14, 506);
            _render.Size = new Size(220, 38);
            _render.BackColor = Color.FromArgb(46, 111, 183);
            _render.ForeColor = Color.White;
            _render.FlatStyle = FlatStyle.Flat;
            _render.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _render.Cursor = Cursors.Hand;
            _render.FlatAppearance.BorderSize = 0;
            _render.Click += RenderClick;

            _status.Location = new Point(14, 554);
            _status.Size = new Size(384, 60);
            _status.ForeColor = Color.FromArgb(107, 119, 133);

            left.Controls.Add(promptCaption);
            left.Controls.Add(_prompt);
            left.Controls.Add(promptHint);
            left.Controls.Add(styleCaption);
            left.Controls.Add(_style);
            left.Controls.Add(addStyle);
            left.Controls.Add(sizeCaption);
            left.Controls.Add(_size);
            left.Controls.Add(keyCaption);
            left.Controls.Add(_key);
            left.Controls.Add(keyHint);
            left.Controls.Add(_render);
            left.Controls.Add(_status);

            Panel right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14),
            };

            _preview.Dock = DockStyle.Fill;
            _preview.SizeMode = PictureBoxSizeMode.Zoom;
            _preview.BackColor = Color.FromArgb(244, 246, 248);
            _preview.BorderStyle = BorderStyle.FixedSingle;
            _preview.Cursor = Cursors.Hand;
            _preview.DoubleClick += (sender, args) => SaveImage();

            _placeholder.Text = "Rasm shu yerda chiqadi.\n\nChapda binoni yozing va \"Render qilish\" ni bosing.";
            _placeholder.Dock = DockStyle.Fill;
            _placeholder.TextAlign = ContentAlignment.MiddleCenter;
            _placeholder.ForeColor = Color.FromArgb(140, 150, 162);
            _placeholder.BackColor = Color.FromArgb(244, 246, 248);

            right.Controls.Add(_preview);
            right.Controls.Add(_placeholder);
            _placeholder.BringToFront();

            Panel bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = Color.FromArgb(245, 245, 245),
            };

            _save.Text = "Saqlash";
            _save.Location = new Point(16, 14);
            _save.Size = new Size(120, 30);
            _save.Click += (sender, args) => SaveImage();

            Label saveHint = new Label
            {
                Text = "Rasmni ikki marta bossangiz ham saqlanadi.",
                Location = new Point(146, 21),
                AutoSize = true,
                ForeColor = Color.FromArgb(107, 119, 133),
            };

            Button close = new Button
            {
                Text = "Yopish",
                Size = new Size(110, 30),
                Location = new Point(ClientSize.Width - 126, 14),
            };
            close.Click += (sender, args) => Close();

            bottom.Controls.Add(_save);
            bottom.Controls.Add(saveHint);
            bottom.Controls.Add(close);
            bottom.Resize += (sender, args) =>
            {
                close.Left = Math.Max(420, bottom.Width - close.Width - 14);
                close.BringToFront();
            };
            close.BringToFront();

            CancelButton = close;

            Controls.Add(right);
            Controls.Add(left);
            Controls.Add(bottom);
            Controls.Add(header);

            UpdateState();
        }

        // ------------------------------------------------------------------ amallar

        private void AddStyle()
        {
            if (_style.SelectedItem is not StyleItem item || item.Phrase.Length == 0)
            {
                return;
            }

            string text = _prompt.Text.Trim();
            if (text.Length > 0 && !text.EndsWith(".", StringComparison.Ordinal) &&
                !text.EndsWith(",", StringComparison.Ordinal))
            {
                text += ",";
            }

            _prompt.Text = text.Length == 0 ? item.Phrase : text + " " + item.Phrase;
            _prompt.SelectionStart = _prompt.Text.Length;
            _prompt.ScrollToCaret();
            _prompt.Focus();
        }

        private async void RenderClick(object? sender, EventArgs e)
        {
            if (_render.Enabled == false)
            {
                return;
            }

            string prompt = _prompt.Text.Trim();
            if (prompt.Length == 0)
            {
                _status.ForeColor = Color.FromArgb(190, 60, 50);
                _status.Text = "Avval tavsif yozing.";
                return;
            }

            SizeItem size = (SizeItem?)_size.SelectedItem ?? new SizeItem("Yotiq", 1024, 768);
            string key = _key.Text.Trim();
            AiRenderSettings.SaveKey(key);

            CancelRender();
            _cancel = new CancellationTokenSource();

            _render.Enabled = false;
            _render.Text = "Chizmoqda...";
            _status.ForeColor = Color.FromArgb(107, 119, 133);
            _status.Text = "Rasm chizilmoqda. Kalitsiz rejimda 45 soniyagacha kutish mumkin...";

            try
            {
                int seed = Random.Shared.Next(1, 1000000);
                AiRenderResult result = await AiRenderClient.RenderAsync(prompt, size.Width, size.Height, seed, key,
                    _cancel.Token);

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Ok)
                {
                    _status.ForeColor = Color.FromArgb(190, 60, 50);
                    _status.Text = "Rasm chiqmadi: " + (result.Error ?? "noma'lum xato");
                    return;
                }

                ShowImage(result.Bytes!);
                _status.ForeColor = Color.FromArgb(40, 130, 70);
                _status.Text = "Tayyor. Rasmni saqlashingiz mumkin.";
            }
            catch (OperationCanceledException)
            {
                // Oyna yopildi.
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    _status.ForeColor = Color.FromArgb(190, 60, 50);
                    _status.Text = "Xato: " + ex.Message;
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _render.Enabled = true;
                    _render.Text = "Render qilish";
                    UpdateState();
                }
            }
        }

        private void ShowImage(byte[] bytes)
        {
            using MemoryStream stream = new MemoryStream(bytes);
            using Image source = Image.FromStream(stream);

            _image?.Dispose();
            _image = new Bitmap(source);
            _imageBytes = bytes;

            _preview.Image = _image;
            _placeholder.Visible = false;
        }

        private void SaveImage()
        {
            if (_imageBytes is null || _image is null)
            {
                return;
            }

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "AI Render rasmni saqlash",
                Filter = "JPEG (*.jpg)|*.jpg|PNG (*.png)|*.png",
                FileName = "render-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".jpg",
                InitialDirectory = desktop,
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                if (dialog.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    _image.Save(dialog.FileName, ImageFormat.Png);
                }
                else if (dialog.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                         dialog.FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                {
                    if (_imageBytes.Length >= 2 && _imageBytes[0] == 0xFF && _imageBytes[1] == 0xD8)
                    {
                        // Server JPEG bergan: o'zgartirmasdan yozamiz.
                        File.WriteAllBytes(dialog.FileName, _imageBytes);
                    }
                    else
                    {
                        _image.Save(dialog.FileName, ImageFormat.Jpeg);
                    }
                }
                else
                {
                    _image.Save(dialog.FileName, ImageFormat.Png);
                }

                _status.ForeColor = Color.FromArgb(40, 130, 70);
                _status.Text = "Saqlandi: " + dialog.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fayl yozilmadi: " + ex.Message, "BIM - AI Render",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateState()
        {
            _save.Enabled = _imageBytes is not null;
        }

        private void CancelRender()
        {
            try
            {
                _cancel?.Cancel();
                _cancel?.Dispose();
            }
            catch (ObjectDisposedException)
            {
                // Allaqachon yopilgan.
            }

            _cancel = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelRender();
                _image?.Dispose();
                _image = null;
            }

            base.Dispose(disposing);
        }
    }
}
