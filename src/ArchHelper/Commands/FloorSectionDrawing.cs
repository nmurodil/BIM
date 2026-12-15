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
            float width = Math.Min(56F, Math.Max(36F, bounds.Width * 0.42F));
            float left = bounds.Left + ((bounds.Width - width) / 2F);
            float bottom = bounds.Bottom - 5F;
            float space = 11F;
            float sectionHeight = 30F;

            if (bounds.Height < (count * space) + sectionHeight + 12F)
            {
                sectionHeight = Math.Max(14F, bounds.Height - (count * space) - 12F);
            }

            float top = bottom - sectionHeight;
            float center = left + (width / 2F);

            using Pen edge = new Pen(Color.FromArgb(55, 60, 70), 1F);
            using Pen thin = new Pen(Color.FromArgb(90, 95, 105), 1F);

            float baseHeight = Math.Max(6F, sectionHeight * 0.30F);
            float coverHeight = Math.Max(3F, Math.Min(5F, sectionHeight * 0.14F));
            float baseTop = bottom - baseHeight;
            float coverBottom = Math.Min(top + coverHeight, baseTop);

            // Eng pastki qavat: mavjud pol plitasi (shtrixli).
            RectangleF baseRect = new RectangleF(left, baseTop, width, baseHeight);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(206, 206, 206)))
            {
                graphics.FillRectangle(fill, baseRect);
            }

            using (Pen hatch = new Pen(Color.FromArgb(110, 110, 110), 1F))
            {
                Region old = graphics.Clip;
                graphics.SetClip(baseRect);

                for (float hatchX = baseRect.Left - baseRect.Height; hatchX < baseRect.Right; hatchX += 4F)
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
                int row = 0;
                for (float y = middleRect.Top + 3F; y < middleRect.Bottom - 1F; y += 4F, row++)
                {
                    for (float dotX = middleRect.Left + (row % 2 == 0 ? 3F : 5F); dotX < middleRect.Right - 1F; dotX += 4F)
                    {
                        graphics.FillRectangle(speck, dotX, y, 1.2F, 1.2F);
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
            PointF[] zigzag =
            {
                new PointF(center - 5F, bottom),
                new PointF(center - 1F, bottom - 3F),
                new PointF(center + 2F, bottom - 0.5F),
                new PointF(center + 5F, bottom - 3F),
            };
            graphics.DrawLines(edge, zigzag);

            // Vertikal strelka: raqamlar 1 dan N gacha tepaga qarab.
            float room = top - bounds.Top - 12F;
            float step = count > 1 ? Math.Clamp(room / (count - 1), 6F, 11F) : 11F;
            float tickY = top - 7F;
            float topTick = tickY - (step * (count - 1));
            float x = center;

            using Font font = new Font("Segoe UI", step >= 9F ? 7.5F : 6.5F, FontStyle.Regular);
            using SolidBrush ink = new SolidBrush(Color.FromArgb(25, 30, 40));
            using SolidBrush paper = new SolidBrush(Color.White);
            using StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };

            graphics.DrawLine(thin, x, topTick, x, top - 1F);

            for (int number = 1; number <= count; number++)
            {
                float y = tickY - (step * (number - 1));
                graphics.DrawLine(edge, x - 7F, y, x + 7F, y);

                RectangleF textRect = new RectangleF(x - 7F, y - step, 14F, step);
                graphics.FillRectangle(paper, textRect);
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

            int width = 170;
            int height = 24 + (count * 15);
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

                if (type is null)
                {
                    if (!allowCreate)
                    {
                        continue;
                    }

                    string path = FloorSectionDrawing.RenderPng(count);
                    ImageTypeOptions options = new ImageTypeOptions(path, false, ImageTypeSource.Import);
                    type = ImageType.Create(doc, options);
                }

                result[layer] = type.Id;
            }

            return result;
        }
    }
}
