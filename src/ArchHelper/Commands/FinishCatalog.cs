using System;
using System.Collections.Generic;
using System.Linq;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash materiallari, ularning qatlamlari va me'yor hujjatlari.
    /// Qatlamlar tartibi GOST bo'yicha: asos (eng pastki) birinchi, ustki (ko'rinadigan) qatlam oxirgi.
    /// Qatlam nomlari ruscha: jadval va spetsifikatsiya rus tilida chiqadi.
    /// Qalinliklar SP 71.13330.2017 va SP 29.13330.2011 talablariga mos olingan.
    /// Sarf — 1 m² uchun o'rtacha qiymat (ishlab chiqaruvchi ko'rsatmasiga qarab farq qiladi).
    /// </summary>
    internal static class FinishCatalog
    {
        /// <summary>Bitta qatlam: nomi, qalinligi, me'yor hujjati va 1 m² ga sarf.</summary>
        public sealed class Layer
        {
            public Layer(string name, double thickness, string norm, double consumption, string unit = "kg/m²")
            {
                Name = name;
                Thickness = thickness;
                Norm = norm;
                Consumption = consumption;
                Unit = unit;
            }

            public string Name { get; }

            /// <summary>Qatlam qalinligi, mm.</summary>
            public double Thickness { get; }

            /// <summary>Me'yor hujjati (GOST yoki SP).</summary>
            public string Norm { get; }

            /// <summary>1 m² ga sarf (Unit birligida).</summary>
            public double Consumption { get; }

            /// <summary>Sarf birligi: kg/m² yoki m²/m².</summary>
            public string Unit { get; }

            public string Line(int index)
            {
                return index.ToString() + ". " + Name + " - " + Thickness.ToString("0.#") + " mm, " +
                       Consumption.ToString("0.##") + " " + Unit + " (" + Norm + ")";
            }
        }

        /// <summary>Bitta pardoz turi: kodi, nomi, qatlamlari va qo'llanish cheklovi.</summary>
        public sealed class Finish
        {
            public Finish(string code, string name, bool wet, string norm, params Layer[] layers)
            {
                Code = code;
                Name = name;
                Wet = wet;
                Norm = norm;
                Layers = layers;
            }

            /// <summary>Jadval va spetsifikatsiya uchun qisqa kod, masalan KER-1.</summary>
            public string Code { get; }

            public string Name { get; }

            /// <summary>Ho'l xonada (sanuzel, oshxona) ishlatsa bo'ladimi.</summary>
            public bool Wet { get; }

            /// <summary>Ish turi bo'yicha asosiy me'yor hujjati.</summary>
            public string Norm { get; }

            /// <summary>Qatlamlar: asosdan ustki qatlamga qarab.</summary>
            public Layer[] Layers { get; }

            /// <summary>Umumiy qalinlik, mm.</summary>
            public double Thickness => Layers.Sum(layer => layer.Thickness);

            /// <summary>1 m² ga ketadigan quruq aralashma va bo'yoq, kg.</summary>
            public double Kilograms => Layers.Where(layer => layer.Unit == "kg/m²").Sum(layer => layer.Consumption);

            /// <summary>1 m² ga ketadigan list, plitka va rulon material, m².</summary>
            public double Squares => Layers.Where(layer => layer.Unit == "m²/m²").Sum(layer => layer.Consumption);

            public string Title => Name + " (" + Code + ")";

            public override string ToString() => Name;
        }

        /// <summary>Xona turi bo'yicha tayyor shablon.</summary>
        public sealed class Preset
        {
            public Preset(string name, string[] keys, double zone, string wallBottom, string wallUpper,
                string floor, string ceiling)
            {
                Name = name;
                Keys = keys;
                Zone = zone;
                WallBottom = wallBottom;
                WallUpper = wallUpper;
                Floor = floor;
                Ceiling = ceiling;
            }

            public string Name { get; }

            /// <summary>Xona nomida uchraydigan kalit so'zlar (o'zbek va rus tilida).</summary>
            public string[] Keys { get; }

            /// <summary>Pastki zona balandligi, m.</summary>
            public double Zone { get; }

            public string WallBottom { get; }

            public string WallUpper { get; }

            public string Floor { get; }

            public string Ceiling { get; }

            public override string ToString() => Name;
        }

        /// <summary>Devor pardozlari (asosiy katalog).</summary>
        private static readonly Finish[] BuiltinWalls =
        {
            // Ho'l zona: shтукатурка + гидроизоляция + плитка.
            new Finish("KER-1", "Keramik plitka", true, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Гидроизоляция", 1.5, "GOST R 72260-2025", 2.0),
                new Layer("Плиточный клей", 5, "GOST 31357-2007", 7.0),
                new Layer("Керамическая плитка", 8, "GOST 13996-2019", 1.03, "m²/m²"),
                new Layer("Затирка для швов", 0.5, "GOST 31357-2007", 0.4)),

            new Finish("KER-2", "Keramogranit", true, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Гидроизоляция", 1.5, "GOST R 72260-2025", 2.0),
                new Layer("Плиточный клей для крупного формата", 7, "GOST 31357-2007", 10.0),
                new Layer("Керамогранит", 10, "GOST 13996-2019", 1.03, "m²/m²"),
                new Layer("Затирка для швов", 0.5, "GOST 31357-2007", 0.4)),

            // Bo'yoq: shтукатурка + шпатлевка (старт/финиш) + краска.
            new Finish("KR-1", "Yuviladigan boyoq", true, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка стартовая", 2, "GOST 31357-2007", 2.4),
                new Layer("Шлифовка", 0.3, "SP 71.13330.2017", 0),
                new Layer("Шпатлевка финишная", 1, "GOST R 58279-2024", 1.2),
                new Layer("Краска моющаяся", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("EMU-1", "Emulsiya", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка стартовая", 2, "GOST 31357-2007", 2.4),
                new Layer("Шлифовка", 0.3, "SP 71.13330.2017", 0),
                new Layer("Шпатлевка финишная", 1, "GOST R 58279-2024", 1.2),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("KR-2", "Suvoq va kraska", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("DEK-1", "Dekorativ suvoq", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка финишная", 1, "GOST R 58279-2024", 1.2),
                new Layer("Декоративная штукатурка", 2, "GOST 31357-2007", 3.0)),

            new Finish("OBO-1", "Vinil oboy", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 15, "GOST 31357-2007", 26),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка стартовая", 2, "GOST 31357-2007", 2.4),
                new Layer("Шлифовка", 0.3, "SP 71.13330.2017", 0),
                new Layer("Шпатлевка финишная", 1, "GOST R 58279-2024", 1.2),
                new Layer("Клей обойный", 0.1, "SP 71.13330.2017", 0.05),
                new Layer("Обои виниловые", 0.5, "GOST 6810-2002", 1.05, "m²/m²")),

            new Finish("GK-1", "Gipsokarton", false, "SP 71.13330.2017",
                new Layer("Каркас из профиля", 30, "SP 71.13330.2017", 3.5),
                new Layer("Минеральная плита", 50, "SP 71.13330.2017", 1.05, "m²/m²"),
                new Layer("Гипсокартонный лист", 12.5, "GOST 6266-97", 1.05, "m²/m²"),
                new Layer("Шпатлевка по стыкам", 1, "GOST R 58279-2024", 0.5),

                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),
        };

        /// <summary>Pol pardozlari (asosiy katalog).</summary>
        private static readonly Finish[] BuiltinFloors =
        {
            new Finish("POL-KER", "Keramik plitka", true, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Гидроизоляция", 1.5, "GOST R 72260-2025", 2.0),
                new Layer("Плиточный клей", 5, "GOST 31357-2007", 7.0),
                new Layer("Керамическая плитка", 9, "GOST 13996-2019", 1.03, "m²/m²"),
                new Layer("Затирка для швов", 0.5, "GOST 31357-2007", 0.4)),

            new Finish("POL-KERG", "Keramogranit", true, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Гидроизоляция", 1.5, "GOST R 72260-2025", 2.0),
                new Layer("Плиточный клей для крупного формата", 7, "GOST 31357-2007", 10.0),
                new Layer("Керамогранит", 10, "GOST 13996-2019", 1.03, "m²/m²"),
                new Layer("Затирка для швов", 0.5, "GOST 31357-2007", 0.4)),

            new Finish("POL-LAM", "Laminat", false, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка выравнивающая", 2, "GOST 31357-2007", 2.4),
                new Layer("Подложка", 3, "SP 29.13330.2011", 1.05, "m²/m²"),
                new Layer("Ламинат", 8, "GOST 32304-2013", 1.05, "m²/m²")),

            new Finish("POL-LIN", "Linoleum", false, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка выравнивающая", 2, "GOST 31357-2007", 2.4),
                new Layer("Клей для линолеума", 0.5, "SP 71.13330.2017", 0.4),
                new Layer("Линолеум", 3, "GOST 7251-2016", 1.05, "m²/m²")),

            new Finish("POL-PAR", "Parket", false, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Фанера", 12, "SP 29.13330.2011", 1.05, "m²/m²"),
                new Layer("Клей паркетный", 1, "SP 71.13330.2017", 1.0),
                new Layer("Паркет", 15, "GOST 862.1-2020", 1.03, "m²/m²"),
                new Layer("Лак паркетный", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("POL-NAL", "Nalivnoy pol", false, "SP 29.13330.2011",
                new Layer("Стяжка ЦПС", 40, "SP 29.13330.2011", 72),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Наливной пол", 3, "GOST 31357-2007", 5.0)),
        };

        /// <summary>Shift pardozlari (asosiy katalog).</summary>
        private static readonly Finish[] BuiltinCeilings =
        {
            new Finish("SHF-EMU", "Emulsiya", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 10, "GOST 31357-2007", 17),
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Шпатлевка стартовая", 2, "GOST 31357-2007", 2.4),
                new Layer("Шлифовка", 0.3, "SP 71.13330.2017", 0),
                new Layer("Шпатлевка финишная", 1, "GOST R 58279-2024", 1.2),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("SHF-OSM", "Osma shift", false, "SP 71.13330.2017",
                new Layer("Каркас подвесного потолка", 60, "SP 71.13330.2017", 3.5),
                new Layer("Потолочная плита", 8, "SP 71.13330.2017", 1.05, "m²/m²")),

            new Finish("SHF-GK", "Gipsokarton", false, "SP 71.13330.2017",
                new Layer("Каркас из профиля", 40, "SP 71.13330.2017", 3.5),
                new Layer("Гипсокартонный лист", 12.5, "GOST 6266-97", 1.05, "m²/m²"),
                new Layer("Шпатлевка по стыкам", 1, "GOST R 58279-2024", 0.5),

                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("SHF-KR", "Suvoq va kraska", false, "SP 71.13330.2017",
                new Layer("Штукатурка ЦПС", 10, "GOST 31357-2007", 17),
                
                new Layer("Грунтовка", 0.2, "SP 71.13330.2017", 0.3),
                new Layer("Краска водоэмульсионная", 0.2, "GOST 35355-2026", 0.3)),

            new Finish("SHF-PVX", "PVX panel", true, "SP 71.13330.2017",
                new Layer("Каркас из профиля", 30, "SP 71.13330.2017", 3.5),
                new Layer("Панель ПВХ", 10, "SP 71.13330.2017", 1.05, "m²/m²")),
        };

        /// <summary>Xona turi bo'yicha shablonlar. Sanuzelda 1.5 m plitka, tepasi yuviladigan boyoq.</summary>
        public static readonly Preset[] Presets =
        {
            new Preset("Sanuzel (1.5 m plitka)",
                new[] { "sanuzel", "vann", "van", "hojat", "tuvalet", "dush", "bath", "shower", "wc", "санузел", "ванн", "туалет", "душ" },
                1.5, "Keramik plitka", "Yuviladigan boyoq", "Keramik plitka", "PVX panel"),

            new Preset("Oshxona (0.6 m fartuk)",
                new[] { "oshxona", "osh", "кухн" },
                0.6, "Keramik plitka", "Yuviladigan boyoq", "Keramogranit", "Emulsiya"),

            new Preset("Yashash xonasi",
                new[] { "yashash", "mehmon", "zal", "living", "гостин", "зал", " living" },
                0, "Emulsiya", "Emulsiya", "Laminat", "Emulsiya"),

            new Preset("Yotoqxona",
                new[] { "yotoq", "bolalar", "спальн", "детск" },
                0, "Vinil oboy", "Vinil oboy", "Laminat", "Emulsiya"),

            new Preset("Koridor",
                new[] { "koridor", "dahliz", "hol", "коридор", "холл", "прихож" },
                0, "Dekorativ suvoq", "Dekorativ suvoq", "Keramogranit", "Emulsiya"),

            new Preset("Ofis",
                new[] { "ofis", "kabinet", "офис", "кабинет" },
                0, "Emulsiya", "Emulsiya", "Linoleum", "Osma shift"),

            new Preset("Texnik xona",
                new[] { "texnik", "ombor", "kran", "щит", "техн", "склад" },
                0, "Suvoq va kraska", "Suvoq va kraska", "Nalivnoy pol", "Suvoq va kraska"),
        };

        /// <summary>Devor pardozlari: asosiy katalog + foydalanuvchi qo'lda kiritgan sastavlar.</summary>
        public static Finish[] Walls { get; private set; } = BuiltinWalls;

        /// <summary>Pol pardozlari: asosiy katalog + foydalanuvchi qo'lda kiritgan sastavlar.</summary>
        public static Finish[] Floors { get; private set; } = BuiltinFloors;

        /// <summary>Shift pardozlari: asosiy katalog + foydalanuvchi qo'lda kiritgan sastavlar.</summary>
        public static Finish[] Ceilings { get; private set; } = BuiltinCeilings;

        static FinishCatalog()
        {
            ReloadCustom();
        }

        /// <summary>Qo'lda kiritilgan sastavlarni katalogga qo'shadi (qayta o'qiladi).</summary>
        public static void ReloadCustom()
        {
            Walls = WithCustom(BuiltinWalls, CustomFinishStore.Wall);
            Floors = WithCustom(BuiltinFloors, CustomFinishStore.Floor);
            Ceilings = WithCustom(BuiltinCeilings, CustomFinishStore.Ceiling);
        }

        private static Finish[] WithCustom(Finish[] builtin, string surface)
        {
            List<Finish> list = new List<Finish>(builtin);

            foreach (CustomFinishStore.FinishData data in CustomFinishStore.Items(surface))
            {
                Finish finish = CustomFinishStore.ToFinish(data);
                if (finish.Layers.Length == 0 || finish.Name.Trim().Length == 0)
                {
                    continue;
                }

                list.RemoveAll(item => string.Equals(item.Name, finish.Name, StringComparison.CurrentCultureIgnoreCase));
                list.Add(finish);
            }

            return list.ToArray();
        }

        /// <summary>Ro'yxatdagi nomlar: combo uchun.</summary>
        public static string[] Names(Finish[] list)
        {
            List<string> names = new List<string>();
            foreach (Finish item in list)
            {
                names.Add(item.Name);
            }

            return names.ToArray();
        }

        /// <summary>Nom bo'yicha pardoz turi. Topilmasa null.</summary>
        public static Finish? Find(Finish[] list, string name)
        {
            foreach (Finish item in list)
            {
                if (item.Name == name)
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Jadval uchun qatlamlar zanjiri: asosdan oxirgi qatlamga qadar, takrorlanmaydi.</summary>
        public static string Chain(Finish? finish)
        {
            if (finish is null)
            {
                return string.Empty;
            }

            List<string> names = new List<string>();

            foreach (Layer layer in finish.Layers)
            {
                string name = LayerName(layer.Name);

                // Shlifovka - ish usuli, material emas.
                if (name.Length == 0 || name == "Shlifovka" || name == "Шлифовка")
                {
                    continue;
                }

                if (names.Any(item => string.Equals(item, name, StringComparison.CurrentCultureIgnoreCase)))
                {
                    continue;
                }

                names.Add(name);
            }

            return string.Join(", ", names);
        }

        /// <summary>Qatlam nomidan qisqa nom: "Шпатлевка стартовая" -> "Шпатлевка стартовая".</summary>
        private static string LayerName(string name)
        {
            int index = name.IndexOf(" - ", StringComparison.Ordinal);
            return (index > 0 ? name.Substring(0, index) : name).Trim();
        }

        /// <summary>Zanjirning oxirgi qatlami: ko'rinadigan material nomi.</summary>
        public static string LastLayer(string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return string.Empty;
            }

            string[] parts = value.Split(',');
            return parts[parts.Length - 1].Trim();
        }

        /// <summary>Jadval matnidan pardoz turini topadi.
        /// Matn qatlamlar zanjiri bo'lsa ham, oddiy nom bo'lsa ham ishlaydi.</summary>
        public static Finish? Resolve(Finish[] list, string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return null;
            }

            Finish? exact = Find(list, value);
            if (exact is not null)
            {
                return exact;
            }

            foreach (Finish item in list)
            {
                if (string.Equals(Chain(item), value, StringComparison.CurrentCultureIgnoreCase))
                {
                    return item;
                }
            }

            // Eski qiymat yoki qo'lda yozilgan matn: oxirgi qatlam nomi bo'yicha.
            // Ruscha zanjirda oxirgi qatlam - materialning o'zi.
            string last = LastLayer(value);

            foreach (Finish item in list)
            {
                if (string.Equals(item.Name, last, StringComparison.CurrentCultureIgnoreCase))
                {
                    return item;
                }

                if (string.Equals(LastLayer(Chain(item)), last, StringComparison.CurrentCultureIgnoreCase))
                {
                    return item;
                }

                foreach (Layer layer in item.Layers)
                {
                    if (string.Equals(LayerName(layer.Name), last, StringComparison.CurrentCultureIgnoreCase))
                    {
                        return item;
                    }
                }
            }

            return null;
        }

        /// <summary>Qatlamlarni o'qish uchun matn qilib qaytaradi.</summary>
        public static string LayersText(Finish? finish)
        {
            if (finish is null)
            {
                return "Qatlamlar yo'q.";
            }

            List<string> lines = new List<string>();
            for (int index = 0; index < finish.Layers.Length; index++)
            {
                lines.Add(finish.Layers[index].Line(index + 1));
            }

            return string.Join("\r\n", lines);
        }

        /// <summary>Jami qalinlik va 1 m² ga sarf.</summary>
        public static string TotalText(Finish? finish)
        {
            if (finish is null)
            {
                return string.Empty;
            }

            string text = "Jami qalinlik " + finish.Thickness.ToString("0.#") + " mm";

            if (finish.Kilograms > 0)
            {
                text += " - " + finish.Kilograms.ToString("0.#") + " kg/m²";
            }

            if (finish.Squares > 0)
            {
                text += " + " + finish.Squares.ToString("0.##") + " m²/m²";
            }

            return text;
        }

        /// <summary>Xona yuzasi uchun material miqdori.</summary>
        public static string QuantityText(Finish? finish, double area)
        {
            if (finish is null || area <= 0)
            {
                return string.Empty;
            }

            string text = "Xona uchun";

            if (finish.Kilograms > 0)
            {
                text += " " + (finish.Kilograms * area).ToString("0.#") + " kg";
            }

            if (finish.Squares > 0)
            {
                text += " + " + (finish.Squares * area).ToString("0.##") + " m²";
            }

            return text;
        }

        /// <summary>Xona nomiga qarab shablon. Topilmasa null.</summary>
        public static Preset? Detect(string roomName)
        {
            string name = (roomName ?? string.Empty).ToLowerInvariant();

            if (name.Length == 0)
            {
                return null;
            }

            foreach (Preset preset in Presets)
            {
                foreach (string key in preset.Keys)
                {
                    if (name.Contains(key.Trim(), StringComparison.Ordinal))
                    {
                        return preset;
                    }
                }
            }

            return null;
        }

        /// <summary>Nom bo'yicha shablon.</summary>
        public static Preset? PresetByName(string name)
        {
            return Presets.FirstOrDefault(preset => preset.Name == name);
        }
    }
}
