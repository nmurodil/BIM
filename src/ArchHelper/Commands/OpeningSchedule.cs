using System;
using System.Collections.Generic;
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

        /// <summary>Eshik bo'limi sarlavhasi.</summary>
        public const string DoorSection = "Eshik bloklari";

        /// <summary>Deraza bo'limi sarlavhasi.</summary>
        public const string WindowSection = "Deraza bloklari";

        private const string GroupName = "BIM";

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

        /// <summary>Har bir eshik va derazaga material va maydon qiymatlarini yozadi.</summary>
        public static void Write(Document doc)
        {
            foreach (Element element in All(doc))
            {
                double width = Length(element, new[] { "Ширина", "Width" }, BuiltInParameter.GENERIC_WIDTH, BuiltInParameter.DOOR_WIDTH);
                double height = Length(element, new[] { "Высота", "Height" }, BuiltInParameter.GENERIC_HEIGHT, BuiltInParameter.DOOR_HEIGHT);

                if (width <= 0 || height <= 0)
                {
                    continue;
                }

                double area = width * height;

                SetNumber(element, UnitArea, area);
                SetNumber(element, TotalArea, area);
                SetText(element, Material, MaterialName(doc, element));
                SetText(element, Kind, KindName(element));
            }
        }

        /// <summary>Jadval bo'limining nomi: eshik yoki deraza.</summary>
        public static string KindName(Element element)
        {
            try
            {
                if (element.Category is not null &&
                    element.Category.BuiltInCategory == BuiltInCategory.OST_Windows)
                {
                    return WindowSection;
                }
            }
            catch (Exception)
            {
                // Kategoriya o'qilmadi.
            }

            return DoorSection;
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

        /// <summary>Tur materialining nomi.</summary>
        private static string MaterialName(Document doc, Element element)
        {
            try
            {
                if (doc.GetElement(element.GetTypeId()) is not ElementType type)
                {
                    return string.Empty;
                }

                foreach (ElementId id in type.GetMaterialIds(false))
                {
                    Element? material = doc.GetElement(id);
                    if (material is not null && material.Name.Length > 0)
                    {
                        return material.Name;
                    }
                }
            }
            catch (Exception)
            {
                // Material o'qilmadi.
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

                parameter.Set(value ?? string.Empty);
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
        public const string ScheduleName = "BIM jadvallari - Eshik va derazalar";

        /// <summary>Eski ikki jadvalning nomlari.</summary>
        private static readonly string[] OldNames =
        {
            "BIM jadvallari - Eshik bloklari",
            "BIM jadvallari - Deraza bloklari",
        };

        /// <summary>Qiymatlarni yozadi va bitta Revit jadvalini yaratadi.</summary>
        public static string Create(Document doc)
        {
            using Transaction transaction = new Transaction(doc, "BIM eshik va deraza jadvali");

            try
            {
                transaction.Start();

                string note;
                OpeningParams.Ensure(doc, out note);
                OpeningParams.Write(doc);

                ViewSchedule schedule = Prepare(doc);

                transaction.Commit();

                string text = "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                              "Tepada \"Eshik bloklari\", pastda \"Deraza bloklari\".\n" +
                              "Bir xil \"Маркировка типоразмера\" bitta qatorga yig'ildi.\n\n" +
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

            Element? sample = OpeningParams.All(doc).FirstOrDefault();

            ScheduleField? kind = AddText(definition, sample, OpeningParams.Kind, "Turi");

            ScheduleField? mark = AddType(definition, sample, BuiltInParameter.ALL_MODEL_TYPE_MARK, "№")
                                  ?? AddType(definition, sample, BuiltInParameter.ELEM_TYPE_PARAM, "№");

            ScheduleField? material = AddText(definition, sample, OpeningParams.Material, "Material");

            ScheduleField? title = AddType(definition, sample, BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM, "Nomlanishi")
                                   ?? AddType(definition, sample, BuiltInParameter.ELEM_TYPE_PARAM, "Nomlanishi");

            try
            {
                ScheduleField count = definition.AddField(ScheduleFieldType.Count);
                count.ColumnHeading = "Soni";
            }
            catch (Exception)
            {
                // Soni ustuni qo'shilmadi.
            }

            Display(AddText(definition, sample, OpeningParams.UnitArea, "m² 1 dona"), ScheduleFieldDisplayType.Min);
            Display(AddText(definition, sample, OpeningParams.TotalArea, "Eslatma, m²"), ScheduleFieldDisplayType.Totals);

            // Guruhlash: avval bo'lim (eshik/deraza), keyin markirovka tiporazmer.
            Sort(definition, kind, ScheduleSortOrder.Descending, showHeader: true);
            Sort(definition, mark, ScheduleSortOrder.Ascending, showHeader: false);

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

            if (material is not null)
            {
                try
                {
                    definition.AddFilter(new ScheduleFilter(material.FieldId, ScheduleFilterType.HasValue));
                }
                catch (Exception)
                {
                    // Filtr qo'yilmadi, jadval baribir chiqadi.
                }
            }

            return schedule;
        }

        private static void Delete(Document doc, string name)
        {
            ViewSchedule? existing = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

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

        /// <summary>Umumiy parametr ustuni (ular har doim nusxa parametri bo'ladi).</summary>
        private static ScheduleField? AddText(ScheduleDefinition definition, Element? sample, string name, string heading)
        {
            Parameter? parameter = sample?.LookupParameter(name);
            return parameter is null ? null : Add(definition, parameter.Id, heading, flexible: false);
        }

        /// <summary>Tur parametri ustuni (markirovka tiporazmer, nomlanishi).</summary>
        private static ScheduleField? AddType(ScheduleDefinition definition, Element? sample, BuiltInParameter builtIn, string heading)
        {
            Parameter? parameter = sample?.get_Parameter(builtIn);
            return parameter is null ? null : Add(definition, parameter.Id, heading, flexible: true);
        }

        private static ScheduleField? Add(ScheduleDefinition definition, ElementId parameterId, string heading, bool flexible)
        {
            try
            {
                ScheduleField field = definition.AddField(ScheduleFieldType.Instance, parameterId);
                field.ColumnHeading = heading;
                return field;
            }
            catch (Exception)
            {
                // Ba'zi parametrlar tur parametri bo'ladi.
            }

            if (!flexible)
            {
                return null;
            }

            try
            {
                ScheduleField field = definition.AddField(ScheduleFieldType.ElementType, parameterId);
                field.ColumnHeading = heading;
                return field;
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
