using System.Collections.Generic;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash materiallari va ularning qatlamlari.
    /// Qatlamlar tartibi GOST bo'yicha: eng pastki qatlam (asos) birinchi, eng ustki qatlam (ko'rinadigan) oxirgi.
    /// </summary>
    internal static class FinishCatalog
    {
        /// <summary>Bitta pardoz turi: nomi va qatlamlari.</summary>
        public sealed class Finish
        {
            public Finish(string name, params string[] layers)
            {
                Name = name;
                Layers = layers;
            }

            public string Name { get; }

            /// <summary>Qatlamlar: asosdan ustki qatlamga qarab.</summary>
            public string[] Layers { get; }

            public override string ToString() => Name;
        }

        /// <summary>Devor pardozlari.</summary>
        public static readonly Finish[] Walls =
        {
            new Finish("Keramik plitka",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt - beton-kontakt",
                "3. Gidroizolyatsiya - sanuzel uchun (GOST 30547)",
                "4. Plitka kleyi (GOST 31357)",
                "5. Keramik plitka (GOST 6787)",
                "6. Zatirka - fuga (GOST 31357)"),

            new Finish("Emulsiya",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt - chuqur kirish",
                "3. Shpaklyovka - 2 qatlam (GOST 31357)",
                "4. Shlifovka",
                "5. Grunt",
                "6. Emulsiya bo'yoq - 2 qatlam (GOST 28196)"),

            new Finish("Suvoq va kraska",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt",
                "3. Kraska - 2 qatlam (GOST 28196)"),

            new Finish("Dekorativ suvoq",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt",
                "3. Shpaklyovka (GOST 31357)",
                "4. Grunt",
                "5. Dekorativ suvoq"),

            new Finish("Vinil oboy",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt",
                "3. Shpaklyovka (GOST 31357)",
                "4. Grunt",
                "5. Oboy kleyi",
                "6. Vinil oboy (GOST 6810)"),

            new Finish("Gipsokarton",
                "1. Karkas - metall profil",
                "2. Shovqin izolyatsiyasi",
                "3. Gipsokarton (GOST 6266)",
                "4. Shpaklyovka - bo'g'inlar (GOST 31357)",
                "5. Grunt",
                "6. Emulsiya bo'yoq (GOST 28196)"),
        };

        /// <summary>Pol pardozlari.</summary>
        public static readonly Finish[] Floors =
        {
            new Finish("Keramik plitka",
                "1. Styajka - tekislash (GOST 31357)",
                "2. Grunt",
                "3. Gidroizolyatsiya - ho'l xona uchun (GOST 30547)",
                "4. Plitka kleyi (GOST 31357)",
                "5. Keramik plitka (GOST 6787)",
                "6. Zatirka - fuga (GOST 31357)"),

            new Finish("Keratmogranit",
                "1. Styajka (GOST 31357)",
                "2. Grunt",
                "3. Plitka kleyi (GOST 31357)",
                "4. Keramogranit (GOST 6787)",
                "5. Zatirka - fuga (GOST 31357)"),

            new Finish("Laminat",
                "1. Styajka - tekislash (GOST 31357)",
                "2. Grunt",
                "3. Podlojka - 3 mm",
                "4. Laminat (GOST 32304)"),

            new Finish("Linoleum",
                "1. Styajka - tekislash (GOST 31357)",
                "2. Grunt",
                "3. Shpaklyovka (GOST 31357)",
                "4. Linoleum (GOST 7251)"),

            new Finish("Parket",
                "1. Styajka - tekislash (GOST 31357)",
                "2. Grunt",
                "3. Parket kleyi",
                "4. Parket (GOST 862.1)",
                "5. Lak - 2 qatlam"),
        };

        /// <summary>Shift pardozlari.</summary>
        public static readonly Finish[] Ceilings =
        {
            new Finish("Emulsiya",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt",
                "3. Shpaklyovka (GOST 31357)",
                "4. Shlifovka",
                "5. Grunt",
                "6. Emulsiya bo'yoq - 2 qatlam (GOST 28196)"),

            new Finish("Osma shift",
                "1. Karkas - metall profil",
                "2. Shovqin izolyatsiyasi",
                "3. Osma panel (GOST bo'yicha)"),

            new Finish("Gipsokarton",
                "1. Karkas - metall profil",
                "2. Gipsokarton (GOST 6266)",
                "3. Shpaklyovka - bo'g'inlar (GOST 31357)",
                "4. Grunt",
                "5. Emulsiya bo'yoq (GOST 28196)"),

            new Finish("Suvoq va kraska",
                "1. Suvoq - tekislash (GOST 28013)",
                "2. Grunt",
                "3. Kraska - 2 qatlam (GOST 28196)"),
        };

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

        /// <summary>Qatlamlarni matn qilib qaytaradi.</summary>
        public static string LayersText(Finish? finish)
        {
            if (finish is null)
            {
                return "Qatlamlar yo'q.";
            }

            return string.Join("\r\n", finish.Layers);
        }
    }
}
