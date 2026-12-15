using System;
using System.Collections.Generic;
using System.Linq;

namespace ArchHelper.Commands
{
    /// <summary>Jadvaldagi bitta pardoz ustuni: yuza turi va sastavi.</summary>
    internal sealed class FinishMatrixColumn
    {
        /// <summary>Yuza turi: Shift, Devor yoki Pol.</summary>
        public string Surface { get; set; } = string.Empty;

        /// <summary>Pardoz sastavi (qatlamlar zanjiri).</summary>
        public string Finish { get; set; } = string.Empty;

        /// <summary>Xona parametri nomi, masalan "BIM Pol 01".</summary>
        public string Parameter { get; set; } = string.Empty;

        /// <summary>Jadvaldagi ustun sarlavhasi (faqat pardoz sastavi).</summary>
        public string Heading { get; set; } = string.Empty;

        /// <summary>Guruh sarlavhasi: "Shift, m²", "Devor, m²" yoki "Pol, m²".</summary>
        public string Group { get; set; } = string.Empty;
    }

    /// <summary>
    /// "Ichki pardozlash jadvali" ustunlari: har bir xil pardoz sastavi uchun
    /// alohida ustun. Shu sababli turli pardozlar bir katakka qo'shilib ketmaydi.
    /// </summary>
    internal static class FinishMatrix
    {
        public const string Shift = "Shift";

        public const string Wall = "Devor";

        public const string Floor = "Pol";

        /// <summary>Pardoz yozilmagan xona uchun belgi.</summary>
        public const string Empty = "—";

        private const string ShiftLabel = "Shift, m²";

        private const string WallLabel = "Devor, m²";

        private const string FloorLabel = "Pol, m²";

        /// <summary>Xonalardagi barcha xil sastavlar bo'yicha ustunlar tartibi:
        /// avval shift, keyin devor, keyin pol.</summary>
        public static List<FinishMatrixColumn> Columns(IReadOnlyList<FinishRow> rows)
        {
            List<string> shifts = new List<string>();
            List<string> walls = new List<string>();
            List<string> floors = new List<string>();

            foreach (FinishRow row in rows)
            {
                if (row.CeilingArea > 0)
                {
                    Add(shifts, row.CeilingFinish);
                }

                if (row.WallLowerArea > 0)
                {
                    Add(walls, row.WallFinish);
                }

                if (row.WallUpperArea > 0)
                {
                    Add(walls, row.WallUpperFinish);
                }

                if (row.FloorArea > 0)
                {
                    Add(floors, row.FloorFinish);
                }
            }

            List<FinishMatrixColumn> columns = new List<FinishMatrixColumn>();
            AddColumns(columns, Shift, "Shift", ShiftLabel, shifts);
            AddColumns(columns, Wall, "Devor", WallLabel, walls);
            AddColumns(columns, Floor, "Pol", FloorLabel, floors);
            return columns;
        }

        /// <summary>Solishtirish uchun kalit: bo'sh joy yagona belgi bilan almashtiriladi.</summary>
        public static string Key(string? finish)
        {
            string value = (finish ?? string.Empty).Trim();
            return value.Length > 0 ? value : Empty;
        }

        private static void Add(List<string> list, string? finish)
        {
            string key = Key(finish);
            if (!list.Any(item => string.Equals(item, key, StringComparison.CurrentCultureIgnoreCase)))
            {
                list.Add(key);
            }
        }

        private static void AddColumns(List<FinishMatrixColumn> columns, string surface, string code, string label, List<string> finishes)
        {
            for (int index = 0; index < finishes.Count; index++)
            {
                columns.Add(new FinishMatrixColumn
                {
                    Surface = surface,
                    Finish = finishes[index],
                    Parameter = "BIM " + code + " " + (index + 1).ToString("00"),
                    Heading = finishes[index],
                    Group = label,
                });
            }
        }
    }
}
