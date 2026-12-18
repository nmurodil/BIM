using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Eshik va deraza jadvali uchun umumiy parametrlar: material,
    /// 1 dona maydoni va element maydoni (jami).
    /// </summary>
    internal static class OpeningParams
    {
        /// <summary>1 dona maydoni (m²), tur parametri.</summary>
        public const string UnitArea = "BIM m² 1 dona";

        /// <summary>Element maydoni (m²), nusxa parametri.</summary>
        public const string TotalArea = "BIM Jami, m²";

        /// <summary>Material nomi (matn), tur parametri.</summary>
        public const string Material = "BIM Material";

        /// <summary>Jadval bo'limi: "Eshik bloklari" yoki "Deraza bloklari".</summary>
        public const string Kind = "BIM Turi";

        /// <summary>Qisqa nom: "Eshik 960x2080" yoki "Deraza 1470x1760" (tur parametri).</summary>
        public const string Name = "BIM Nomi";

        /// <summary>Qisqa nom boshi: eshik.</summary>
        public const string DoorWord = "Eshik";

        /// <summary>Qisqa nom boshi: deraza.</summary>
        public const string WindowWord = "Deraza";

        /// <summary>Eshik bo'limi sarlavhasi.</summary>
        public const string DoorSection = "Eshik bloklari";

        /// <summary>Deraza bo'limi sarlavhasi.</summary>
        public const string WindowSection = "Deraza bloklari";

        private const string GroupName = "BIM";

        /// <summary>Kenglik parametrining nomlari.</summary>
        private static readonly string[] WidthNames = { "Ширина", "Width" };

        /// <summary>Balandlik parametrining nomlari.</summary>
        private static readonly string[] HeightNames = { "Высота", "Height" };

        private sealed class Item
        {
            public Item(string name, string guid, ForgeTypeId spec, bool isType)
            {
                Name = name;
                Guid = guid;
                Spec = spec;
                IsType = isType;
            }

            public string Name { get; }

            public string Guid { get; }

            public ForgeTypeId Spec { get; }

            public bool IsType { get; }
        }

        private static readonly Item[] Items =
        {
            new Item(Material, "6f2c1d0a-9b31-4a51-8d11-000000000011", SpecTypeId.String.Text, true),
            new Item(UnitArea, "6f2c1d0a-9b31-4a51-8d11-000000000012", SpecTypeId.Area, true),
            new Item(TotalArea, "6f2c1d0a-9b31-4a51-8d11-000000000013", SpecTypeId.Area, false),
            new Item(Kind, "6f2c1d0a-9b31-4a51-8d11-000000000014", SpecTypeId.String.Text, false),
            new Item(Name, "6f2c1d0a-9b31-4a51-8d11-000000000015", SpecTypeId.String.Text, true),
        };

        /// <summary>Loyihadagi barcha eshik va derazalar.</summary>
        public static IEnumerable<Element> All(Document doc)
        {
            BuiltInCategory[] categories = { BuiltInCategory.OST_Doors, BuiltInCategory.OST_Windows };

            foreach (BuiltInCategory category in categories)
            {
                foreach (Element element in new FilteredElementCollector(doc)
                             .OfCategory(category)
                             .WhereElementIsNotElementType())
                {
                    yield return element;
                }
            }
        }

        /// <summary>Parametrlar loyihaga bog'langanmi.</summary>
        public static bool Ready(Document doc)
        {
            Element? sample = All(doc).FirstOrDefault();
            if (sample is null)
            {
                return false;
            }

            foreach (Item item in Items)
            {
                if (sample.LookupParameter(item.Name) is null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Parametrlarni yaratadi va eshik/deraza kategoriyalariga bog'laydi.</summary>
        public static bool Ensure(Document doc, out string note)
        {
            note = string.Empty;

            if (Ready(doc))
            {
                return true;
            }

            Application app = doc.Application;
            string previous = string.Empty;

            try
            {
                previous = app.SharedParametersFilename;
            }
            catch (Exception)
            {
                // Eski sozlama o'qilmadi.
            }

            try
            {
                string path = FinishParams.SharedFilePath();
                if (!File.Exists(path))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                    File.WriteAllText(path, Header);
                }

                app.SharedParametersFilename = path;

                DefinitionFile? file = app.OpenSharedParameterFile();
                if (file is null)
                {
                    note = "Umumiy parametr fayli ochilmadi: " + path;
                    return false;
                }

                DefinitionGroup? group = null;
                foreach (DefinitionGroup candidate in file.Groups)
                {
                    if (candidate.Name == GroupName)
                    {
                        group = candidate;
                        break;
                    }
                }

                group ??= file.Groups.Create(GroupName);

                CategorySet typeCategories = app.Create.NewCategorySet();
                CategorySet instanceCategories = app.Create.NewCategorySet();

                BuiltInCategory[] categories = { BuiltInCategory.OST_Doors, BuiltInCategory.OST_Windows };

                foreach (BuiltInCategory categoryId in categories)
                {
                    Category? category = doc.Settings.Categories.get_Item(categoryId);
                    if (category is null)
                    {
                        continue;
                    }

                    typeCategories.Insert(category);
                    instanceCategories.Insert(category);
                }

                foreach (Item item in Items)
                {
                    Definition? definition = Find(group, item.Name) ?? Create(group, item);
                    if (definition is null || doc.ParameterBindings.Contains(definition))
                    {
                        continue;
                    }

                    Binding binding = item.IsType
                        ? app.Create.NewTypeBinding(typeCategories)
                        : app.Create.NewInstanceBinding(instanceCategories);

                    if (!doc.ParameterBindings.Insert(definition, binding, GroupTypeId.Data))
                    {
                        doc.ParameterBindings.ReInsert(definition, binding, GroupTypeId.Data);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                note = "Parametr yaratilmadi: " + ex.Message;
                return false;
            }
            finally
            {
                try
                {
                    app.SharedParametersFilename = previous;
                }
                catch (Exception)
                {
                    // Sozlamani qaytarish o'xshamasa ham jadval baribir chiqadi.
                }
            }
        }

        /// <summary>
        /// Har bir eshik va derazaga nom, material va maydon qiymatlarini yozadi.
        /// Qaytaradi: maydoni yozilgan elementlar soni.
        /// </summary>
        public static int Write(Document doc)
        {
            int counted = 0;

            foreach (Element element in All(doc))
            {
                ElementType? type = doc.GetElement(element.GetTypeId()) as ElementType;
                Element target = type ?? element;

                (double width, double height) = Measure(element, type);

                if (width > 0 && height > 0)
                {
                    double area = width * height;

                    // Maydon tur parametri: qiymat tiporazmerga yoziladi.
                    // Oynada tahrirlangan element ham qamrab olinadi.
                    SetNumber(target, UnitArea, area);
                    SetNumber(element, UnitArea, area);
                    SetNumber(element, TotalArea, area);
                    counted++;
                }

                // Material faqat bo'sh bo'lsa yoziladi: qo'lda yozilgan matn qoladi.
                string existingMaterial = ReadText(target, Material);
                if (existingMaterial.Length == 0 || existingMaterial == "—")
                {
                    SetText(target, Material, MaterialName(doc, element));
                }

                SetText(target, Name, ShortName(element, width, height));
                SetText(element, Kind, KindName(element));
            }

            return counted;
        }

        /// <summary>Qisqa nom: "Eshik 960x2080". O'lcham millimetrda.</summary>
        public static string ShortName(Element element, double width, double height)
        {
            string word = IsWindow(element) ? WindowWord : DoorWord;

            if (width <= 0 || height <= 0)
            {
                return word;
            }

            return word + " " + Millimeters(width) + "x" + Millimeters(height);
        }

        /// <summary>Element derazami.</summary>
        public static bool IsWindow(Element element)
        {
            try
            {
                return element.Category is not null &&
                       element.Category.BuiltInCategory == BuiltInCategory.OST_Windows;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Parametr matni. Bo'sh bo'lsa bo'sh satr.</summary>
        public static string ReadText(Element element, string name)
        {
            try
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is null || parameter.StorageType != StorageType.String)
                {
                    return string.Empty;
                }

                return (parameter.AsString() ?? string.Empty).Trim();
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Kenglik va balandlik (fut): parametr, keyin geometriya, keyin chegara qutisi.</summary>
        public static (double Width, double Height) Measure(Element element, ElementType? type)
        {
            double width = Length(element, WidthNames, BuiltInParameter.GENERIC_WIDTH, BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH);
            double height = Length(element, HeightNames, BuiltInParameter.GENERIC_HEIGHT, BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.WINDOW_HEIGHT);

            if (type is not null)
            {
                if (width <= 0)
                {
                    width = Length(type, WidthNames, BuiltInParameter.GENERIC_WIDTH, BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH);
                }

                if (height <= 0)
                {
                    height = Length(type, HeightNames, BuiltInParameter.GENERIC_HEIGHT, BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.WINDOW_HEIGHT);
                }
            }

            if (width <= 0 || height <= 0)
            {
                // O'lcham parametri yo'q: markirovka matnidan olinadi ("960x2080").
                (double markWidth, double markHeight) = MarkSize(element, type);

                if (width <= 0 && markWidth > 0)
                {
                    width = markWidth;
                }

                if (height <= 0 && markHeight > 0)
                {
                    height = markHeight;
                }
            }

            if (width > 0 && height > 0)
            {
                return (width, height);
            }

            // O'lcham parametri va markirovka yo'q: oila geometriyasidan o'lchanadi.
            (double geometryWidth, double geometryHeight) = GeometrySize(type ?? element);
            if (geometryWidth <= 0 || geometryHeight <= 0)
            {
                (geometryWidth, geometryHeight) = BoundarySize(element);
            }

            return (width > 0 ? width : geometryWidth, height > 0 ? height : geometryHeight);
        }

        /// <summary>Markirovka matnidagi o'lcham: "960x2080" yoki "1470(870)x1760h".</summary>
        private static (double Width, double Height) MarkSize(Element element, ElementType? type)
        {
            string text = Mark(element);

            if (text.Length == 0 && type is not null)
            {
                text = Mark(type);
            }

            return ParseSize(text);
        }

        private static string Mark(Element element)
        {
            try
            {
                Parameter? parameter = element.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK);
                return parameter is null ? string.Empty : parameter.AsString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Matndagi birinchi ikkita 3-4 xonali son: kenglik va balandlik, mm.</summary>
        private static (double Width, double Height) ParseSize(string text)
        {
            List<int> numbers = new List<int>();
            int index = 0;

            while (index < text.Length)
            {
                if (!char.IsDigit(text[index]))
                {
                    index++;
                    continue;
                }

                int start = index;
                while (index < text.Length && char.IsDigit(text[index]))
                {
                    index++;
                }

                int length = index - start;
                if (length < 3 || length > 4)
                {
                    continue;
                }

                if (int.TryParse(text.Substring(start, length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    numbers.Add(number);
                }

                if (numbers.Count == 2)
                {
                    break;
                }
            }

            if (numbers.Count < 2)
            {
                return (0, 0);
            }

            int width = Math.Min(numbers[0], numbers[1]);
            int height = Math.Max(numbers[0], numbers[1]);

            return (width / 304.8, height / 304.8);
        }

        private static string Millimeters(double feet)
        {
            return Math.Round(feet * 304.8, MidpointRounding.AwayFromZero)
                .ToString("0", CultureInfo.InvariantCulture);
        }

        /// <summary>Oila geometriyasining o'lchami: kenglik X, balandlik Z.</summary>
        private static (double Width, double Height) GeometrySize(Element element)
        {
            try
            {
                List<Solid> solids = new List<Solid>();
                GeometryElement? geometry = element.get_Geometry(new Options());
                if (geometry is null)
                {
                    return (0, 0);
                }

                foreach (GeometryObject item in geometry)
                {
                    Collect(item, solids);
                }

                double minX = double.MaxValue;
                double maxX = double.MinValue;
                double minZ = double.MaxValue;
                double maxZ = double.MinValue;

                foreach (Solid solid in solids)
                {
                    BoundingBoxXYZ? box = solid.GetBoundingBox();
                    if (box is null)
                    {
                        continue;
                    }

                    minX = Math.Min(minX, box.Min.X);
                    maxX = Math.Max(maxX, box.Max.X);
                    minZ = Math.Min(minZ, box.Min.Z);
                    maxZ = Math.Max(maxZ, box.Max.Z);
                }

                if (minX > maxX || minZ > maxZ)
                {
                    return (0, 0);
                }

                return (maxX - minX, maxZ - minZ);
            }
            catch (Exception)
            {
                return (0, 0);
            }
        }

        private static void Collect(GeometryObject item, List<Solid> solids)
        {
            switch (item)
            {
                case Solid solid:
                    solids.Add(solid);
                    break;
                case GeometryInstance instance:
                    GeometryElement? symbol = instance.GetSymbolGeometry();
                    if (symbol is not null)
                    {
                        foreach (GeometryObject child in symbol)
                        {
                            Collect(child, solids);
                        }
                    }
                    break;
                case GeometryElement element:
                    foreach (GeometryObject child in element)
                    {
                        Collect(child, solids);
                    }
                    break;
            }
        }

        /// <summary>Modeldagi chegara qutisi: kenglik X/Y kichigi, balandlik Z.</summary>
        private static (double Width, double Height) BoundarySize(Element element)
        {
            try
            {
                BoundingBoxXYZ? box = element.get_BoundingBox(null);
                if (box is null)
                {
                    return (0, 0);
                }

                double x = box.Max.X - box.Min.X;
                double y = box.Max.Y - box.Min.Y;
                double z = box.Max.Z - box.Min.Z;

                return (Math.Min(x, y), z);
            }
            catch (Exception)
            {
                return (0, 0);
            }
        }

        /// <summary>Jadval bo'limining nomi: eshik yoki deraza.</summary>
        public static string KindName(Element element)
        {
            return IsWindow(element) ? WindowSection : DoorSection;
        }

        /// <summary>Element ma'lumoti: material, kenglik, balandlik (tur bo'yicha).</summary>
        public static (string Material, double Width, double Height) Describe(Document doc, Element element)
        {
            ElementType? type = doc.GetElement(element.GetTypeId()) as ElementType;
            (double width, double height) = Measure(element, type);

            return (MaterialName(doc, element), width, height);
        }

        private static double Length(Element element, string[] names, params BuiltInParameter[] fallbacks)
        {
            foreach (Parameter parameter in element.Parameters)
            {
                if (parameter.StorageType != StorageType.Double || parameter.Definition is null)
                {
                    continue;
                }

                foreach (string name in names)
                {
                    if (string.Equals(parameter.Definition.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        double value = parameter.AsDouble();
                        if (value > 0)
                        {
                            return value;
                        }
                    }
                }
            }

            foreach (BuiltInParameter builtIn in fallbacks)
            {
                Parameter? parameter = element.get_Parameter(builtIn);
                if (parameter is not null && parameter.StorageType == StorageType.Double && parameter.AsDouble() > 0)
                {
                    return parameter.AsDouble();
                }
            }

            return 0;
        }

        /// <summary>Tur materialining nomi: avval turdan, keyin geometriyadan.
        /// Eshik va derazada material ko'pincha qatlamda turadi.</summary>
        private static string MaterialName(Document doc, Element element)
        {
            try
            {
                if (doc.GetElement(element.GetTypeId()) is ElementType type)
                {
                    string name = FirstMaterial(doc, type.GetMaterialIds(false));
                    if (name.Length > 0)
                    {
                        return name;
                    }

                    Parameter? structural = type.get_Parameter(BuiltInParameter.STRUCTURAL_MATERIAL_PARAM);
                    if (structural is not null && structural.StorageType == StorageType.ElementId)
                    {
                        name = MaterialById(doc, structural.AsElementId());
                        if (name.Length > 0)
                        {
                            return name;
                        }
                    }
                }

                return GeometryMaterial(doc, element.get_Geometry(new Options()));
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static string FirstMaterial(Document doc, ICollection<ElementId> ids)
        {
            foreach (ElementId id in ids)
            {
                string name = MaterialById(doc, id);
                if (name.Length > 0)
                {
                    return name;
                }
            }

            return string.Empty;
        }

        private static string MaterialById(Document doc, ElementId id)
        {
            if (id is null || id == ElementId.InvalidElementId)
            {
                return string.Empty;
            }

            Element? material = doc.GetElement(id);
            return material is null ? string.Empty : material.Name;
        }

        private static string GeometryMaterial(Document doc, GeometryElement? geometry)
        {
            if (geometry is null)
            {
                return string.Empty;
            }

            foreach (GeometryObject item in geometry)
            {
                if (item is Solid solid)
                {
                    foreach (Face face in solid.Faces)
                    {
                        string name = MaterialById(doc, face.MaterialElementId);
                        if (name.Length > 0)
                        {
                            return name;
                        }
                    }
                }

                if (item is GeometryInstance instance)
                {
                    string name = GeometryMaterial(doc, instance.GetInstanceGeometry());
                    if (name.Length > 0)
                    {
                        return name;
                    }
                }
            }

            return string.Empty;
        }

        private static void SetText(Element element, string name, string value)
        {
            try
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is null || parameter.IsReadOnly || parameter.StorageType != StorageType.String)
                {
                    return;
                }

                string text = value ?? string.Empty;
                string current = parameter.AsString() ?? string.Empty;

                // Bir xil qiymat qayta yozilmaydi: updater cheksiz chaqirilmaydi.
                if (string.Equals(current, text, StringComparison.Ordinal))
                {
                    return;
                }

                parameter.Set(text);
            }
            catch (Exception)
            {
                // Qiymat yozilmadi.
            }
        }

        private static void SetNumber(Element element, string name, double value)
        {
            try
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is null || parameter.IsReadOnly || parameter.StorageType != StorageType.Double)
                {
                    return;
                }

                // Bir xil qiymat qayta yozilmaydi: updater cheksiz chaqirilmaydi.
                if (Math.Abs(parameter.AsDouble() - value) < 1e-6)
                {
                    return;
                }

                parameter.Set(value);
            }
            catch (Exception)
            {
                // Qiymat yozilmadi.
            }
        }

        private static Definition? Create(DefinitionGroup group, Item item)
        {
            try
            {
                ExternalDefinitionCreationOptions options = new ExternalDefinitionCreationOptions(item.Name, item.Spec)
                {
                    GUID = new Guid(item.Guid),
                    Visible = true,
                    UserModifiable = true,
                    Description = "BIM eshik va deraza jadvali",
                };

                return group.Definitions.Create(options);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Definition? Find(DefinitionGroup group, string name)
        {
            try
            {
                return group.Definitions.get_Item(name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Revit umumiy parametr faylining sarlavhasi.</summary>
        private const string Header =
            "# This is a Revit shared parameter file.\n" +
            "*META\tVERSION\tMINVERSION\n" +
            "META\t2\t1\n" +
            "*GROUP\tID\tNAME\n" +
            "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\n";
    }
    /// <summary>
    /// Eshik va deraza jadvali: bitta multi-kategoriya jadval.
    /// Tepada "Eshik bloklari", pastda "Deraza bloklari".
    /// Bir xil "Маркировка типоразмера" bitta qatorga yig'iladi.
    /// </summary>
    internal static class OpeningScheduleWriter
    {
        /// <summary>Jadval nomi.</summary>
        public const string ScheduleName = "BIM jadvallari - Eshik va deraza jadvali";

        /// <summary>Eski jadval nomlari: yangisi yasalganda o'chiriladi.</summary>
        private static readonly string[] OldNames =
        {
            "BIM jadvallari - Mavjud eshik va romlar",
            "BIM jadvallari - Eshik va derazalar",
            "BIM jadvallari - Eshik bloklari",
            "BIM jadvallari - Deraza bloklari",
        };

        /// <summary>Jadval qayta yasalishi kerakmi: yo'q, eski turdagi yoki eski nomli.</summary>
        public static bool NeedsRebuild(Document doc)
        {
            ViewSchedule? schedule = Find(doc, ScheduleName);
            if (schedule is null)
            {
                return true;
            }

            foreach (string name in OldNames)
            {
                if (Find(doc, name) is not null)
                {
                    return true;
                }
            }

            try
            {
                // Multi-kategoriya jadvalning kategoriyasi bo'lmaydi.
                return schedule.Definition.CategoryId != ElementId.InvalidElementId;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>Qiymatlarni yozadi va bitta Revit jadvalini yaratadi.</summary>
        public static string Create(Document doc, IEnumerable<OpeningRow>? rows = null)
        {
            string note = string.Empty;
            try
            {
                using (Transaction setup = new Transaction(doc, "BIM eshik va deraza parametrlari"))
                {
                    setup.Start();
                    OpeningParams.Ensure(doc, out note);
                    setup.Commit();
                }

                doc.Regenerate();
            }
            catch (Exception ex)
            {
                return "Jadval yaratilmadi: " + ex.Message;
            }

            using Transaction transaction = new Transaction(doc, "BIM eshik va deraza jadvali");

            try
            {
                transaction.Start();

                ApplyMaterial(doc, rows);
                int areas = OpeningParams.Write(doc);

                ViewSchedule schedule = Prepare(doc);

                transaction.Commit();

                string text = "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                              "Satrlar soni: " + (Rows(schedule)?.ToString() ?? "?") + "\n" +
                              "Tepada \"Eshik bloklari\", pastda \"Deraza bloklari\".\n" +
                              "Bir xil \"Маркировка типоразмера\" bitta qatorga yig'ildi.\n" +
                              "Maydon yozildi: " + areas + " ta element.\n\n" +
                              "Project Browser > Schedules/Quantities (Jadvallar) ichida turadi.";

                if (note.Length > 0)
                {
                    text += "\n" + note;
                }

                return text;
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

                return "Jadval yaratilmadi: " + ex.Message;
            }
        }

        /// <summary>Oynada qo'lda yozilgan materialni tiporazmerga yozadi.</summary>
        private static void ApplyMaterial(Document doc, IEnumerable<OpeningRow>? rows)
        {
            if (rows is null)
            {
                return;
            }

            foreach (OpeningRow row in rows)
            {
                string material = row.Material.Trim();
                if (material.Length == 0 || material == "—" || row.TypeIdValue <= 0)
                {
                    continue;
                }

                Element? type = doc.GetElement(new ElementId(row.TypeIdValue));
                if (type is null)
                {
                    continue;
                }

                if (OpeningParams.ReadText(type, OpeningParams.Material) == material)
                {
                    continue;
                }

                try
                {
                    Parameter? parameter = type.LookupParameter(OpeningParams.Material);
                    if (parameter is not null && !parameter.IsReadOnly && parameter.StorageType == StorageType.String)
                    {
                        parameter.Set(material);
                    }
                }
                catch (Exception)
                {
                    // Qiymat yozilmadi.
                }
            }
        }

        private static ViewSchedule Prepare(Document doc)
        {
            Delete(doc, ScheduleName);

            foreach (string name in OldNames)
            {
                Delete(doc, name);
            }

            // Multi-kategoriya jadval: eshik va deraza bir jadvalda turadi.
            ViewSchedule schedule = ViewSchedule.CreateSchedule(doc, ElementId.InvalidElementId);
            schedule.Name = ScheduleName;

            try
            {
                doc.Regenerate();
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham davom etamiz.
            }

            ScheduleDefinition definition = schedule.Definition;
            definition.ShowTitle = true;
            definition.ShowHeaders = true;
            definition.ShowGrandTotal = false;

            ScheduleField? kind = AddNamed(doc, definition, OpeningParams.Kind, "Turi");

            ScheduleField? mark = AddParameter(doc, definition, BuiltInParameter.ALL_MODEL_TYPE_MARK, "№")
                                  ?? AddParameter(doc, definition, BuiltInParameter.ELEM_TYPE_PARAM, "№");

            ScheduleField? material = AddNamed(doc, definition, OpeningParams.Material, "Material");

            // Qisqa nom: "Eshik 960x2080". Parametr yo'q bo'lsa oila nomi qoladi.
            ScheduleField? title = AddNamed(doc, definition, OpeningParams.Name, "Nomlanishi")
                                   ?? AddParameter(doc, definition, BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM, "Nomlanishi")
                                   ?? AddParameter(doc, definition, BuiltInParameter.ELEM_TYPE_PARAM, "Nomlanishi");

            AddCount(doc, definition);

            // Ustunlar tartibi rasmdagidek: Soni, m² 1 dona, Eslatma (jami maydon).
            Display(AddNamed(doc, definition, OpeningParams.UnitArea, "m² 1 dona"), ScheduleFieldDisplayType.Min);
            Display(AddNamed(doc, definition, OpeningParams.TotalArea, "Eslatma, m²"), ScheduleFieldDisplayType.Totals);

            // Guruhlash: bo'lim, keyin markirovka tiporazmer, keyin nomlanishi.
            // Marka bo'sh bo'lsa ham qatorlar tur bo'yicha ajralib turadi.
            Sort(definition, kind, ScheduleSortOrder.Descending, showHeader: true);
            Sort(definition, mark, ScheduleSortOrder.Ascending, showHeader: false);
            Sort(definition, title, ScheduleSortOrder.Ascending, showHeader: false);

            if (kind is not null)
            {
                try
                {
                    kind.IsHidden = true;
                }
                catch (Exception)
                {
                    // Ustun ko'rinib qolsa ham mayli.
                }
            }

            try
            {
                // Bir xil markirovka tiporazmer bitta qatorga yozilsin.
                definition.IsItemized = false;
            }
            catch (Exception)
            {
                // Har bir element alohida satrda qoladi.
            }

            // Faqat eshik va derazalar qolsin. "BIM Turi" har doim to'ldiriladi.
            if (kind is not null)
            {
                try
                {
                    definition.AddFilter(new ScheduleFilter(kind.FieldId, ScheduleFilterType.HasValue));
                }
                catch (Exception)
                {
                    // Filtr qo'yilmadi, jadval baribir chiqadi.
                }
            }

            try
            {
                doc.Regenerate();
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham davom etamiz.
            }

            // Filtr hamma qatorni yashirsa, filtrsiz qoldiramiz.
            if (Rows(schedule) == 0)
            {
                try
                {
                    definition.ClearFilters();
                    doc.Regenerate();
                }
                catch (Exception)
                {
                    // Filtr olib tashlanmadi.
                }
            }

            return schedule;
        }

        /// <summary>Nom bo'yicha jadval.</summary>
        private static ViewSchedule? Find(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static void Delete(Document doc, string name)
        {
            ViewSchedule? existing = Find(doc, name);

            if (existing is null)
            {
                return;
            }

            try
            {
                doc.Delete(existing.Id);
            }
            catch (Exception)
            {
                // Eski jadval o'chmasa, yangisi boshqa nom bilan yasaladi.
            }
        }

        /// <summary>Umumiy parametr ustuni: nomi, keyin parametr id raqami bo'yicha qidiriladi.</summary>
        private static ScheduleField? AddNamed(Document doc, ScheduleDefinition definition, string name, string heading)
        {
            foreach (SchedulableField candidate in definition.GetSchedulableFields())
            {
                string candidateName;

                try
                {
                    candidateName = candidate.GetName(doc);
                }
                catch (Exception)
                {
                    continue;
                }

                if (!string.Equals(candidateName, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ScheduleField? field = Add(definition, candidate, heading);
                if (field is not null)
                {
                    return field;
                }
            }

            // Yangi parametr jadval ro'yxatida hali ko'rinmasa, id raqami bilan qo'shiladi.
            Element? sample = OpeningParams.All(doc).FirstOrDefault();
            Parameter? parameter = sample is null ? null : sample.LookupParameter(name);

            return parameter is null ? null : Add(definition, parameter.Id, heading);
        }

        /// <summary>Tur parametri ustuni (markirovka tiporazmer, nomlanishi).</summary>
        private static ScheduleField? AddParameter(
            Document doc,
            ScheduleDefinition definition,
            BuiltInParameter parameter,
            string heading)
        {
            ElementId id = new ElementId(parameter);

            foreach (SchedulableField candidate in definition.GetSchedulableFields())
            {
                if (candidate.ParameterId != id)
                {
                    continue;
                }

                ScheduleField? field = Add(definition, candidate, heading);
                if (field is not null)
                {
                    return field;
                }
            }

            return Add(definition, id, heading);
        }

        /// <summary>"Soni" ustuni.</summary>
        private static void AddCount(Document doc, ScheduleDefinition definition)
        {
            foreach (SchedulableField candidate in definition.GetSchedulableFields())
            {
                if (candidate.FieldType != ScheduleFieldType.Count)
                {
                    continue;
                }

                if (Add(definition, candidate, "Soni") is not null)
                {
                    return;
                }
            }

            try
            {
                ScheduleField count = definition.AddField(ScheduleFieldType.Count);
                count.ColumnHeading = "Soni";
            }
            catch (Exception)
            {
                // Soni ustuni qo'shilmadi.
            }
        }

        private static ScheduleField? Add(ScheduleDefinition definition, SchedulableField candidate, string heading)
        {
            try
            {
                ScheduleField field = definition.AddField(candidate);
                field.ColumnHeading = heading;
                return field;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static ScheduleField? Add(ScheduleDefinition definition, ElementId parameterId, string heading)
        {
            foreach (ScheduleFieldType type in new[] { ScheduleFieldType.ElementType, ScheduleFieldType.Instance })
            {
                try
                {
                    ScheduleField field = definition.AddField(type, parameterId);
                    field.ColumnHeading = heading;
                    return field;
                }
                catch (Exception)
                {
                    // Keyingi turdagi maydon sinaladi.
                }
            }

            return null;
        }

        /// <summary>Jadvaldagi ma'lumot qatorlari soni. O'qilmasa null.</summary>
        private static int? Rows(ViewSchedule schedule)
        {
            try
            {
                return schedule.GetTableData().GetSectionData(SectionType.Body).NumberOfRows;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Display(ScheduleField? field, ScheduleFieldDisplayType display)
        {
            if (field is null)
            {
                return;
            }

            try
            {
                field.DisplayType = display;
            }
            catch (Exception)
            {
                // Ko'rinish qo'yilmadi.
            }
        }

        private static void Sort(
            ScheduleDefinition definition,
            ScheduleField? field,
            ScheduleSortOrder order,
            bool showHeader)
        {
            if (field is null)
            {
                return;
            }

            try
            {
                ScheduleSortGroupField sort = new ScheduleSortGroupField(field.FieldId, order)
                {
                    ShowHeader = showHeader,
                    ShowBlankLine = false,
                };

                definition.AddSortGroupField(sort);
            }
            catch (Exception)
            {
                try
                {
                    definition.AddSortGroupField(new ScheduleSortGroupField(field.FieldId, order));
                }
                catch (Exception)
                {
                    // Tartib qo'yilmadi.
                }
            }
        }
    }
}
