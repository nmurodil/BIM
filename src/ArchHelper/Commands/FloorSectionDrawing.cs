using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Color = System.Drawing.Color;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Pol qirqimi chizmasi: shtrixli plita, nuqtali qatlam, ustki qatlam
    /// va vertikal strelka ustida 1..N raqamlar (1 - eng ustki qatlam).
    /// Chizma oynada ham, Revit jadvali uchun rasm faylida ham shu kod bilan chiziladi.
    /// </summary>
    internal static class FloorSectionDrawing
    {
        /// <summary>Chizmani berilgan to'rtburchak ichiga chizadi.</summary>
        public static void Draw(Graphics graphics, RectangleF bounds, int layers)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int count = Math.Max(2, layers);
            float width = Math.Clamp(bounds.Width * 0.42F, 34F, 120F);
            float left = bounds.Left + ((bounds.Width - width) / 2F);
            float bottom = bounds.Bottom - 5F;

            // Bo'lim (plita + qatlamlar) balandligi: qatlamlar va raqamlar sig'ishi kerak.
            float sectionHeight = Math.Clamp(bounds.Height * 0.20F, 14F, 54F);
            float maxSection = Math.Max(12F, bounds.Height - (count * 10F) - 20F);
            sectionHeight = Math.Min(sectionHeight, maxSection);

            float top = bottom - sectionHeight;
            float center = left + (width / 2F);
            float unit = width / 56F;

            using Pen edge = new Pen(Color.FromArgb(35, 40, 50), Math.Max(1F, 1.1F * unit));
            using Pen thin = new Pen(Color.FromArgb(80, 85, 95), Math.Max(1F, 1F * unit));

            float baseHeight = Math.Max(6F, sectionHeight * 0.34F);
            float coverHeight = Math.Clamp(sectionHeight * 0.16F, 3F, 8F);
            float baseTop = bottom - baseHeight;
            float coverBottom = Math.Min(top + coverHeight, baseTop);

            // Eng pastki qavat: mavjud pol plitasi (shtrixli).
            RectangleF baseRect = new RectangleF(left, baseTop, width, baseHeight);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(206, 206, 206)))
            {
                graphics.FillRectangle(fill, baseRect);
            }

            using (Pen hatch = new Pen(Color.FromArgb(110, 110, 110), Math.Max(1F, unit)))
            {
                Region old = graphics.Clip;
                graphics.SetClip(baseRect);

                float gap = Math.Max(4F, 5F * unit);
                for (float hatchX = baseRect.Left - baseRect.Height; hatchX < baseRect.Right; hatchX += gap)
                {
                    graphics.DrawLine(hatch, hatchX, baseRect.Bottom, hatchX + baseRect.Height, baseRect.Top);
                }

                graphics.Clip = old;
            }

            graphics.DrawRectangle(edge, baseRect.X, baseRect.Y, baseRect.Width, baseRect.Height);

            // O'rta qavat: nuqtali to'ldirish (styajka, shag'al).
            RectangleF middleRect = new RectangleF(left, coverBottom, width, Math.Max(2F, baseTop - coverBottom));
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(238, 237, 232)))
            {
                graphics.FillRectangle(fill, middleRect);
            }

            using (SolidBrush speck = new SolidBrush(Color.FromArgb(105, 105, 105)))
            {
                float dotGap = Math.Max(4F, 4.5F * unit);
                int row = 0;
                for (float y = middleRect.Top + 3F; y < middleRect.Bottom - 1F; y += dotGap, row++)
                {
                    for (float dotX = middleRect.Left + (row % 2 == 0 ? 3F : 5F); dotX < middleRect.Right - 1F; dotX += dotGap)
                    {
                        graphics.FillRectangle(speck, dotX, y, 1.3F, 1.3F);
                    }
                }
            }

            graphics.DrawRectangle(thin, middleRect.X, middleRect.Y, middleRect.Width, middleRect.Height);

            // Ustki pardoz qatlami.
            RectangleF coverRect = new RectangleF(left, top, width, coverHeight);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(95, 100, 112)))
            {
                graphics.FillRectangle(fill, coverRect);
            }

            graphics.DrawRectangle(edge, coverRect.X, coverRect.Y, coverRect.Width, coverRect.Height);

            // Pastki o'rtada uzilish belgisi.
            float zig = Math.Max(4F, 5F * unit);
            PointF[] zigzag =
            {
                new PointF(center - zig, bottom),
                new PointF(center - (zig * 0.2F), bottom - (zig * 0.6F)),
                new PointF(center + (zig * 0.4F), bottom - (zig * 0.1F)),
                new PointF(center + zig, bottom - (zig * 0.6F)),
            };
            graphics.DrawLines(edge, zigzag);

            // Vertikal strelka: raqamlar 1 dan N gacha tepaga qarab.
            float room = top - bounds.Top - 12F;
            float step = count > 1 ? Math.Clamp(room / (count - 1), 8F, 20F) : 12F;
            float tickY = top - Math.Max(7F, 8F * unit);
            float topTick = tickY - (step * (count - 1));
            float x = center;

            // Raqam shrifti: qadamga mos, juda kichik bo'lib ketmaydi.
            float fontSize = Math.Clamp(step * 0.62F, 6.5F, 11F);
            FontStyle style = step >= 11F ? FontStyle.Bold : FontStyle.Regular;

            // Chiziqchalar va raqamlar faqat o'ng tomonda turadi.
            float tickLength = Math.Max(16F, width * 0.42F);

            using Font font = new Font("Segoe UI", fontSize, style, GraphicsUnit.Pixel);
            using SolidBrush ink = new SolidBrush(Color.FromArgb(15, 20, 30));
            using StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Far,
            };

            // Vertikal chiziq: poldan eng yuqoridagi chiziqchagacha ko'tariladi.
            graphics.DrawLine(thin, x, topTick, x, top - 1F);

            for (int number = 1; number <= count; number++)
            {
                // Sastavdagi kabi: 1 - eng yuqori qatlam, oxirgi raqam - eng pastki.
                float y = tickY - (step * (count - number));

                // Chiziqcha: faqat vertikal chiziqdan o'ngga.
                graphics.DrawLine(edge, x, y, x + tickLength, y);

                // Raqam chiziqchaning ustida, vertikal chiziqdan o'ngda.
                RectangleF textRect = new RectangleF(x + 1F, y - step, tickLength - 1F, step - 1F);
                graphics.DrawString(number.ToString(), font, ink, textRect, format);
            }
        }

        /// <summary>Qatlam soni uchun PNG rasm yasaydi va fayl yo'lini qaytaradi.</summary>
        public static string RenderPng(int layers)
        {
            int count = Math.Max(2, layers);
            string folder = Path.Combine(Path.GetTempPath(), "BIM", "pol-chizma");
            Directory.CreateDirectory(folder);

            string path = Path.Combine(folder, "pol-chizma-" + count + ".png");

            // Katta rasm: jadval varag'ida raqamlar aniq ko'rinadi.
            int width = 260;
            int height = 90 + (count * 26);
            const float scale = 2F;

            using Bitmap bitmap = new Bitmap((int)(width * scale), (int)(height * scale));
            bitmap.SetResolution(192F, 192F);

            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Color.White);
            graphics.ScaleTransform(scale, scale);
            Draw(graphics, new RectangleF(0F, 0F, width, height), count);

            bitmap.Save(path, ImageFormat.Png);
            return path;
        }
    }

    /// <summary>Pol qirqimi rasmlarini (ImageType) loyihada yaratadi yoki topadi.
    /// Har bir qatlam soni uchun bitta rasm turi bo'ladi.</summary>
    internal static class FloorDrawingImageTypes
    {
        public static Dictionary<int, ElementId> Ensure(Document doc, IEnumerable<int> layers, bool allowCreate = true)
        {
            Dictionary<int, ElementId> result = new Dictionary<int, ElementId>();

            List<ImageType> existing = new FilteredElementCollector(doc)
                .OfClass(typeof(ImageType))
                .Cast<ImageType>()
                .ToList();

            foreach (int layer in layers.Distinct())
            {
                int count = Math.Max(2, layer);
                string name = "pol-chizma-" + count;

                ImageType? type = existing.FirstOrDefault(item =>
                    string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

                if (!allowCreate)
                {
                    if (type is not null)
                    {
                        result[layer] = type.Id;
                    }

                    continue;
                }

                string path = FloorSectionDrawing.RenderPng(count);
                ImageTypeOptions options = new ImageTypeOptions(path, false, ImageTypeSource.Import);

                if (type is null)
                {
                    type = ImageType.Create(doc, options);
                }
                else
                {
                    // Eski rasm o'rniga yangi (katta) chizmani yuklaymiz.
                    try
                    {
                        type.ReloadFrom(options);
                    }
                    catch (Exception)
                    {
                        // Rasm yangilanmasa, eskisi qoladi.
                    }
                }

                result[layer] = type.Id;
            }

            return result;
        }
    }
}
