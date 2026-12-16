using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Media.Imaging;
using DColor = System.Drawing.Color;
using ImageSource = System.Windows.Media.ImageSource;

namespace ArchHelper
{
    /// <summary>
    /// Ribbon tugmalari va papkalar daraxti uchun rasmlar.
    /// Rasmlar kodda chiziladi, shuning uchun alohida fayl kerak emas.
    /// </summary>
    internal static class RibbonIcons
    {
        /// <summary>Kutubxona: tokchadagi kitoblar.</summary>
        public static ImageSource Library(int size)
        {
            return ToSource(Paint(size, PaintBooks));
        }

        /// <summary>Sheets PDF: varaq va qizil "PDF" yozuvi.</summary>
        public static ImageSource SheetsPdf(int size)
        {
            return ToSource(Paint(size, PaintPage));
        }

        /// <summary>Tartiblash: list va pastga qarab raqamlar tartibi.</summary>
        public static ImageSource Sort(int size)
        {
            return ToSource(Paint(size, PaintSort));
        }

        /// <summary>Listlar jadvali: list va uning qatorlari.</summary>
        public static ImageSource Sheets(int size)
        {
            return ToSource(Paint(size, PaintSheets));
        }

        /// <summary>List qo'shish: list va yashil "+" belgisi.</summary>
        public static ImageSource SheetNew(int size)
        {
            return ToSource(Paint(size, PaintSheetNew));
        }

        /// <summary>Markirovka: ko'k belgi va raqam.</summary>
        public static ImageSource Mark(int size)
        {
            return ToSource(Paint(size, PaintMark));
        }

        /// <summary>Ichki pardozlash: devor va pardoz qatlamlari.</summary>
        public static ImageSource Finish(int size)
        {
            return ToSource(Paint(size, PaintFinish));
        }

        /// <summary>Yangilash: aylana strelka.</summary>
        public static ImageSource Refresh(int size)
        {
            return ToSource(Paint(size, PaintRefresh));
        }

        /// <summary>AI Render: rasm ramkasi, tog'lar va yulduqcha.</summary>
        public static ImageSource AiRender(int size)
        {
            return ToSource(Paint(size, PaintAiRender));
        }

        /// <summary>Qavatlarni sozlash: ustma-ust qavatlar va oraliq o'lchovi.</summary>
        public static ImageSource Levels(int size)
        {
            return ToSource(Paint(size, PaintLevels));
        }

        /// <summary>Papka belgisi. main = true — asosiy (yuqori) papka.</summary>
        public static Bitmap Folder(int size, bool main)
        {
            return Paint(size, (graphics, s) => PaintFolder(graphics, s, main));
        }

        /// <summary>"Hammasi" tuguni uchun belgi.</summary>
        public static Bitmap Hammasi(int size)
        {
            return Paint(size, PaintBooks);
        }

        // ------------------------------------------------------------ chizish

