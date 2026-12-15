using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ArchHelper.Commands
{
    /// <summary>Pol jadvalining bitta qatori: bitta pol sastavi turi.</summary>
    public sealed class FloorTableRow
    {
        /// <summary>Solishtirish kaliti (xona parametridagi pol sastavi).</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Shu sastavdagi xonalar raqamlari: "3, 4, 5".</summary>
        public string Rooms { get; set; } = string.Empty;

        /// <summary>Shartli belgi: R, KGr kabi.</summary>
        public string Symbol { get; set; } = string.Empty;

        /// <summary>Qatlamlar raqamlari: "1, 2, 3".</summary>
        public string Drawing { get; set; } = string.Empty;

        /// <summary>Ruscha qatlamlar sastavi, raqamlangan.</summary>
        public string Composition { get; set; } = string.Empty;

        /// <summary>Shu sastavdagi barcha xonalarning jami yuzasi, m².</summary>
        public double Area { get; set; }

        /// <summary>Jami yuzani ushlab turgan xona id raqami.</summary>
        public long TotalRoomId { get; set; }

        /// <summary>Qatlamlar soni (chizmada chizish uchun).</summary>
        public int LayerCount { get; set; }

        internal List<string> RoomNumbers { get; } = new List<string>();
    }

    /// <summary>
    /// Pol jadvali: bir xil pol sastavi bo'lgan xonalar bitta qatorga yig'iladi.
    /// Ustunlar: Xonalar, Satx, Chizma, Pol sastavi, Maydon.
    /// </summary>
    internal static class FinishFloorTable
    {
        /// <summary>Xonalar bo'yicha pol sastavlarini yig'adi.</summary>
        public static List<FloorTableRow> Build(IReadOnlyList<FinishRow> rows)
        {
            List<FloorTableRow> table = new List<FloorTableRow>();
            Dictionary<string, FloorTableRow> map =
                new Dictionary<string, FloorTableRow>(StringComparer.CurrentCultureIgnoreCase);

            foreach (FinishRow row in rows)
            {
                if (row.FloorArea <= 0)
                {
                    continue;
                }

                string key = FinishMatrix.Key(row.FloorFinish);
                if (key == FinishMatrix.Empty)
                {
                    continue;
                }

                if (!map.TryGetValue(key, out FloorTableRow? item))
                {
                    FinishCatalog.Finish? finish = FinishCatalog.Resolve(FinishCatalog.Floors, key);
                    item = Create(key, finish);
                    map[key] = item;
                    table.Add(item);
                }

                item.RoomNumbers.Add(row.Number);
                item.Area += row.FloorArea;

                if (item.TotalRoomId == 0)
                {
                    item.TotalRoomId = row.RoomIdValue;
                }
            }

            foreach (FloorTableRow item in table)
            {
                item.Rooms = string.Join(", ", item.RoomNumbers);
            }

            return table
                .OrderBy(item => item.Symbol, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(item => item.Key, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static FloorTableRow Create(string key, FinishCatalog.Finish? finish)
        {
            // Qo'lda kiritilgan sastavda "Существующий пол" bo'lsa, takror qo'shilmaydi.
            bool hasExisting = finish is not null && finish.Layers.Any(layer =>
                layer.Name.IndexOf("уществующ", StringComparison.OrdinalIgnoreCase) >= 0);
            int layers = (finish?.Layers.Length ?? 1) + (hasExisting ? 0 : 1);

            return new FloorTableRow
            {
                Key = key,
                Symbol = Symbol(finish, key),
                Drawing = string.Join(", ", Enumerable.Range(1, Math.Max(1, layers))),
                LayerCount = Math.Max(1, layers),
                Composition = Composition(finish, key, hasExisting),
            };
        }

        /// <summary>Polning shartli belgisi: birinchi harflar (R, KGr, L, P...).</summary>
        private static string Symbol(FinishCatalog.Finish? finish, string key)
        {
            if (finish is not null)
            {
                switch (finish.Code)
                {
                    case "POL-KER":
                        return "K";
                    case "POL-KERG":
                        return "KGr";
                    case "POL-LAM":
                        return "L";
                    case "POL-LIN":
                        return "R";
                    case "POL-PAR":
                        return "P";
                    case "POL-NAL":
                        return "N";
                }

                return Initials(finish.Name);
            }

            return Initials(FinishCatalog.LastLayer(key));
        }

        private static string Initials(string text)
        {
            string result = string.Empty;

            foreach (string word in (text ?? string.Empty).Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.Length == 0 || !char.IsLetter(word[0]))
                {
                    continue;
                }

                result += char.ToUpperInvariant(word[0]);

                if (result.Length >= 3)
                {
                    break;
                }
            }

            return result.Length > 0 ? result : FinishMatrix.Empty;
        }

        /// <summary>Ruscha qatlamlar sastavi: ustki qatlamdan pastki qatlamga, raqamlangan.</summary>
        private static string Composition(FinishCatalog.Finish? finish, string key, bool hasExisting)
        {
            List<string> parts = new List<string>();

            if (finish is null)
            {
                parts.Add("Покрытие – " + key);
            }
            else
            {
                for (int index = finish.Layers.Length - 1; index >= 0; index--)
                {
                    FinishCatalog.Layer layer = finish.Layers[index];
                    string name = parts.Count == 0 ? "Покрытие – " + layer.Name : layer.Name;
                    parts.Add(name + " – " + layer.Thickness.ToString("0.#", CultureInfo.InvariantCulture) + " мм");
                }
            }

            if (!hasExisting)
            {
                parts.Add("Существующий пол, состав");
            }

            // Har bir qatlam alohida qatorda turadi: o'qish oson bo'ladi.
            return string.Join("\r\n", parts.Select((part, index) => (index + 1).ToString() + ". " + part + "."));
        }
    }
}
