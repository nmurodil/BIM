using System;
using System.IO;

namespace ArchHelper.Library
{
    /// <summary>
    /// Kutubxona papkasini eslab qoladi: %LOCALAPPDATA%\BIM\library.txt
    /// </summary>
    internal static class LibrarySettings
    {
        private static string SettingsFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BIM");

        private static string SettingsFile => Path.Combine(SettingsFolder, "library.txt");

        public static string DefaultFolder
        {
            get
            {
                try
                {
                    if (File.Exists(SettingsFile))
                    {
                        string saved = File.ReadAllText(SettingsFile).Trim();
                        if (saved.Length > 0 && Directory.Exists(saved))
                        {
                            return saved;
                        }
                    }
                }
                catch (Exception)
                {
                    // Sozlama o'qilmasa, standart papkaga qaytamiz.
                }

                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string ssLibrary = Path.Combine(documents, "SSRevit_Library");
                return Directory.Exists(ssLibrary) ? ssLibrary : documents;
            }
        }

        public static void Save(string folder)
        {
            try
            {
                Directory.CreateDirectory(SettingsFolder);
                File.WriteAllText(SettingsFile, folder);
            }
            catch (Exception)
            {
                // Yozilmasa ham kutubxona ishlayveradi.
            }
        }
    }
}
