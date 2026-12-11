namespace ArchHelper.Library
{
    /// <summary>
    /// Kutubxonadagi bitta oila (.rfa) fayli.
    /// </summary>
    internal sealed class LibraryItem
    {
        public LibraryItem(string name, string path, string section)
        {
            Name = name;
            Path = path;
            Section = section;
        }

        public string Name { get; }

        public string Path { get; }

        /// <summary>Papkaning nomi (bo'lim): "Мебель", "Окна" va hokazo.</summary>
        public string Section { get; }

        /// <summary>Faqat oxirgi papka nomi: "Мебель\\Столы" uchun "Столы".</summary>
        public string Folder
        {
            get
            {
                int index = Section.LastIndexOf('\\');
                return index < 0 ? Section : Section.Substring(index + 1);
            }
        }
    }
}
