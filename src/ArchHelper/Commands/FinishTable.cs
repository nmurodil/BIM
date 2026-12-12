using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ArchHelper.Commands
{
    /// <summary>Pardoz turi. Pardoz kodi matnidan aniqlanadi.</summary>
    public enum FinishKind
    {
        Boshqa = 0,
        Suvoq,
        Boyash,
        Gipsokarton,
        Kraxmalovka,
        KeramikPlitka,
        Keramogranit,
        Relin,
        Kachuyuk,
        Baton,
    }

    /// <summary>Jadval ustuni: sarlavha, guruh nomi va kengligi (mm).</summary>
    public class FinishColumn
    {
        public FinishColumn(string key, string header, string group, int widthMm)
        {
            Key = key;
            Header = header;
            Group = group;
            WidthMm = widthMm;
        }

        /// <summary>Ustun kaliti (qiymatlar shu kalit bo'yicha yoziladi).</summary>
        public string Key { get; }

        /// <summary>Ustun sarlavhasi (vertikal yoziladi).</summary>
        public string Header { get; }

        /// <summary>Guruh nomi. Bo'sh bo'lsa ustun guruhga kirmaydi.</summary>
        public string Group { get; }

        /// <summary>Ustun kengligi, mm.</summary>
        public int WidthMm { get; }

        /// <summary>Son ustuni (hisoblanadigan qiymat).</summary>
        public bool Numeric => Key != "no" && Key != "name";

        /// <summary>Sarlavha vertikal yoziladimi.</summary>
        public bool Rotated => Key != "no";
    }

    /// <summary>Jadvalning bitta satri.</summary>
    public class FinishTableRow
    {
        public string No { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public Dictionary<string, double> Values { get; } = new Dictionary<string, double>(StringComparer.Ordinal);

        public double Get(string key)
        {
            return Values.TryGetValue(key, out double value) ? value : 0;
        }
    }

    /// <summary>
    /// Ichki pardozlash jadvali: ustunlar, xona satrlari va "Jami" satri.
    /// Revit API dan mustaqil, shuning uchun oson sinaladi.
    /// </summary>
    public class FinishTable
    {
        public const string Title = "Ichki pardozlash ishlari";

        public const int TitleHeightMm = 12;

        public const int GroupHeightMm = 7;

        public const int HeaderHeightMm = 48;

        public const int RowHeightMm = 7;

        public const int TotalHeightMm = 8;

        private const string Ceiling = "Shift m²";

        private const string Wall = "Devor yoki parda devor m²";

        private const string Floor = "Pol m²";

        private const string Plintus = "Plintus m";

        private const string Otkos = "Otkos m";

        public List<FinishColumn> Columns { get; private set; } = new List<FinishColumn>();

        public List<FinishTableRow> Rows { get; } = new List<FinishTableRow>();

        public FinishTableRow Total { get; private set; } = new FinishTableRow();

        public double WidthMm => Columns.Sum(column => column.WidthMm);

        /// <summary>Jadval ustunlari (rasmdagi ko'rinish bo'yicha).</summary>
        public static List<FinishColumn> CreateColumns()
        {
            return new List<FinishColumn>
            {
                new FinishColumn("no", "№", string.Empty, 10),
                new FinishColumn("name", "Nomi/ishi", string.Empty, 60),

                new FinishColumn("c_total", "Maydon m²", Ceiling, 14),
                new FinishColumn("c_suvoq", "Ustunlar orasidagi suvoq/bo'yalgan", Ceiling, 14),
                new FinishColumn("c_gkl", "Gipsokarton", Ceiling, 13),
                new FinishColumn("c_kraxmal", "Kraxmalovka", Ceiling, 13),
                new FinishColumn("c_other", "Boshqa", Ceiling, 12),

                new FinishColumn("w_suvoq", "Suvoq", Wall, 13),
                new FinishColumn("w_boyash", "Bo'yalgan", Wall, 13),
                new FinishColumn("w_gkl", "Gipsokarton", Wall, 13),
                new FinishColumn("w_keram", "Keramik plitka", Wall, 13),
                new FinishColumn("w_gkl1500", "Devor/ustun gipsokarton h=1500mm", Wall, 14),
                new FinishColumn("w_other", "Boshqa", Wall, 12),

                new FinishColumn("f_keram", "Keramik plitka", Floor, 12),
                new FinishColumn("f_relin", "Relin", Floor, 12),
                new FinishColumn("f_keramogranit", "Keramogranit", Floor, 13),
                new FinishColumn("f_kachuyuk", "Kachuyuk", Floor, 12),
                new FinishColumn("f_baton", "Baton", Floor, 12),
                new FinishColumn("f_other", "Boshqa", Floor, 12),

                new FinishColumn("p_keram", "Plintus keramik plitka h=100mm", Plintus, 14),
                new FinishColumn("p_pvx", "Plintus PVX h=100mm", Plintus, 14),
                new FinishColumn("p_keramogranit", "Plintus keramogranit h=100mm", Plintus, 14),

                new FinishColumn("otkos", "Deraza/eshik ochilish atrofi", Otkos, 16),
            };
        }

        /// <summary>Xonalardan jadval tuzadi.</summary>
        public static FinishTable Build(IReadOnlyList<FinishRow> rows)
        {
            FinishTable table = new FinishTable { Columns = CreateColumns() };

            int index = 0;
            foreach (FinishRow source in rows)
            {
                index++;

                FinishTableRow row = new FinishTableRow
                {
                    No = index.ToString(CultureInfo.CurrentCulture),
                    Name = (source.Number + " " + source.Name).Trim(),
                };

                FinishKind ceiling = Classify(source.CeilingFinish);
                FinishKind wall = Classify(source.WallFinish);
                FinishKind floor = Classify(source.FloorFinish);

                Add(row, "c_total", source.CeilingArea);
                Add(row, CeilingKey(ceiling), source.CeilingArea);
                Add(row, WallKey(wall), source.WallArea);
                Add(row, FloorKey(floor), source.FloorArea);
                Add(row, PlintusKey(floor), source.PlintusLength);
                Add(row, "otkos", source.OtkosLength);

                table.Rows.Add(row);
            }

            FinishTableRow total = new FinishTableRow { No = string.Empty, Name = "Jami" };
            foreach (FinishColumn column in table.Columns.Where(column => column.Numeric))
            {
                total.Values[column.Key] = table.Rows.Sum(row => row.Get(column.Key));
            }

            table.Total = total;
            return table;
        }

        /// <summary>Jadval mazmunining imzosi (o'zgarganini bilish uchun).</summary>
        public string Signature()
        {
            StringBuilder text = new StringBuilder(Title);

            foreach (FinishTableRow row in Rows.Concat(new[] { Total }))
            {
                text.Append('|').Append(row.No).Append('|').Append(row.Name);
                foreach (FinishColumn column in Columns.Where(column => column.Numeric))
                {
                    text.Append('|').Append(row.Get(column.Key).ToString("0.###", CultureInfo.InvariantCulture));
                }
            }

            return text.ToString();
        }

        /// <summary>Bo'sh katak bo'sh qoladi, son 0.00 ko'rinishida yoziladi.</summary>
        public static string Format(double value)
        {
            return value > 0.0001 ? value.ToString("0.00", CultureInfo.CurrentCulture) : string.Empty;
        }

        // ------------------------------------------------------------------ kodlar

        /// <summary>Pardoz kodini turga ajratadi (rus, o'zbek va ingliz so'zlari).</summary>
        public static FinishKind Classify(string? finish)
        {
            string text = (finish ?? string.Empty).Trim().ToLowerInvariant();
            if (text.Length == 0)
            {
                return FinishKind.Boshqa;
            }

            if (Has(text, "керамогранит", "keramogranit"))
            {
                return FinishKind.Keramogranit;
            }

            if (Has(text, "керам", "keramik", "плитк", "plitka", "кафел", "kafel"))
            {
                return FinishKind.KeramikPlitka;
            }

            if (Has(text, "гипсокартон", "гкл", "gipsokarton", "gipsokardon", "drywall"))
            {
                return FinishKind.Gipsokarton;
            }

            if (Has(text, "крахмал", "kraxmal"))
            {
                return FinishKind.Kraxmalovka;
            }

            if (Has(text, "релин", "relin", "линолеум", "linoleum", "лвт"))
            {
                return FinishKind.Relin;
            }

            if (Has(text, "каучук", "kachuyuk", "kauchuk"))
            {
                return FinishKind.Kachuyuk;
            }

            if (Has(text, "бетон", "baton", "beton"))
            {
                return FinishKind.Baton;
            }

            if (Has(text, "окрас", "краск", "bo'y", "boya", "paint", "эмал", "emal"))
            {
                return FinishKind.Boyash;
            }

            if (Has(text, "штукатур", "шпакл", "сувоq", "suvoq", "plaster", "putty"))
            {
                return FinishKind.Suvoq;
            }

            return FinishKind.Boshqa;
        }

        private static bool Has(string text, params string[] words)
        {
            foreach (string word in words)
            {
                if (text.Contains(word, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Add(FinishTableRow row, string key, double value)
        {
            if (value <= 0)
            {
                return;
            }

            row.Values[key] = row.Get(key) + value;
        }

        private static string CeilingKey(FinishKind kind)
        {
            return kind switch
            {
                FinishKind.Suvoq => "c_suvoq",
                FinishKind.Boyash => "c_suvoq",
                FinishKind.Gipsokarton => "c_gkl",
                FinishKind.Kraxmalovka => "c_kraxmal",
                _ => "c_other",
            };
        }

        private static string WallKey(FinishKind kind)
        {
            return kind switch
            {
                FinishKind.Suvoq => "w_suvoq",
                FinishKind.Boyash => "w_boyash",
                FinishKind.Gipsokarton => "w_gkl",
                FinishKind.KeramikPlitka => "w_keram",
                _ => "w_other",
            };
        }

        private static string FloorKey(FinishKind kind)
        {
            return kind switch
            {
                FinishKind.KeramikPlitka => "f_keram",
                FinishKind.Relin => "f_relin",
                FinishKind.Keramogranit => "f_keramogranit",
                FinishKind.Kachuyuk => "f_kachuyuk",
                FinishKind.Baton => "f_baton",
                _ => "f_other",
            };
        }

        private static string PlintusKey(FinishKind kind)
        {
            return kind switch
            {
                FinishKind.KeramikPlitka => "p_keram",
                FinishKind.Keramogranit => "p_keramogranit",
                _ => "p_pvx",
            };
        }
    }

    /// <summary>Jadvaldagi chiziq (mm).</summary>
    public class TableLine
    {
        public double X1 { get; set; }

        public double Y1 { get; set; }

        public double X2 { get; set; }

        public double Y2 { get; set; }
    }

    /// <summary>Jadvaldagi yozuv. X, Y — yozuv markazi (mm, chapdan va yuqoridan).</summary>
    public class TableText
    {
        public string Text { get; set; } = string.Empty;

        public double X { get; set; }

        public double Y { get; set; }

        public double SizeMm { get; set; } = 2.5;

        public bool Rotated { get; set; }

        public bool Bold { get; set; }

        public bool Italic { get; set; }
    }

    /// <summary>Jadval chizmasi: chiziqlar va yozuvlar to'plami.</summary>
    public class TableDrawing
    {
        public double WidthMm { get; set; }

        public double HeightMm { get; set; }

        public List<TableLine> Lines { get; } = new List<TableLine>();

        public List<TableText> Texts { get; } = new List<TableText>();
    }

    /// <summary>Jadvalni mm o'lchamda chizadi. Revit API dan mustaqil.</summary>
    public static class FinishTableLayout
    {
        public static TableDrawing Build(FinishTable table)
        {
            TableDrawing drawing = new TableDrawing();

            double width = table.WidthMm;
            drawing.WidthMm = width;

            double titleTop = 0;
            double titleBottom = FinishTable.TitleHeightMm;
            double groupBottom = titleBottom + FinishTable.GroupHeightMm;
            double headerBottom = groupBottom + FinishTable.HeaderHeightMm;
            double rowsBottom = headerBottom + (table.Rows.Count * FinishTable.RowHeightMm);
            double totalBottom = rowsBottom + FinishTable.TotalHeightMm;

            drawing.HeightMm = totalBottom;

            // Tashqi chegara.
            Line(drawing, 0, titleTop, width, titleTop);
            Line(drawing, 0, titleBottom, width, titleBottom);
            Line(drawing, 0, totalBottom, width, totalBottom);

            double groupStart = table.Columns
                .Where(column => !column.Numeric)
                .Sum(column => column.WidthMm);

            Line(drawing, groupStart, groupBottom, width, groupBottom);
            Line(drawing, 0, headerBottom, width, headerBottom);

            // Ustun chegaralari.
            double x = 0;
            for (int index = 0; index < table.Columns.Count; index++)
            {
                FinishColumn column = table.Columns[index];
                FinishColumn? next = index + 1 < table.Columns.Count ? table.Columns[index + 1] : null;

                if (x > 0)
                {
                    bool insideGroup = next is not null &&
                                       column.Group.Length > 0 &&
                                       column.Group == next.Group;

                    VLine(drawing, x, insideGroup ? groupBottom : titleBottom, totalBottom);
                }

                x += column.WidthMm;
            }

            VLine(drawing, 0, titleTop, totalBottom);
            VLine(drawing, width, titleTop, totalBottom);

            // Satr chegaralari.
            for (int index = 1; index < table.Rows.Count; index++)
            {
                double y = headerBottom + (index * FinishTable.RowHeightMm);
                Line(drawing, 0, y, width, y);
            }

            Line(drawing, 0, rowsBottom, width, rowsBottom);

            // Sarlavha.
            Text(drawing, FinishTable.Title, width / 2, (titleTop + titleBottom) / 2, 5, false, true, false);

            // Guruh nomlari.
            double groupX = groupStart;
            foreach (IGrouping<string, FinishColumn> group in table.Columns
                         .Where(column => column.Group.Length > 0)
                         .GroupBy(column => column.Group))
            {
                double start = groupX;
                double groupWidth = group.Sum(column => column.WidthMm);
                Text(drawing, group.Key, start + (groupWidth / 2), (titleBottom + groupBottom) / 2, 2.5, false, false, false);
                groupX += groupWidth;
            }

            // Ustun sarlavhalari.
            x = 0;
            foreach (FinishColumn column in table.Columns)
            {
                double center = x + (column.WidthMm / 2.0);

                if (column.Key == "no")
                {
                    Text(drawing, column.Header, center, (groupBottom + headerBottom) / 2, 2.5, false, false, false);
                }
                else if (column.Key == "name")
                {
                    Text(drawing, column.Header, center, (titleBottom + headerBottom) / 2, 2.5, false, false, true);
                }
                else
                {
                    Text(drawing, column.Header, center, (groupBottom + headerBottom) / 2, 2.5, false, false, true);
                }

                x += column.WidthMm;
            }

            // Xona satrlari.
            double noWidth = table.Columns[0].WidthMm;
            double nameWidth = table.Columns[1].WidthMm;

            for (int index = 0; index < table.Rows.Count; index++)
            {
                FinishTableRow row = table.Rows[index];
                double y = headerBottom + (index * FinishTable.RowHeightMm) + (FinishTable.RowHeightMm / 2.0);

                Text(drawing, row.No, noWidth / 2, y, 2.5, false, false, false);
                Text(drawing, row.Name, noWidth + (nameWidth / 2), y, 2.5, false, false, false);

                double cellX = noWidth + nameWidth;
                foreach (FinishColumn column in table.Columns.Where(column => column.Numeric))
                {
                    Text(drawing, FinishTable.Format(row.Get(column.Key)), cellX + (column.WidthMm / 2.0), y, 2.5, false, false, false);
                    cellX += column.WidthMm;
                }
            }

            // Jami satri.
            double totalY = rowsBottom + (FinishTable.TotalHeightMm / 2.0);
            Text(drawing, table.Total.Name, noWidth + (nameWidth / 2), totalY, 2.5, false, true, false);

            double totalX = noWidth + nameWidth;
            foreach (FinishColumn column in table.Columns.Where(column => column.Numeric))
            {
                Text(drawing, FinishTable.Format(table.Total.Get(column.Key)), totalX + (column.WidthMm / 2.0), totalY, 2.5, false, true, false);
                totalX += column.WidthMm;
            }

            return drawing;
        }

        private static void Line(TableDrawing drawing, double x1, double y1, double x2, double y2)
        {
            drawing.Lines.Add(new TableLine { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2 });
        }

        private static void VLine(TableDrawing drawing, double x, double y1, double y2)
        {
            drawing.Lines.Add(new TableLine { X1 = x, Y1 = y1, X2 = x, Y2 = y2 });
        }

        private static void Text(TableDrawing drawing, string text, double x, double y, double sizeMm, bool bold, bool italic, bool rotated)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            drawing.Texts.Add(new TableText
            {
                Text = text,
                X = x,
                Y = y,
                SizeMm = sizeMm,
                Bold = bold,
                Italic = italic,
                Rotated = rotated,
            });
        }
    }
}
