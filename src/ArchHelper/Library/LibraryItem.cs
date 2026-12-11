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
    }
}
