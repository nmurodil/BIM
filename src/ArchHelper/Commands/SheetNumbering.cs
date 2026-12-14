using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>Bitta list: hozirgi raqami, nomi va yangi raqami.</summary>
    internal sealed class SheetNumberRow
    {
        public long Id { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>Bo'lim: "Раздел проекта" qiymati yoki Sheet Collection nomi.</summary>
        public string Section { get; set; } = string.Empty;

        public string NewNumber { get; set; } = string.Empty;

        /// <summary>Raqami o'zgarmaydigan list (00 — betlik).</summary>
        public bool Kept { get; set; }

        public string State => Kept ? "o'zgarmaydi" : (NewNumber == Number ? "o'zgarmaydi" : "yangi");
    }

    /// <summary>
    /// Listlar raqamini tartiblash.
    /// "00" raqamli list (betlik) o'zgarmaydi; undan keyingi listlar
    /// tanlangan raqamdan boshlab tartib bo'yicha qayta raqamlanadi.
    /// </summary>
    internal static class SheetNumbering
    {
        /// <summary>O'zgarmaydigan list raqami (betlik).</summary>
        public const string KeepNumber = "00";

        /// <summary>Loyihadagi listlarni hozirgi raqami tartibida oladi.</summary>
        public static List<SheetNumberRow> Collect(Document doc)
        {
            string? sectionParameter = SectionParameterName(doc);

            List<SheetNumberRow> rows = Sheets(doc)
                .Select(sheet => new SheetNumberRow
                {
                    Id = sheet.Id.Value,
                    Number = sheet.SheetNumber,
                    Name = sheet.Name,
                    Section = SectionOf(sheet, sectionParameter),
                })
                .ToList();

            rows.Sort((left, right) => CompareNatural(left.Number, right.Number));
            return rows;
        }

        /// <summary>Yangi raqamlarni hisoblaydi. startText: "1", "01", "P-01" kabi.</summary>
        public static string Plan(IReadOnlyList<SheetNumberRow> rows, string startText)
        {
            string text = (startText ?? string.Empty).Trim();

            if (!Split(text, out string prefix, out long start, out int pad, out string suffix))
            {
                return "Birinchi raqam noto'g'ri. Raqam yozing, masalan: 1, 01, A-01.";
            }

            long next = start;

            foreach (SheetNumberRow row in rows)
            {
                if (row.Number.Trim() == KeepNumber)
                {
                    row.Kept = true;
                    row.NewNumber = row.Number;
                    continue;
                }

                row.Kept = false;
                row.NewNumber = prefix +
                                next.ToString(CultureInfo.InvariantCulture).PadLeft(pad, '0') +
                                suffix;
                next++;
            }

            return string.Empty;
        }

        /// <summary>
        /// Keyingi list raqamini oldingi listlarga qarab hisoblaydi.
        /// Eng katta raqamli listdan namuna olinadi: "03" → "04", "A-01" → "A-02".
        /// </summary>
        public static string NextNumber(IReadOnlyList<SheetNumberRow> rows)
        {
            string? source = null;

            foreach (SheetNumberRow row in rows)
            {
                string number = (row.Number ?? string.Empty).Trim();

                // Betlik (00) namuna bo'lmaydi.
                if (number.Length == 0 || number == KeepNumber)
                {
                    continue;
                }

                if (source is null || CompareNatural(number, source) > 0)
                {
                    source = number;
                }
            }

            if (source is null)
            {
                return "01";
            }

            if (!Split(source, out string prefix, out long start, out int pad, out string suffix))
            {
                return source + "-1";
            }

            string digits = (start + 1).ToString(CultureInfo.InvariantCulture);

            if (pad > 0)
            {
                digits = digits.PadLeft(pad, '0');
            }

            return prefix + digits + suffix;
        }

        /// <summary>Loyihadagi bo'limlar (Sheet Collection) nomlari.</summary>
        public static List<string> CollectionNames(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(SheetCollection))
                .Cast<SheetCollection>()
                .Select(collection => collection.Name)
                .Where(name => name.Length > 0)
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>List parametri nomlari: Project Browser shu parametr bo'yicha guruhlaydi.</summary>
        private static readonly string[] SectionParameterNames =
        {
            "Раздел проекта",
            "Sheet Collection",
            "Коллекция листов",
            "Bo'lim",
            "Бўлим",
        };

        /// <summary>
        /// Loyihadagi bo'limlar: "Раздел проекта" parametri qiymatlari va
        /// Sheet Collection nomlari. "AR", "Betlik" kabi guruhlar shu yerdan olinadi.
        /// </summary>
        public static List<string> SectionNames(Document doc)
        {
            List<string> names = new List<string>(CollectionNames(doc));
            string? parameter = SectionParameterName(doc);

            if (parameter is not null)
            {
                foreach (ViewSheet sheet in Sheets(doc))
                {
                    string value = (sheet.LookupParameter(parameter)?.AsString() ?? string.Empty).Trim();

                    if (value.Length > 0 && !names.Contains(value, StringComparer.CurrentCultureIgnoreCase))
                    {
                        names.Add(value);
                    }
                }
            }

            names.Sort((left, right) => string.Compare(left, right, StringComparison.CurrentCultureIgnoreCase));
            return names;
        }

        /// <summary>Listdagi bo'lim parametrini topadi. Yo'q bo'lsa null.</summary>
        public static string? SectionParameterName(Document doc)
        {
            foreach (ViewSheet sheet in Sheets(doc))
            {
                foreach (Parameter parameter in sheet.Parameters)
                {
                    if (parameter.StorageType != StorageType.String || parameter.IsReadOnly)
                    {
                        continue;
                    }

                    string name = parameter.Definition?.Name ?? string.Empty;

                    if (SectionParameterNames.Any(item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        return name;
                    }
                }
            }

            return null;
        }

        private static IEnumerable<ViewSheet> Sheets(Document doc)
        {
            return new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>();
        }

        /// <summary>
        /// Yangi list yasaydi.
        /// templateSheetId: namuna list (oxirgi list). Uning shtampi, bo'limi va
        /// parametrlari olinadi. 0 — list yo'q, bo'sh list yasaladi.
        /// </summary>
        public static string CreateSheet(Document doc, string name, string number, long templateSheetId)
        {
            string sheetName = (name ?? string.Empty).Trim();
            string sheetNumber = (number ?? string.Empty).Trim();

            if (sheetName.Length == 0)
            {
                return "List nomi bo'sh. Nom yozing.";
            }

            if (sheetNumber.Length == 0)
            {
                return "List raqami bo'sh. Raqam yozing.";
            }

            ViewSheet? template = templateSheetId > 0
                ? doc.GetElement(new ElementId(templateSheetId)) as ViewSheet
                : null;

            if (template is not null && string.Equals(template.SheetNumber, sheetNumber, StringComparison.OrdinalIgnoreCase))
            {
                return "Bu raqam band: " + sheetNumber + ". Boshqa raqam yozing.";
            }

            using Transaction transaction = new Transaction(doc, "BIM list qo'shish");

            try
            {
                transaction.Start();

                ElementId titleBlockId = TitleBlock(doc, template);

                if (titleBlockId == ElementId.InvalidElementId)
                {
                    transaction.RollBack();
                    return "Loyihada shtamp (title block) turi yo'q. Shtamp yuklab, qayta urinib ko'ring.";
                }

                ViewSheet sheet = ViewSheet.Create(doc, titleBlockId);
                sheet.SheetNumber = sheetNumber;
                sheet.Name = sheetName;

                // Oxirgi listdan nusxa: bo'lim, parametrlar, shtamp.
                if (template is not null)
                {
                    CopyParameters(template, sheet);

                    if (template.SheetCollectionId != ElementId.InvalidElementId)
                    {
                        sheet.SheetCollectionId = template.SheetCollectionId;
                    }
                }

                transaction.Commit();

                string source = template is null
                    ? string.Empty
                    : "Namuna: " + template.SheetNumber + " — " + template.Name + "\n";

                return "List qo'shildi: " + sheetNumber + " — " + sheetName + "\n" + source +
                       "Project Browser ichida turadi.";
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

                return "List qo'shilmadi: " + ex.Message;
            }
        }

        /// <summary>Namuna listning yoziladigan parametrlarini yangi listga ko'chiradi.</summary>
        private static void CopyParameters(ViewSheet source, ViewSheet target)
        {
            foreach (Parameter parameter in source.Parameters)
            {
                Definition? definition = parameter.Definition;

                if (definition is null || parameter.IsReadOnly)
                {
                    continue;
                }

                string name = definition.Name ?? string.Empty;

                // ElementId parametrlar (shtamp turi, bo'lim) alohida yoziladi:
                // ularni nusxalash xato beradi.
                if (name.Length == 0 || parameter.StorageType == StorageType.ElementId ||
                    name.IndexOf("номер", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("имя", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("number", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("titleblock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("shtamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("штамп", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                Parameter? other = target.get_Parameter(definition) ?? target.LookupParameter(name);

                if (other is null || other.IsReadOnly || other.StorageType != parameter.StorageType)
                {
                    continue;
                }

                try
                {
                    switch (parameter.StorageType)
                    {
                        case StorageType.String:
                            other.Set(parameter.AsString() ?? string.Empty);
                            break;
                        case StorageType.Integer:
                            other.Set(parameter.AsInteger());
                            break;
                        case StorageType.Double:
                            other.Set(parameter.AsDouble());
                            break;
                    }
                }
                catch (Exception)
                {
                    // Ba'zi parametrlar yangi listda yozilmaydi: o'tkazib yuboramiz.
                }
            }
        }

        /// <summary>Bu raqam shu bo'limda bormi.</summary>
        public static bool Taken(Document doc, string number, string section)
        {
            string? sectionParameter = SectionParameterName(doc);

            return Sheets(doc).Any(sheet =>
                string.Equals(sheet.SheetNumber, number, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(SectionOf(sheet, sectionParameter), section, StringComparison.CurrentCultureIgnoreCase));
        }

        /// <summary>Listning bo'limi: avval parametr, keyin Sheet Collection.</summary>
        private static string SectionOf(ViewSheet sheet, string? parameterName)
        {
            string value = parameterName is null
                ? string.Empty
                : (sheet.LookupParameter(parameterName)?.AsString() ?? string.Empty).Trim();

            if (value.Length == 0 && sheet.SheetCollectionId != ElementId.InvalidElementId)
            {
                value = (sheet.Document.GetElement(sheet.SheetCollectionId) as SheetCollection)?.Name ?? string.Empty;
            }

            return value;
        }

        /// <summary>Bo'lim nomi bo'yicha mavjud bo'limni topadi.</summary>
        private static ElementId FindCollection(Document doc, string name)
        {
            if (name.Length == 0)
            {
                return ElementId.InvalidElementId;
            }

            foreach (SheetCollection collection in new FilteredElementCollector(doc).OfClass(typeof(SheetCollection)).Cast<SheetCollection>())
            {
                if (string.Equals(collection.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return collection.Id;
                }
            }

            return ElementId.InvalidElementId;
        }

        /// <summary>
        /// Shtamp turi (TitleBlock type) Id si.
        /// Avval namuna listning shtampi, keyin loyihadagi birinchi shtamp turi.
        /// Topilmasa InvalidElementId.
        /// </summary>
        private static ElementId TitleBlock(Document doc, ViewSheet? template)
        {
            if (template is not null)
            {
                ElementId blockId = template.SheetTitleBlockId;

                if (blockId is not null && blockId != ElementId.InvalidElementId)
                {
                    // Shtamp nusxasi bo'lsa, uning turini olamiz.
                    Element? block = doc.GetElement(blockId);

                    if (block is FamilyInstance instance && IsTitleBlockType(doc, instance.GetTypeId()))
                    {
                        return instance.GetTypeId();
                    }

                    if (IsTitleBlockType(doc, blockId))
                    {
                        return blockId;
                    }
                }
            }

            foreach (ElementId id in new FilteredElementCollector(doc)
                         .OfCategory(BuiltInCategory.OST_TitleBlocks)
                         .WhereElementIsElementType()
                         .ToElementIds())
            {
                if (IsTitleBlockType(doc, id))
                {
                    return id;
                }
            }

            return ElementId.InvalidElementId;
        }

        /// <summary>Id shtamp turiga (TitleBlock type) to'g'ri keladimi.</summary>
        private static bool IsTitleBlockType(Document doc, ElementId? id)
        {
            if (id is null || id == ElementId.InvalidElementId)
            {
                return false;
            }

            Element? element = doc.GetElement(id);

            return element is ElementType &&
                   element.Category is not null &&
                   element.Category.Id == new ElementId(BuiltInCategory.OST_TitleBlocks);
        }

        /// <summary>Raqamlarni Revitga yozadi.</summary>
        public static string Apply(Document doc, IReadOnlyList<SheetNumberRow> rows)
        {
            List<SheetNumberRow> changed = rows
                .Where(row => !row.Kept && row.NewNumber.Length > 0 && row.NewNumber != row.Number)
                .ToList();

            if (changed.Count == 0)
            {
                return "Raqam o'zgarmadi.";
            }

            HashSet<string> taken = new HashSet<string>(
                rows.Select(row => row.Number),
                StringComparer.OrdinalIgnoreCase);

            using Transaction transaction = new Transaction(doc, "BIM listlarni tartiblash");

            try
            {
                transaction.Start();

                // 1) Vaqtinchalik raqam: raqamlar bir-biriga urilib qolmasin.
                for (int index = 0; index < changed.Count; index++)
                {
                    ViewSheet? sheet = Sheet(doc, changed[index]);

                    if (sheet is null)
                    {
                        continue;
                    }

                    string temporary = "BIMTMP" + index;

                    while (taken.Contains(temporary))
                    {
                        temporary += "X";
                    }

                    taken.Add(temporary);
                    sheet.SheetNumber = temporary;
                }

                // 2) Yangi raqam.
                int count = 0;

                foreach (SheetNumberRow row in changed)
                {
                    ViewSheet? sheet = Sheet(doc, row);

                    if (sheet is null)
                    {
                        continue;
                    }

                    sheet.SheetNumber = row.NewNumber;
                    count++;
                }

                transaction.Commit();

                return count + " list qayta raqamlandi.\n" +
                       "\"00\" raqamli list o'zgarmadi.\n" +
                       "Listlar raqam bo'yicha tartibda turadi.";
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

                return "Tartiblanmadi: " + ex.Message;
            }
        }

        private static ViewSheet? Sheet(Document doc, SheetNumberRow row)
        {
            return doc.GetElement(new ElementId(row.Id)) as ViewSheet;
        }

        /// <summary>Matnni prefiks, boshlanish raqami, nol soni va suffiksga bo'ladi.</summary>
        private static bool Split(string text, out string prefix, out long start, out int pad, out string suffix)
        {
            prefix = string.Empty;
            suffix = string.Empty;
            start = 1;
            pad = 0;

            int first = -1;
            int last = -1;

            for (int index = 0; index < text.Length; index++)
            {
                if (char.IsDigit(text[index]))
                {
                    if (first < 0)
                    {
                        first = index;
                    }

                    last = index;
                }
            }

            if (first < 0)
            {
                return false;
            }

            string digits = text.Substring(first, last - first + 1);

            if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out start))
            {
                return false;
            }

            prefix = text.Substring(0, first);
            suffix = text.Substring(last + 1);

            // "1" — nolsiz, "01" — ikki xona, "001" — uch xona.
            pad = digits.Length > 1 && digits[0] == '0' ? digits.Length : 0;
            return true;
        }

        /// <summary>Raqamni tabiiy tartibda solishtiradi: "9" < "10", "A-2" < "A-10".</summary>
        private static int CompareNatural(string left, string right)
        {
            int i = 0;
            int j = 0;

            while (i < left.Length && j < right.Length)
            {
                if (char.IsDigit(left[i]) && char.IsDigit(right[j]))
                {
                    int startLeft = i;
                    int startRight = j;

                    while (i < left.Length && char.IsDigit(left[i]))
                    {
                        i++;
                    }

                    while (j < right.Length && char.IsDigit(right[j]))
                    {
                        j++;
                    }

                    string numberLeft = left.Substring(startLeft, i - startLeft).TrimStart('0');
                    string numberRight = right.Substring(startRight, j - startRight).TrimStart('0');

                    if (numberLeft.Length != numberRight.Length)
                    {
                        return numberLeft.Length - numberRight.Length;
                    }

                    int compare = string.CompareOrdinal(numberLeft, numberRight);

                    if (compare != 0)
                    {
                        return compare;
                    }

                    continue;
                }

                if (left[i] != right[j])
                {
                    return char.ToUpperInvariant(left[i]).CompareTo(char.ToUpperInvariant(right[j]));
                }

                i++;
                j++;
            }

            return (left.Length - i) - (right.Length - j);
        }
    }
}
