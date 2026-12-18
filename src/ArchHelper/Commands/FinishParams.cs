using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvali ustunlari uchun xona parametrlari.
    /// Parametrlar loyihaga bir marta qo'shiladi, keyin faqat qiymatlari yoziladi.
    /// Shu sababli Revit jadvali (schedule) model o'zgarganda o'zi yangilanadi.
    /// </summary>
    internal static class FinishParams
    {
        /// <summary>Devor pardoz kodi (matn).</summary>
        public const string WallKind = "BIM Devor";

        /// <summary>Devor yuzasi (m²).</summary>
        public const string WallArea = "BIM Devor yuzasi";

        /// <summary>Pol pardoz kodi (matn).</summary>
        public const string FloorKind = "BIM Pol";

        /// <summary>Pol yuzasi (m²).</summary>
        public const string FloorArea = "BIM Pol yuzasi";

        /// <summary>Plintus uzunligi (m).</summary>
        public const string Plintus = "BIM Plintus";

        /// <summary>Otkos uzunligi (m).</summary>
        public const string Otkos = "BIM Otkos";

        /// <summary>Devorning yuqori zonasi pardoz kodi (matn).</summary>
        public const string WallUpper = "BIM Devor yuqori";

        /// <summary>Devorning pastki zonasi balandligi (m). 0 bo'lsa butun devor bir xil.</summary>
        public const string WallZone = "BIM Devor zona";

        /// <summary>Shift pardoz kodi (matn).</summary>
        public const string CeilingKind = "BIM Shift";

        /// <summary>Shift yuzasi (m²).</summary>
        public const string CeilingArea = "BIM Shift yuzasi";

        /// <summary>Pol jadvali: shu pol sastavidagi xonalar raqamlari.</summary>
        public const string FloorRooms = "BIM Pol xonalar";

        /// <summary>Pol jadvali: polning shartli belgisi (R, KGr...).</summary>
        public const string FloorSymbol = "BIM Pol belgi";

        /// <summary>Pol jadvali: qatlamlar raqamlari (1, 2, 3).</summary>
        public const string FloorDrawing = "BIM Pol chizma";

        /// <summary>Pol jadvali: ruscha qatlamlar sastavi.</summary>
        public const string FloorComposition = "BIM Pol sastav";

        /// <summary>Pol jadvali: pol qirqimi rasmi (Image turi).</summary>
        public const string FloorDrawingImage = "BIM Pol chizma rasm";

        /// <summary>Pol jadvali: shu sastavdagi xonalarning jami yuzasi (m²).</summary>
        public const string FloorTotalArea = "BIM Pol maydon";

        /// <summary>Parametrlar guruhi nomi (umumiy parametr faylida).</summary>
        private const string GroupName = "BIM";

        /// <summary>1 metr necha fut.</summary>
        private const double FeetPerMeter = 1 / 0.3048;

        private sealed class Item
        {
            public Item(string name, string guid, ForgeTypeId spec, bool isText)
            {
                Name = name;
                Guid = guid;
                Spec = spec;
                IsText = isText;
            }

            public string Name { get; }

            public string Guid { get; }

            public ForgeTypeId Spec { get; }

            public bool IsText { get; }
        }

        /// <summary>Ustunlar tartibi: devor, devor yuzasi, pol, pol yuzasi, plintus, otkos.</summary>
        private static readonly Item[] Items =
        {
            new Item(WallKind, "6f2c1d0a-9b31-4a51-8d11-000000000001", SpecTypeId.String.Text, true),
            new Item(WallArea, "6f2c1d0a-9b31-4a51-8d11-000000000002", SpecTypeId.Area, false),
            new Item(FloorKind, "6f2c1d0a-9b31-4a51-8d11-000000000003", SpecTypeId.String.Text, true),
            new Item(FloorArea, "6f2c1d0a-9b31-4a51-8d11-000000000004", SpecTypeId.Area, false),
            new Item(Plintus, "6f2c1d0a-9b31-4a51-8d11-000000000005", SpecTypeId.Length, false),
            new Item(Otkos, "6f2c1d0a-9b31-4a51-8d11-000000000006", SpecTypeId.Length, false),
            new Item(WallUpper, "6f2c1d0a-9b31-4a51-8d11-000000000201", SpecTypeId.String.Text, true),
            new Item(WallZone, "6f2c1d0a-9b31-4a51-8d11-000000000202", SpecTypeId.Length, false),
            new Item(CeilingKind, "6f2c1d0a-9b31-4a51-8d11-000000000009", SpecTypeId.String.Text, true),
            new Item(CeilingArea, "6f2c1d0a-9b31-4a51-8d11-000000000010", SpecTypeId.Area, false),
            new Item(FloorRooms, "6f2c1d0a-9b31-4a51-8d11-000000000101", SpecTypeId.String.Text, true),
            new Item(FloorSymbol, "6f2c1d0a-9b31-4a51-8d11-000000000102", SpecTypeId.String.Text, true),
            new Item(FloorDrawing, "6f2c1d0a-9b31-4a51-8d11-000000000103", SpecTypeId.String.Text, true),
            new Item(FloorComposition, "6f2c1d0a-9b31-4a51-8d11-000000000104", SpecTypeId.String.Text, true),
            new Item(FloorTotalArea, "6f2c1d0a-9b31-4a51-8d11-000000000105", SpecTypeId.Area, false),
        };

        /// <summary>Parametrlar xona kategoriyasiga bog'langanmi.</summary>
        public static bool Ready(Document doc)
        {
            Room? room = FirstRoom(doc);
            if (room is null)
            {
                return false;
            }

            foreach (Item item in Items)
            {
                if (room.LookupParameter(item.Name) is null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Parametrlarni yaratadi va xona kategoriyasiga bog'laydi.</summary>
        public static bool Ensure(Document doc, out string note)
        {
            return Ensure(doc, null, out note);
        }

        /// <summary>Asosiy va jadval ustunlari (har bir pardoz sastavi) uchun parametrlarni yaratadi.</summary>
        public static bool Ensure(Document doc, IReadOnlyList<FinishRow>? rows, out string note)
        {
            note = string.Empty;

            List<Item> items = new List<Item>(Items);
            if (rows is not null)
            {
                foreach (FinishMatrixColumn column in FinishMatrix.Columns(rows))
                {
                    items.Add(new Item(column.Parameter, MatrixGuid(column.Parameter), SpecTypeId.Area, false));
                }
            }

            // Chizma rasmi parametri ixtiyoriy: bo'lmasa, jadvalda matnli ustun qoladi.
            Item imageItem = new Item(
                FloorDrawingImage,
                "6f2c1d0a-9b31-4a51-8d11-000000000106",
                SpecTypeId.Reference.Image,
                false);
            items.Add(imageItem);

            Room? first = FirstRoom(doc);
            if (first is null)
            {
                return false;
            }

            bool allThere = true;
            foreach (Item item in items)
            {
                if (first.LookupParameter(item.Name) is null)
                {
                    allThere = false;
                    break;
                }
            }

            if (allThere)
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
                string path = SharedFilePath();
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

                CategorySet categories = app.Create.NewCategorySet();
                Category? rooms = doc.Settings.Categories.get_Item(BuiltInCategory.OST_Rooms);
                if (rooms is null)
                {
                    note = "Xona kategoriyasi topilmadi.";
                    return false;
                }

                categories.Insert(rooms);

                List<string> failed = new List<string>();

                foreach (Item item in items)
                {
                    Definition? definition = Find(group, item.Name)
                                             ?? CreateDefinition(group, item);

                    if (definition is null)
                    {
                        if (item != imageItem)
                        {
                            failed.Add(item.Name);
                        }

                        continue;
                    }

                    if (doc.ParameterBindings.Contains(definition))
                    {
                        continue;
                    }

                    InstanceBinding binding = app.Create.NewInstanceBinding(categories);

                    if (!doc.ParameterBindings.Insert(definition, binding, GroupTypeId.Data)
                        && !doc.ParameterBindings.ReInsert(definition, binding, GroupTypeId.Data))
                    {
                        if (item != imageItem)
                        {
                            failed.Add(item.Name);
                        }
                    }
                }

                if (failed.Count > 0)
                {
                    note = "parametr yaratilmadi: " + string.Join(", ", failed);
                    return false;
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

        /// <summary>Xona parametrlariga qiymatlarni yozadi.</summary>
        public static void Write(Document doc, IReadOnlyList<FinishRow> rows, bool allowImages = true)
        {
            foreach (FinishRow row in rows)
            {
                if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                {
                    continue;
                }

                SetText(room, WallKind, Chain(FinishCatalog.Walls, row.WallFinish));
                SetNumber(room, WallArea, row.WallArea * FeetPerMeter * FeetPerMeter);
                SetText(room, FloorKind, Chain(FinishCatalog.Floors, row.FloorFinish));
                SetNumber(room, FloorArea, row.FloorArea * FeetPerMeter * FeetPerMeter);
                SetText(room, CeilingKind, Chain(FinishCatalog.Ceilings, row.CeilingFinish));
                SetNumber(room, CeilingArea, row.CeilingArea * FeetPerMeter * FeetPerMeter);
                SetNumber(room, Plintus, row.PlintusLength * FeetPerMeter);
                SetNumber(room, Otkos, row.OtkosLength * FeetPerMeter);
            }

            WriteMatrix(doc, rows);
            WriteFloorTable(doc, rows, allowImages);
        }

        /// <summary>Pol jadvali ustunlari uchun xona qiymatlarini yozadi.
        /// Bir xil sastavdagi xonalarga bir xil matn yoziladi, jami maydon esa
        /// faqat guruhning birinchi xonasida turadi (jadvalda yig'indi chiqadi).</summary>
        private static void WriteFloorTable(Document doc, IReadOnlyList<FinishRow> rows, bool allowImages)
        {
            List<FloorTableRow> table = FinishFloorTable.Build(rows);
            Dictionary<string, FloorTableRow> map =
                new Dictionary<string, FloorTableRow>(StringComparer.CurrentCultureIgnoreCase);

            foreach (FloorTableRow item in table)
            {
                map[item.Key] = item;
            }

            // Chizma rasmlari: har bir qatlam soni uchun bitta rasm turi.
            Dictionary<int, ElementId> images = new Dictionary<int, ElementId>();
            try
            {
                images = FloorDrawingImageTypes.Ensure(doc, table.Select(item => item.LayerCount), allowImages);
            }
            catch (Exception)
            {
                // Rasm yasalmadi: rasm parametri bo'sh qoladi.
            }

            foreach (FinishRow row in rows)
            {
                if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                {
                    continue;
                }

                if (!map.TryGetValue(FinishMatrix.Key(row.FloorFinish), out FloorTableRow? item))
                {
                    SetText(room, FloorRooms, string.Empty);
                    SetText(room, FloorSymbol, string.Empty);
                    SetText(room, FloorDrawing, string.Empty);
                    SetText(room, FloorComposition, string.Empty);
                    SetImage(room, FloorDrawingImage, ElementId.InvalidElementId);
                    SetNumber(room, FloorTotalArea, 0);
                    continue;
                }

                SetText(room, FloorRooms, item.Rooms);
                SetText(room, FloorSymbol, item.Symbol);
                SetText(room, FloorDrawing, item.Drawing);
                SetText(room, FloorComposition, item.Composition);

                if (images.TryGetValue(item.LayerCount, out ElementId? imageId))
                {
                    SetImage(room, FloorDrawingImage, imageId);
                }

                double area = row.RoomIdValue == item.TotalRoomId ? item.Area : 0;
                SetNumber(room, FloorTotalArea, area * FeetPerMeter * FeetPerMeter);
            }
        }

        /// <summary>Har bir pardoz sastavi ustuniga xona maydonini yozadi.
        /// Xonada bu sastav bo'lmasa, ustunga 0 yoziladi.</summary>
        private static void WriteMatrix(Document doc, IReadOnlyList<FinishRow> rows)
        {
            List<FinishMatrixColumn> columns = FinishMatrix.Columns(rows);
            if (columns.Count == 0)
            {
                return;
            }

            foreach (FinishRow row in rows)
            {
                if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                {
                    continue;
                }

                foreach (FinishMatrixColumn column in columns)
                {
                    double area = MatrixArea(row, column);
                    SetNumber(room, column.Parameter, area * FeetPerMeter * FeetPerMeter);
                }
            }
        }

        /// <summary>Xonadagi shu ustunga mos pardoz maydoni, m².</summary>
        internal static double MatrixArea(FinishRow row, FinishMatrixColumn column)
        {
            string finish = FinishMatrix.Key(column.Finish);

            if (column.Surface == FinishMatrix.Shift)
            {
                return string.Equals(FinishMatrix.Key(row.CeilingFinish), finish, StringComparison.CurrentCultureIgnoreCase)
                    ? row.CeilingArea
                    : 0;
            }

            if (column.Surface == FinishMatrix.Floor)
            {
                return string.Equals(FinishMatrix.Key(row.FloorFinish), finish, StringComparison.CurrentCultureIgnoreCase)
                    ? row.FloorArea
                    : 0;
            }

            if (column.Surface == FinishMatrix.Wall)
            {
                double area = 0;

                if (string.Equals(FinishMatrix.Key(row.WallFinish), finish, StringComparison.CurrentCultureIgnoreCase))
                {
                    area += row.WallLowerArea;
                }

                if (string.Equals(FinishMatrix.Key(row.WallUpperFinish), finish, StringComparison.CurrentCultureIgnoreCase))
                {
                    area += row.WallUpperArea;
                }

                return area;
            }

            return 0;
        }

        /// <summary>Pardoz nomi bo'yicha qatlamlar zanjiri. Topilmasa nom o'zi qaytadi.</summary>
        private static string Chain(FinishCatalog.Finish[] list, string name)
        {
            FinishCatalog.Finish? finish = FinishCatalog.Resolve(list, name);
            string chain = FinishCatalog.Chain(finish);
            return chain.Length > 0 ? chain : name;
        }

        /// <summary>Parametrlarni alohida tranzaksiyada yaratib bog'laydi.</summary>
        public static bool EnsureCommitted(Document doc, IReadOnlyList<FinishRow>? rows, out string note)
        {
            note = string.Empty;

            try
            {
                using Transaction transaction = new Transaction(doc, "BIM parametrlari");
                transaction.Start();
                bool ok = Ensure(doc, rows, out note);
                transaction.Commit();
                return ok;
            }
            catch (Exception ex)
            {
                note = "Parametr yaratilmadi: " + ex.Message;
                return false;
            }
        }

        /// <summary>"Pardozlash" oynasidagi qiymatlarni xona parametrlariga yozadi.</summary>
        public static void WriteDesign(Document doc, IReadOnlyList<FinishDesignRow> rows)
        {
            foreach (FinishDesignRow row in rows)
            {
                if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                {
                    continue;
                }

                // Jadvalda faqat material nomi emas, balki qatlamlar zanjiri turadi:
                // masalan "Suvoq, Grunt, Shpaklyovka, Emulsiya".
                bool split = row.ZoneHeight > 0.01 && row.ZoneHeight < row.Height - 0.01;
                SetText(room, WallKind, Chain(FinishCatalog.Walls, row.WallBottom));
                SetText(room, WallUpper,
                    split ? Chain(FinishCatalog.Walls, row.WallUpper) : string.Empty);
                SetNumber(room, WallZone, row.ZoneHeight * FeetPerMeter);
                SetText(room, FloorKind, Chain(FinishCatalog.Floors, row.Floor));
                SetText(room, CeilingKind, Chain(FinishCatalog.Ceilings, row.Ceiling));
            }
        }

        /// <summary>Jadvalga qo'shiladigan ustunlar: sarlavha, parametr id raqami va guruh sarlavhasi.
        /// Tartib: №, Xona, Shift sastavlari, Devor sastavlari, Pol sastavlari, Plintus, Otkos.
        /// Guruh sarlavhasi bo'sh bo'lsa, ustun guruhga kirmaydi.</summary>
        public static List<(string Header, ElementId Id, string Group)> Columns(Document doc, IReadOnlyList<FinishRow> rows)
        {
            List<(string Header, ElementId Id, string Group)> columns = new List<(string Header, ElementId Id, string Group)>();
            Room? room = FirstRoom(doc);

            ElementId Number(BuiltInParameter builtIn, string name)
            {
                Parameter? parameter = room?.get_Parameter(builtIn) ?? null;
                if (parameter is not null)
                {
                    return parameter.Id;
                }

                return room?.LookupParameter(name)?.Id ?? ElementId.InvalidElementId;
            }

            ElementId roomNumber = Number(BuiltInParameter.ROOM_NUMBER, "Number");
            ElementId roomName = Number(BuiltInParameter.ROOM_NAME, "Name");

            if (roomNumber != ElementId.InvalidElementId)
            {
                columns.Add(("№", roomNumber, string.Empty));
            }

            if (roomName != ElementId.InvalidElementId)
            {
                columns.Add(("Xona", roomName, string.Empty));
            }

            foreach (FinishMatrixColumn column in FinishMatrix.Columns(rows))
            {
                columns.Add((column.Heading, Id(room, column.Parameter), column.Group));
            }

            columns.Add(("Plintus, m", Id(room, Plintus), string.Empty));
            columns.Add(("Otkos, m", Id(room, Otkos), string.Empty));

            columns.RemoveAll(column => column.Id == ElementId.InvalidElementId);
            return columns;
        }

        private static ElementId Id(Room? room, string name)
        {
            return room?.LookupParameter(name)?.Id ?? ElementId.InvalidElementId;
        }

        /// <summary>Ustun parametri uchun doimiy GUID: nom har doim bir xil GUID beradi.</summary>
        private static string MatrixGuid(string name)
        {
            byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("ArchHelper|FinishMatrix|" + name));
            hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
            hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
            return new Guid(hash).ToString();
        }

        /// <summary>Yangi umumiy parametr yaratadi.</summary>
        private static Definition? CreateDefinition(DefinitionGroup group, Item item)
        {
            try
            {
                ExternalDefinitionCreationOptions options = new ExternalDefinitionCreationOptions(item.Name, item.Spec)
                {
                    GUID = new Guid(item.Guid),
                    Visible = true,
                    UserModifiable = true,
                    Description = "BIM ichki pardozlash jadvali",
                };

                return group.Definitions.Create(options);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Parametr umumiy parametr faylida bormi.</summary>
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

        /// <summary>Parametr loyihaga bog'langanmi.</summary>
        private static bool Binding(Document doc, string name)
        {
            DefinitionBindingMapIterator iterator = doc.ParameterBindings.ForwardIterator();

            while (iterator.MoveNext())
            {
                if (iterator.Key is Definition definition && definition.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private static Room? FirstRoom(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<Room>()
                .FirstOrDefault();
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

        private static void SetImage(Element element, string name, ElementId value)
        {
            try
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is null || parameter.IsReadOnly || parameter.StorageType != StorageType.ElementId)
                {
                    return;
                }

                if (parameter.AsElementId() == value)
                {
                    return;
                }

                parameter.Set(value);
            }
            catch (Exception)
            {
                // Rasm yozilmadi.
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

        internal static string SharedFilePath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Autodesk",
                "BIM");

            return Path.Combine(folder, "shared-parameters.txt");
        }

        /// <summary>Revit umumiy parametr faylining sarlavhasi.</summary>
        private const string Header =
            "# This is a Revit shared parameter file.\n" +
            "*META\tVERSION\tMINVERSION\n" +
            "META\t2\t1\n" +
            "*GROUP\tID\tNAME\n" +
            "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\n";
    }
}
