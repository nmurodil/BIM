using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Foydalanuvchi "Pardozlash" oynasida qo'lda kiritgan sastavlar (devor, pol, shift).
    /// Fayl: %APPDATA%\Autodesk\BIM\custom-finishes.json
    /// Qatlamlar saqlashda katalog tartibida (pastdan yuqoriga) yoziladi.
    /// </summary>
    internal static class CustomFinishStore
    {
        public const string Wall = "wall";
        public const string Floor = "floor";
        public const string Ceiling = "ceiling";

        public sealed class LayerData
        {
            public string Name { get; set; } = string.Empty;

            /// <summary>Qalinlik, mm.</summary>
            public double Thickness { get; set; }
        }

        public sealed class FinishData
        {
            public string Surface { get; set; } = Floor;

            public string Name { get; set; } = string.Empty;

            public List<LayerData> Layers { get; set; } = new List<LayerData>();
        }

        private sealed class FileData
        {
            public List<FinishData> Items { get; set; } = new List<FinishData>();
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private static List<FinishData> _items = Load();

        public static string FilePath()
        {
            string folder = Path.GetDirectoryName(FinishParams.SharedFilePath()) ?? ".";
            return Path.Combine(folder, "custom-finishes.json");
        }

        public static IReadOnlyList<FinishData> All => _items;

        public static IEnumerable<FinishData> Items(string surface)
        {
            return _items.Where(item => string.Equals(item.Surface, surface, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Yangi sastav qo'shadi yoki shu nomli eski sastavni almashtiradi.</summary>
        public static bool Save(FinishData data)
        {
            data.Name = (data.Name ?? string.Empty).Trim();
            data.Layers = (data.Layers ?? new List<LayerData>())
                .Where(layer => !string.IsNullOrWhiteSpace(layer.Name))
                .Select(layer => new LayerData { Name = layer.Name.Trim(), Thickness = Math.Max(0, layer.Thickness) })
                .ToList();

            _items.RemoveAll(item =>
                string.Equals(item.Surface, data.Surface, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.Name, data.Name, StringComparison.CurrentCultureIgnoreCase));

            _items.Add(data);
            return Write();
        }

        public static bool Remove(FinishData data)
        {
            _items.Remove(data);
            return Write();
        }

        private static bool Write()
        {
            try
            {
                string path = FilePath();
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                File.WriteAllText(path, JsonSerializer.Serialize(new FileData { Items = _items }, Options));
                return true;
            }
            catch (Exception)
            {
                // Saqlanmasa ham katalog o'zgarishsiz qoladi.
                return false;
            }
        }

        private static List<FinishData> Load()
        {
            try
            {
                string path = FilePath();
                if (!File.Exists(path))
                {
                    return new List<FinishData>();
                }

                FileData? file = JsonSerializer.Deserialize<FileData>(File.ReadAllText(path));
                return file?.Items ?? new List<FinishData>();
            }
            catch (Exception)
            {
                return new List<FinishData>();
            }
        }

        /// <summary>Saqlangan yozuvni katalogdagi pardoz turiga aylantiradi.</summary>
        public static FinishCatalog.Finish ToFinish(FinishData data)
        {
            FinishCatalog.Layer[] layers = data.Layers
                .Where(layer => !string.IsNullOrWhiteSpace(layer.Name))
                .Select(layer => new FinishCatalog.Layer(layer.Name.Trim(), Math.Max(0, layer.Thickness), "Qo'lda", 0))
                .ToArray();

            return new FinishCatalog.Finish("QO'LDA", (data.Name ?? string.Empty).Trim(), true, "Qo'lda", layers);
        }
    }
}