        private static void PaintBooks(Graphics graphics, int size)
        {
            float unit = size / 32F;

            using (SolidBrush background = new SolidBrush(DColor.FromArgb(236, 240, 246)))
            {
                graphics.FillRectangle(background, Round(10 * unit, 4 * unit, 20 * unit, 22 * unit));
            }

            using (SolidBrush blue = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            using (SolidBrush red = new SolidBrush(DColor.FromArgb(226, 87, 76)))
            using (SolidBrush green = new SolidBrush(DColor.FromArgb(79, 164, 91)))
            using (SolidBrush amber = new SolidBrush(DColor.FromArgb(240, 173, 78)))
            {
                graphics.FillRectangle(blue, Round(7 * unit, 8 * unit, 5 * unit, 18 * unit));
                graphics.FillRectangle(red, Round(13 * unit, 11 * unit, 4 * unit, 15 * unit));
                graphics.FillRectangle(green, Round(18 * unit, 6 * unit, 4 * unit, 20 * unit));
                graphics.FillRectangle(amber, Round(23 * unit, 14 * unit, 4 * unit, 12 * unit));
            }

            using (SolidBrush shelf = new SolidBrush(DColor.FromArgb(120, 90, 60)))
            {
                graphics.FillRectangle(shelf, Round(5 * unit, 26 * unit, 24 * unit, 3 * unit));
            }
        }

        private static void PaintPage(Graphics graphics, int size)
        {
            float unit = size / 32F;

            using (SolidBrush page = new SolidBrush(DColor.White))
            using (Pen border = new Pen(DColor.FromArgb(150, 160, 175), Math.Max(1F, unit)))
            {
                graphics.FillRectangle(page, Round(6 * unit, 3 * unit, 20 * unit, 25 * unit));
                graphics.DrawRectangle(border, Round(6 * unit, 3 * unit, 20 * unit, 25 * unit));
            }

            using (SolidBrush fold = new SolidBrush(DColor.FromArgb(205, 213, 224)))
            {
                graphics.FillPolygon(fold, new[]
                {
                    new PointF(19 * unit, 3 * unit),
                    new PointF(26 * unit, 10 * unit),
                    new PointF(19 * unit, 10 * unit),
                });
            }

            using (SolidBrush lines = new SolidBrush(DColor.FromArgb(160, 170, 185)))
            {
                graphics.FillRectangle(lines, Round(9 * unit, 13 * unit, 11 * unit, unit * 1.6F));
                graphics.FillRectangle(lines, Round(9 * unit, 17 * unit, 13 * unit, unit * 1.6F));
                graphics.FillRectangle(lines, Round(9 * unit, 21 * unit, 8 * unit, unit * 1.6F));
            }

            using (SolidBrush band = new SolidBrush(DColor.FromArgb(200, 40, 40)))
            {
                graphics.FillRectangle(band, Round(4 * unit, 24 * unit, 17 * unit, 7 * unit));
            }

            if (size >= 24)
            {
                using (Font font = new Font("Arial", 6.2F * unit, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush white = new SolidBrush(DColor.White))
                using (StringFormat format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                })
                {
                    graphics.DrawString("PDF", font, white, Round(4 * unit, 24 * unit, 17 * unit, 7 * unit), format);
                }
            }
        }

        private static void PaintSort(Graphics graphics, int size)
        {
            float unit = size / 32F;

            // Pastga qarab strelka: tartib
            using (Pen shaft = new Pen(DColor.FromArgb(79, 164, 91), Math.Max(1.4F, 2.2F * unit)))
            {
                shaft.StartCap = LineCap.Round;
                shaft.EndCap = LineCap.Round;
                graphics.DrawLine(shaft, 4 * unit, 6 * unit, 4 * unit, 24 * unit);
            }

            using (SolidBrush head = new SolidBrush(DColor.FromArgb(79, 164, 91)))
            {
                graphics.FillPolygon(head, new[]
                {
                    new PointF(1.5F * unit, 22 * unit),
                    new PointF(6.5F * unit, 22 * unit),
                    new PointF(4 * unit, 28 * unit),
                });
            }

            // Raqamlar turadigan qatorlar
            using (SolidBrush row = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            using (SolidBrush page = new SolidBrush(DColor.FromArgb(236, 240, 246)))
            {
                graphics.FillRectangle(page, Round(9 * unit, 4 * unit, 20 * unit, 22 * unit));
                graphics.FillRectangle(row, Round(12 * unit, 7 * unit, 14 * unit, 3.4F * unit));
                graphics.FillRectangle(row, Round(12 * unit, 14 * unit, 14 * unit, 3.4F * unit));
                graphics.FillRectangle(row, Round(12 * unit, 21 * unit, 14 * unit, 3.4F * unit));
            }
        }

        private static void PaintSheets(Graphics graphics, int size)
        {
            float unit = size / 32F;

            // Orqa list (soya)
            using (SolidBrush back = new SolidBrush(DColor.FromArgb(205, 213, 224)))
            {
                graphics.FillRectangle(back, Round(9 * unit, 5 * unit, 19 * unit, 24 * unit));
            }

            // Old list
            using (SolidBrush page = new SolidBrush(DColor.White))
            using (Pen border = new Pen(DColor.FromArgb(120, 135, 155), Math.Max(1F, unit)))
            {
                RectangleF body = Round(5 * unit, 3 * unit, 19 * unit, 24 * unit);
                graphics.FillRectangle(page, body);
                graphics.DrawRectangle(border, body.X, body.Y, body.Width, body.Height);
            }

            // Jadval sarlavhasi va qatorlari
            using (SolidBrush header = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            using (SolidBrush line = new SolidBrush(DColor.FromArgb(160, 170, 185)))
            {
                graphics.FillRectangle(header, Round(8 * unit, 8 * unit, 13 * unit, 3 * unit));
                graphics.FillRectangle(line, Round(8 * unit, 13 * unit, 13 * unit, unit * 1.4F));
                graphics.FillRectangle(line, Round(8 * unit, 17 * unit, 13 * unit, unit * 1.4F));
                graphics.FillRectangle(line, Round(8 * unit, 21 * unit, 13 * unit, unit * 1.4F));
            }
        }

        private static void PaintSheetNew(Graphics graphics, int size)
        {
            float unit = size / 32F;

            // List
            using (SolidBrush back = new SolidBrush(DColor.FromArgb(205, 213, 224)))
            {
                graphics.FillRectangle(back, Round(9 * unit, 4 * unit, 15 * unit, 20 * unit));
            }

            using (SolidBrush page = new SolidBrush(DColor.White))
            using (Pen border = new Pen(DColor.FromArgb(120, 135, 155), Math.Max(1F, unit)))
            {
                RectangleF body = Round(5 * unit, 2 * unit, 15 * unit, 20 * unit);
                graphics.FillRectangle(page, body);
                graphics.DrawRectangle(border, body.X, body.Y, body.Width, body.Height);
            }

            using (SolidBrush line = new SolidBrush(DColor.FromArgb(160, 170, 185)))
            {
                graphics.FillRectangle(line, Round(8 * unit, 6 * unit, 9 * unit, unit * 1.6F));
                graphics.FillRectangle(line, Round(8 * unit, 10 * unit, 9 * unit, unit * 1.6F));
                graphics.FillRectangle(line, Round(8 * unit, 14 * unit, 6 * unit, unit * 1.6F));
            }

            // Yashil "+": yangi list
            using (SolidBrush plus = new SolidBrush(DColor.FromArgb(79, 164, 91)))
            {
                graphics.FillEllipse(plus, Round(15 * unit, 14 * unit, 16 * unit, 16 * unit));
            }

            using (SolidBrush white = new SolidBrush(DColor.White))
            {
                graphics.FillRectangle(white, Round(22 * unit, 17 * unit, 2 * unit, 10 * unit));
                graphics.FillRectangle(white, Round(18 * unit, 21 * unit, 10 * unit, 2 * unit));
            }
        }

        private static void PaintFinish(Graphics graphics, int size)
        {
            float unit = size / 32F;

            // Devor
            using (SolidBrush wall = new SolidBrush(DColor.FromArgb(226, 230, 236)))
            using (Pen border = new Pen(DColor.FromArgb(150, 160, 175), Math.Max(1F, unit)))
            {
                RectangleF body = Round(6 * unit, 5 * unit, 20 * unit, 24 * unit);
                graphics.FillRectangle(wall, body);
                graphics.DrawRectangle(border, body.X, body.Y, body.Width, body.Height);
            }

            // Pardoz qatlamlari: pol, devor, shift
            using (SolidBrush floor = new SolidBrush(DColor.FromArgb(196, 148, 96)))
            using (SolidBrush wallPaint = new SolidBrush(DColor.FromArgb(120, 160, 205)))
            using (SolidBrush ceiling = new SolidBrush(DColor.FromArgb(240, 240, 240)))
            {
                graphics.FillRectangle(floor, Round(6 * unit, 25 * unit, 20 * unit, 4 * unit));
                graphics.FillRectangle(wallPaint, Round(6 * unit, 9 * unit, 20 * unit, 15 * unit));
                graphics.FillRectangle(ceiling, Round(6 * unit, 5 * unit, 20 * unit, 4 * unit));
            }

            // Rolik izlari
            using (SolidBrush stripe = new SolidBrush(DColor.FromArgb(150, 190, 230)))
            {
                graphics.FillRectangle(stripe, Round(9 * unit, 12 * unit, 14 * unit, unit * 1.6F));
                graphics.FillRectangle(stripe, Round(9 * unit, 16 * unit, 14 * unit, unit * 1.6F));
                graphics.FillRectangle(stripe, Round(9 * unit, 20 * unit, 14 * unit, unit * 1.6F));
            }
        }

        private static void PaintRefresh(Graphics graphics, int size)
        {
            float unit = size / 32F;

            using (Pen arc = new Pen(DColor.FromArgb(47, 111, 208), Math.Max(2F, 3.4F * unit)))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                graphics.DrawArc(arc, Round(5 * unit, 6 * unit, 22 * unit, 22 * unit), 30, 280);
            }

            using (SolidBrush head = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            {
                graphics.FillPolygon(head, new[]
                {
                    new PointF(16 * unit, 1 * unit),
                    new PointF(27 * unit, 8 * unit),
                    new PointF(16 * unit, 13 * unit),
                });
            }
        }

        private static void PaintAiRender(Graphics graphics, int size)
        {
            float unit = size / 32F;
            RectangleF body = Round(4 * unit, 8 * unit, 24 * unit, 20 * unit);

            using (SolidBrush sky = new SolidBrush(DColor.FromArgb(205, 226, 245)))
            using (Pen frame = new Pen(DColor.FromArgb(120, 135, 155), Math.Max(1F, unit)))
            {
                graphics.FillRectangle(sky, body);
                graphics.DrawRectangle(frame, body.X, body.Y, body.Width, body.Height);
            }

            // Tog'lar va quyosh ramka ichida.
            GraphicsState state = graphics.Save();
            graphics.SetClip(body);

            using (SolidBrush sun = new SolidBrush(DColor.FromArgb(248, 190, 80)))
            {
                graphics.FillEllipse(sun, Round(19 * unit, 11 * unit, 5 * unit, 5 * unit));
            }

            using (SolidBrush far = new SolidBrush(DColor.FromArgb(120, 160, 205)))
            using (SolidBrush near = new SolidBrush(DColor.FromArgb(79, 140, 110)))
            {
                graphics.FillPolygon(far, new[]
                {
                    new PointF(6 * unit, 28 * unit),
                    new PointF(15 * unit, 15 * unit),
                    new PointF(24 * unit, 28 * unit),
                });
                graphics.FillPolygon(near, new[]
                {
                    new PointF(12 * unit, 28 * unit),
                    new PointF(21 * unit, 18 * unit),
                    new PointF(30 * unit, 28 * unit),
                });
            }

            graphics.Restore(state);

            using (Pen frame = new Pen(DColor.FromArgb(120, 135, 155), Math.Max(1F, unit)))
            {
                graphics.DrawRectangle(frame, body.X, body.Y, body.Width, body.Height);
            }

            // Yulduqcha: AI belgisi.
            using (SolidBrush star = new SolidBrush(DColor.FromArgb(240, 173, 78)))
            {
                graphics.FillPolygon(star, new[]
                {
                    new PointF(25 * unit, 1 * unit),
                    new PointF(27 * unit, 5.5F * unit),
                    new PointF(31 * unit, 7 * unit),
                    new PointF(27 * unit, 8.5F * unit),
                    new PointF(25 * unit, 13 * unit),
                    new PointF(23 * unit, 8.5F * unit),
                    new PointF(19 * unit, 7 * unit),
                    new PointF(23 * unit, 5.5F * unit),
                });
            }
        }

        private static void PaintLevels(Graphics graphics, int size)
        {
            float unit = size / 32F;

            // Qavat plitalari
            using (SolidBrush slab = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            using (SolidBrush body = new SolidBrush(DColor.FromArgb(232, 237, 244)))
            {
                graphics.FillRectangle(body, Round(11 * unit, 9 * unit, 16 * unit, 15 * unit));
                graphics.FillRectangle(slab, Round(8 * unit, 8 * unit, 21 * unit, 2.6F * unit));
                graphics.FillRectangle(slab, Round(8 * unit, 16 * unit, 21 * unit, 2.6F * unit));
                graphics.FillRectangle(slab, Round(8 * unit, 24 * unit, 21 * unit, 2.6F * unit));
            }

            // Oraliq o'lchovi
            using (Pen arrow = new Pen(DColor.FromArgb(79, 164, 91), Math.Max(1F, 1.8F * unit)))
            {
                arrow.StartCap = LineCap.Round;
                arrow.EndCap = LineCap.Round;
                graphics.DrawLine(arrow, 4 * unit, 9.5F * unit, 4 * unit, 16.5F * unit);
                graphics.DrawLine(arrow, 2.5F * unit, 11 * unit, 4 * unit, 9.5F * unit);
                graphics.DrawLine(arrow, 5.5F * unit, 11 * unit, 4 * unit, 9.5F * unit);
                graphics.DrawLine(arrow, 2.5F * unit, 15 * unit, 4 * unit, 16.5F * unit);
                graphics.DrawLine(arrow, 5.5F * unit, 15 * unit, 4 * unit, 16.5F * unit);
            }
        }

        private static void PaintFolder(Graphics graphics, int size, bool main)
        {
            float unit = size / 16F;

            DColor fill = main ? DColor.FromArgb(59, 125, 216) : DColor.FromArgb(232, 238, 246);
            DColor outline = main ? DColor.FromArgb(40, 88, 160) : DColor.FromArgb(150, 168, 190);
            DColor tab = main ? DColor.FromArgb(88, 148, 226) : DColor.FromArgb(214, 224, 236);

            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (SolidBrush tabBrush = new SolidBrush(tab))
            using (Pen outlinePen = new Pen(outline, Math.Max(1F, size / 16F)))
            {
                RectangleF tabRect = Round(1 * unit, 3 * unit, 6 * unit, 3 * unit);
                RectangleF bodyRect = Round(1 * unit, 5 * unit, 14 * unit, 9 * unit);

                graphics.FillRectangle(tabBrush, tabRect);
                graphics.DrawRectangle(outlinePen, tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height);

                graphics.FillRectangle(fillBrush, bodyRect);
                graphics.DrawRectangle(outlinePen, bodyRect.X, bodyRect.Y, bodyRect.Width, bodyRect.Height);
            }
        }

        private static void PaintMark(Graphics graphics, int size)
        {
            float unit = size / 32F;

            using (SolidBrush fill = new SolidBrush(DColor.FromArgb(47, 111, 208)))
            using (Pen border = new Pen(DColor.FromArgb(30, 70, 140), Math.Max(1F, unit)))
            {
                RectangleF body = Round(6 * unit, 7 * unit, 20 * unit, 18 * unit);
                graphics.FillRectangle(fill, body);
                graphics.DrawRectangle(border, body.X, body.Y, body.Width, body.Height);
            }

            if (size >= 16)
            {
                using (Font font = new Font("Arial", 11F * unit, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush white = new SolidBrush(DColor.White))
                using (StringFormat format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                })
                {
                    graphics.DrawString("1", font, white, Round(6 * unit, 7 * unit, 20 * unit, 18 * unit), format);
                }
            }
        }

        // ------------------------------------------------------------- usullar

        private static Bitmap Paint(int size, Action<Graphics, int> painter)
        {
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                graphics.Clear(DColor.Transparent);
                painter(graphics, size);
            }

            return bitmap;
        }

        private static ImageSource ToSource(Bitmap bitmap)
        {
            using (bitmap)
            using (MemoryStream stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                stream.Position = 0;

                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.StreamSource = stream;
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        private static RectangleF Round(float x, float y, float width, float height)
        {
            return new RectangleF(
                (float)Math.Round(x),
                (float)Math.Round(y),
                (float)Math.Round(width),
                (float)Math.Round(height));
        }
    }
}
