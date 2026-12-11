using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ArchHelper.Library
{
    /// <summary>
    /// .rfa fayli ichidagi tayyor rasmni (preview) o'qiydi.
    /// Revit har saqlaganda 128x128 PNG rasmni fayl ichiga yozadi.
    /// Shu rasmni topib, katta kvadrat rasmga aylantiramiz.
    /// </summary>
    internal static class FamilyThumbnail
    {
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private static string CacheFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BIM", "Thumbs");

        public static Image Load(string familyPath, int size)
        {
            try
            {
                string cacheFile = GetCacheFile(familyPath);

                if (File.Exists(cacheFile))
                {
                    Image? cached = LoadFromFile(cacheFile, size);
                    if (cached != null)
                    {
                        return cached;
                    }
                }

                byte[]? png = ExtractPng(File.ReadAllBytes(familyPath));
                if (png != null)
                {
                    SaveCache(cacheFile, png);

                    using (MemoryStream stream = new MemoryStream(png))
                    using (Image raw = Image.FromStream(stream))
                    {
                        return Fit(raw, size);
                    }
                }
            }
            catch (Exception)
            {
                // Rasm olinmasa, nom bilan bo'sh katak ko'rsatamiz.
            }

            return Placeholder(Path.GetFileNameWithoutExtension(familyPath), size);
        }

        private static Image? LoadFromFile(string path, int size)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream stream = new MemoryStream(bytes))
                using (Image raw = Image.FromStream(stream))
                {
                    return Fit(raw, size);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SaveCache(string cacheFile, byte[] png)
        {
            try
            {
                Directory.CreateDirectory(CacheFolder);
                File.WriteAllBytes(cacheFile, png);
            }
            catch (Exception)
            {
                // Kesh yozilmasa, har safar fayldan o'qiladi.
            }
        }

        private static string GetCacheFile(string familyPath)
        {
            string key = familyPath.ToLowerInvariant() + "|" + File.GetLastWriteTimeUtc(familyPath).Ticks;
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            string name = Convert.ToHexString(hash).Substring(0, 24);
            return Path.Combine(CacheFolder, name + ".png");
        }

        /// <summary>Rasmni oq fonga markazlab, kvadrat qilib kattalashtiradi.</summary>
        private static Image Fit(Image source, int size)
        {
            Bitmap canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                graphics.Clear(Color.White);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.SmoothingMode = SmoothingMode.HighQuality;

                double scale = Math.Min((double)size / source.Width, (double)size / source.Height);
                int width = Math.Max(1, (int)(source.Width * scale));
                int height = Math.Max(1, (int)(source.Height * scale));

                graphics.DrawImage(
                    source,
                    new Rectangle((size - width) / 2, (size - height) / 2, width, height));
            }

            return canvas;
        }

        /// <summary>Rasm topilmasa: bo'sh katak va fayl nomi.</summary>
        private static Image Placeholder(string name, int size)
        {
            Bitmap canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(canvas))
            using (Font font = new Font("Segoe UI", Math.Max(8F, size / 18F), FontStyle.Regular))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(150, 150, 150)))
            using (StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
            })
            {
                graphics.Clear(Color.FromArgb(240, 240, 240));
                graphics.DrawString(
                    "RFA\n" + name,
                    font,
                    brush,
                    new RectangleF(10, 10, size - 20, size - 20),
                    format);
            }

            return canvas;
        }

        /// <summary>
        /// Fayl baytlaridan PNG rasmni ajratib oladi.
        /// .rfa — Windows structured storage fayli, rasm ichida PNG bo'lib turadi.
        /// </summary>
        private static byte[]? ExtractPng(byte[] data)
        {
            for (int start = 0; start + 8 < data.Length; start++)
            {
                if (data[start] != PngSignature[0] || data[start + 1] != PngSignature[1] ||
                    data[start + 2] != PngSignature[2] || data[start + 3] != PngSignature[3])
                {
                    continue;
                }

                int position = start + 8;
                int end = -1;

                while (position + 8 <= data.Length)
                {
                    int length = (data[position] << 24) | (data[position + 1] << 16) |
                                 (data[position + 2] << 8) | data[position + 3];

                    if (length < 0 || length > 20_000_000)
                    {
                        break;
                    }

                    string type = Encoding.ASCII.GetString(data, position + 4, 4);
                    int next = position + 12 + length;

                    if (next > data.Length)
                    {
                        break;
                    }

                    if (type == "IEND")
                    {
                        end = next;
                        break;
                    }

                    if (!IsKnownChunk(type))
                    {
                        break;
                    }

                    position = next;
                }

                if (end > 0)
                {
                    byte[] png = new byte[end - start];
                    Array.Copy(data, start, png, 0, png.Length);
                    return png;
                }
            }

            return null;
        }

        private static bool IsKnownChunk(string type)
        {
            switch (type)
            {
                case "IHDR":
                case "IDAT":
                case "PLTE":
                case "tRNS":
                case "gAMA":
                case "pHYs":
                case "sRGB":
                case "iCCP":
                case "tEXt":
                case "zTXt":
                case "iTXt":
                case "bKGD":
                case "cHRM":
                    return true;
                default:
                    return false;
            }
        }
    }
}
