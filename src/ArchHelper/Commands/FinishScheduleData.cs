using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Xonalardan ichki pardozlash ma'lumotini yig'adi:
    /// pol, devor, shift maydoni, plintus va otkos uzunligi.
    /// </summary>
    public static class FinishScheduleData
    {
        /// <summary>1 kvadrat fut = 0.09290304 m².</summary>
        public const double SquareFeetToSquareMeters = 0.09290304;

        /// <summary>Parametr topilmasa ishlatiladigan balandlik (fut).</summary>
        private const double FallbackHeightFeet = 3.0 * 3.280839895;

        /// <summary>Devor qalinligi topilmasa: 0.2 m (fut).</summary>
        private const double FallbackWallThicknessFeet = 0.2 / 0.3048;

        // "BIM Shift" birinchi turadi: u yerda qatlamlar zanjiri saqlanadi.
        private static readonly string[] CeilingNames = { "BIM Shift", "Отделка потолка", "Ceiling Finish", "Отделка потолка (код)", "Потолок" };

        // "BIM Devor" va "BIM Pol" birinchi turadi: oynada qo'lda yozilgan pardoz keyingi safar ham ko'rinadi.
        private static readonly string[] WallNames = { "BIM Devor", "Отделка стен", "Wall Finish", "Отделка стен (код)", "Стены" };
        private static readonly string[] FloorNames = { "BIM Pol", "Отделка пола", "Floor Finish", "Отделка пола (код)", "Пол" };
        private static readonly string[] UpperNames = { "BIM Devor yuqori", "Отделка стен (верх)", "Wall Finish (upper)", "Стены (верх)" };

        /// <summary>Devor pastki zonasi balandligi parametri (fut).</summary>
        private const string ZoneName = "BIM Devor zona";

        /// <summary>Loyihadagi barcha xonalarni o'qiydi. Xona yo'q bo'lsa bo'sh ro'yxat.</summary>
        public static List<FinishRow> Collect(Document doc)
        {
            List<Room> rooms = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<Room>()
                .Where(room => room.Area > 0)
                .OrderBy(room => RoomNumber(room), NaturalStringComparer.Instance)
                .ToList();

            Dictionary<ElementId, List<OpeningInfo>> openings = CollectOpenings(doc);

            List<RoomShape> shapes = new List<RoomShape>();
            foreach (Room room in rooms)
            {
                shapes.Add(new RoomShape
                {
                    Room = room,
                    Height = GetRoomHeight(room),
                    Perimeter = GetWallPerimeter(doc, room, out HashSet<ElementId> walls),
                    Walls = walls,
                });
            }

            // Eshik osti yuzasi faqat bir marta hisoblanadi: xonalar orasidagi eshik
            // ro'yxatda birinchi turgan xonaga yoziladi, qo'shni xona olmaydi.
            Dictionary<ElementId, ElementId> doorRoom = new Dictionary<ElementId, ElementId>();
            foreach (RoomShape shape in shapes)
            {
                foreach (ElementId wallId in shape.Walls)
                {
                    if (!openings.TryGetValue(wallId, out List<OpeningInfo>? list))
                    {
                        continue;
                    }

                    foreach (OpeningInfo opening in list)
                    {
                        if (!opening.IsDoor || doorRoom.ContainsKey(opening.Id))
                        {
                            continue;
                        }

                        doorRoom[opening.Id] = shape.Room.Id;
                    }
                }
            }

            List<FinishRow> rows = new List<FinishRow>();
            foreach (RoomShape shape in shapes)
            {
                Room room = shape.Room;
                double height = shape.Height;
                double perimeter = shape.Perimeter;

                double holes = 0;
                double plintus = perimeter;
                double otkos = 0;
                double threshold = 0;
                double heightMeters = height * 0.3048;
                double perimeterMeters = perimeter * 0.3048;
                double baseZ = room.Level?.Elevation ?? 0;
                List<WallOpeningRect> wallOpenings = new List<WallOpeningRect>();

                // Markalarni foydalanuvchi o'zi qo'yadi; plugin ularni o'qiydi.
                List<string> doorMarks = new List<string>();
                List<string> windowMarks = new List<string>();

                // Har bir teshik xonada faqat bir marta hisoblanadi.
                HashSet<ElementId> seenOpenings = new HashSet<ElementId>();

                foreach (ElementId wallId in shape.Walls)
                {
                    if (!openings.TryGetValue(wallId, out List<OpeningInfo>? list))
                    {
                        continue;
                    }

                    foreach (OpeningInfo opening in list)
                    {
                        if (!seenOpenings.Add(opening.Id))
                        {
                            continue;
                        }

                        // Teshik maydoni xona balandligi bilan chegaralanadi.
                        double holeTop = height;
                        double holeBottom = 0;
                        if (opening.HasLevels)
                        {
                            holeTop = Math.Max(0, Math.Min(height, opening.TopZ - baseZ));
                            holeBottom = Math.Max(0, Math.Min(height, opening.BottomZ - baseZ));
                        }
                        else
                        {
                            holeTop = Math.Min(height, opening.Height);
                        }

                        holes += opening.Width * Math.Max(0, holeTop - holeBottom);
                        AddWallOpening(opening, baseZ, heightMeters, wallOpenings);
                        otkos += (2 * opening.Height) + opening.Width;

                        if (!string.IsNullOrEmpty(opening.Mark))
                        {
                            (opening.IsDoor ? doorMarks : windowMarks).Add(opening.Mark);
                        }

                        if (opening.IsDoor)
                        {
                            // Eshik orqasida plintus bo'lmaydi.
                            plintus -= opening.Width;

                            // Eshik osti yuzasi: kenglik x devor qalinligi.
                            // Eshikni faqat bitta xona hisoblaydi.
                            if (doorRoom.TryGetValue(opening.Id, out ElementId? owner) && owner is not null && owner.Equals(room.Id))
                            {
                                threshold += opening.Width * WallThickness(doc, wallId);
                            }
                        }
                    }
                }

                double wallArea = Math.Max(0, (perimeter * height) - holes) * SquareFeetToSquareMeters;

                // Shift yuzasi - xonaning o'zi; pol yuzasi - xona + eshik osti.
                double ceilingArea = room.Area * SquareFeetToSquareMeters;
                double floorArea = ceilingArea + (threshold * SquareFeetToSquareMeters);

                // Devor ikki zona bo'lsa: har bir teshik qaysi balandlikda turishiga qarab
                // pastki (masalan, plitka) va yuqori (masalan, emulsiya) yuzadan ayiriladi.
                string wallUpper = ReadFinish(room, UpperNames);
                double zone = ReadMeters(room, ZoneName);
                double wallLowerArea = wallArea;
                double wallUpperArea = 0;

                if (wallUpper.Length > 0 && zone > 0.01 && heightMeters > 0.01)
                {
                    double lowerHeight = Math.Min(zone, heightMeters);
                    double lowerGross = perimeterMeters * lowerHeight;
                    double upperGross = perimeterMeters * Math.Max(0, heightMeters - lowerHeight);
                    double lowerHoles = 0;
                    double upperHoles = 0;

                    foreach (WallOpeningRect opening in wallOpenings)
                    {
                        double lowerPart = opening.Width * Math.Max(0, Math.Min(opening.Top, lowerHeight) - opening.Bottom);
                        lowerHoles += lowerPart;
                        upperHoles += opening.Width * (opening.Top - opening.Bottom) - lowerPart;
                    }

                    wallLowerArea = Math.Max(0, lowerGross - lowerHoles);
                    wallUpperArea = Math.Max(0, upperGross - upperHoles);
                    wallArea = wallLowerArea + wallUpperArea;
                }

                rows.Add(new FinishRow
                {
                    RoomIdValue = room.Id.Value,
                    Number = RoomNumber(room),
                    Name = RoomName(room),
                    Level = room.Level?.Name ?? string.Empty,
                    CeilingFinish = ReadFinish(room, CeilingNames),
                    WallFinish = ReadFinish(room, WallNames),
                    FloorFinish = ReadFinish(room, FloorNames),
                    WallUpperFinish = wallUpper,
                    ZoneHeight = zone,
                    WallLowerArea = wallLowerArea,
                    WallUpperArea = wallUpperArea,
                    CeilingArea = ceilingArea,
                    WallArea = wallArea,
                    WallPerimeter = perimeterMeters,
                    WallOpenings = wallOpenings,
                    FloorArea = floorArea,
                    ThresholdArea = threshold * SquareFeetToSquareMeters,
                    Height = height * 0.3048,
                    PlintusLength = Math.Max(0, plintus) * 0.3048,
                    OtkosLength = otkos * 0.3048,
                    DoorMarks = JoinMarks(doorMarks),
                    WindowMarks = JoinMarks(windowMarks),
                });
            }

            return rows;
        }

        public static string RoomNumber(Room room)
        {
            Parameter? parameter = room.get_Parameter(BuiltInParameter.ROOM_NUMBER);
            string value = Text(parameter);
            return value.Length > 0 ? value : room.Id.ToString();
        }

        public static string RoomName(Room room)
        {
            Parameter? parameter = room.get_Parameter(BuiltInParameter.ROOM_NAME);
            string value = Text(parameter);
            return value.Length > 0 ? value : "(nomsiz)";
        }

        /// <summary>Pardoz kodini xona parametridan o'qiydi. Topilmasa bo'sh satr.</summary>
        public static string ReadFinish(Element room, string[] names)
        {
            foreach (string name in names)
            {
                string value = Text(room.LookupParameter(name));
                if (value.Length > 0)
                {
                    return value;
                }
            }

            return string.Empty;
        }

        /// <summary>Uzunlik parametrini metrda o'qiydi (Revit ichki birligi - fut).</summary>
        private static double ReadMeters(Element room, string name)
        {
            Parameter? parameter = room.LookupParameter(name);
            if (parameter is null || parameter.StorageType != StorageType.Double)
            {
                return 0;
            }

            try
            {
                return parameter.AsDouble() * 0.3048;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>Pardoz kodini xona parametriga yozadi. Parametr yo'q bo'lsa false.</summary>
        public static bool WriteFinish(Element room, string[] names, string value)
        {
            Parameter? parameter = names
                .Select(room.LookupParameter)
                .FirstOrDefault(item => item is not null && !item.IsReadOnly);

            if (parameter is null || parameter.IsReadOnly)
            {
                return false;
            }

            try
            {
                if (parameter.StorageType != StorageType.String)
                {
                    return false;
                }

                return parameter.Set(value);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string[] CeilingParameters => CeilingNames;

        public static string[] WallParameters => WallNames;

        public static string[] FloorParameters => FloorNames;

        private static string Text(Parameter? parameter)
        {
            if (parameter is null)
            {
                return string.Empty;
            }

            try
            {
                if (parameter.StorageType == StorageType.String)
                {
                    return parameter.AsString() ?? string.Empty;
                }

                return parameter.AsValueString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        // ------------------------------------------------------------ o'lchamlar

        /// <summary>Xona balandligi: yuqori chegara darajasi - pol darajasi (fut).</summary>
        private static double GetRoomHeight(Room room)
        {
            double baseElevation = room.Level?.Elevation ?? 0;

            Level? upper = room.UpperLimit;
            if (upper is not null)
            {
                double offset = 0;
                Parameter? limit = room.get_Parameter(BuiltInParameter.ROOM_UPPER_OFFSET);
                if (limit is not null && limit.StorageType == StorageType.Double)
                {
                    offset = limit.AsDouble();
                }
                else
                {
                    foreach (string name in new[] { "Смещение верхней границы", "Limit Offset", "Upper Limit Offset" })
                    {
                        Parameter? candidate = room.LookupParameter(name);
                        if (candidate is not null && candidate.StorageType == StorageType.Double)
                        {
                            offset = candidate.AsDouble();
                            break;
                        }
                    }
                }

                double height = upper.Elevation + offset - baseElevation;
                if (height > 0.1)
                {
                    return height;
                }
            }

            try
            {
                BoundingBoxXYZ? box = room.get_BoundingBox(null);
                if (box is not null)
                {
                    double height = box.Max.Z - box.Min.Z;
                    if (height > 0.1)
                    {
                        return height;
                    }
                }
            }
            catch (Exception)
            {
                // Balandlik olinmasa, standart qiymat ishlatiladi.
            }

            return FallbackHeightFeet;
        }

        /// <summary>Pardoz yuzasi bo'yicha perimetr va chegaradagi devorlar.</summary>
        private static double GetWallPerimeter(Document doc, Room room, out HashSet<ElementId> walls)
        {
            walls = new HashSet<ElementId>();
            double perimeter = 0;

            SpatialElementBoundaryOptions options = new SpatialElementBoundaryOptions
            {
                SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Finish,
            };

            IList<IList<BoundarySegment>>? loops;
            try
            {
                loops = room.GetBoundarySegments(options);
            }
            catch (Exception)
            {
                loops = null;
            }

            if (loops is not null)
            {
                foreach (IList<BoundarySegment> loop in loops)
                {
                    foreach (BoundarySegment segment in loop)
                    {
                        try
                        {
                            perimeter += segment.GetCurve().Length;
                        }
                        catch (Exception)
                        {
                            continue;
                        }

                        ElementId id = segment.ElementId;
                        if (id != ElementId.InvalidElementId && doc.GetElement(id) is Wall)
                        {
                            walls.Add(id);
                        }
                    }
                }
            }

            if (perimeter > 0)
            {
                return perimeter;
            }

            Parameter? parameter = room.get_Parameter(BuiltInParameter.ROOM_PERIMETER);
            if (parameter is not null && parameter.StorageType == StorageType.Double)
            {
                return parameter.AsDouble();
            }

            return 0;
        }

        /// <summary>Devor qalinligi (fut): eshik osti yuzasi uchun.</summary>
        private static double WallThickness(Document doc, ElementId wallId)
        {
            Element? element = doc.GetElement(wallId);

            if (element is Wall wall)
            {
                try
                {
                    if (wall.Width > 0.01)
                    {
                        return wall.Width;
                    }
                }
                catch (Exception)
                {
                    // Qalinlik o'qilmadi.
                }
            }

            Parameter? parameter = element?.get_Parameter(BuiltInParameter.WALL_ATTR_WIDTH_PARAM);
            if (parameter is not null && parameter.StorageType == StorageType.Double && parameter.AsDouble() > 0.01)
            {
                return parameter.AsDouble();
            }

            return FallbackWallThicknessFeet;
        }

        /// <summary>Xona o'lchamlari: keyingi hisob uchun.</summary>
        private sealed class RoomShape
        {
            public Room Room { get; set; } = null!;

            public double Height { get; set; }

            public double Perimeter { get; set; }

            public HashSet<ElementId> Walls { get; set; } = new HashSet<ElementId>();
        }

        /// <summary>Devor bo'yicha teshiklar: devor id -> eshik/deraza o'lchamlari (fut).</summary>
        private static Dictionary<ElementId, List<OpeningInfo>> CollectOpenings(Document doc)
        {
            Dictionary<ElementId, List<OpeningInfo>> result = new Dictionary<ElementId, List<OpeningInfo>>();

            foreach (BuiltInCategory category in new[] { BuiltInCategory.OST_Doors, BuiltInCategory.OST_Windows })
            {
                bool isDoor = category == BuiltInCategory.OST_Doors;

                foreach (Element element in new FilteredElementCollector(doc)
                             .OfCategory(category)
                             .WhereElementIsNotElementType())
                {
                    ElementId hostId = HostId(element);
                    if (hostId == ElementId.InvalidElementId)
                    {
                        continue;
                    }

                    OpeningInfo opening = OpeningSize(doc, element, isDoor);
                    opening.Id = element.Id;
                    opening.Mark = Mark(element, doc.GetElement(element.GetTypeId()));

                    if (opening.Area <= 0)
                    {
                        continue;
                    }

                    if (!result.TryGetValue(hostId, out List<OpeningInfo>? list))
                    {
                        list = new List<OpeningInfo>();
                        result[hostId] = list;
                    }

                    list.Add(opening);
                }
            }

            return result;
        }

        private static ElementId HostId(Element element)
        {
            if (element is FamilyInstance instance && instance.Host is not null)
            {
                return instance.Host.Id;
            }

            try
            {
                Parameter? parameter = element.get_Parameter(BuiltInParameter.HOST_ID_PARAM);
                if (parameter is not null && parameter.StorageType == StorageType.ElementId)
                {
                    return parameter.AsElementId();
                }
            }
            catch (Exception)
            {
                // Host parametri yo'q.
            }

            return ElementId.InvalidElementId;
        }

        /// <summary>Teshikning poldan pastki va yuqori chegarasini (m) topib, xona ro'yxatiga qo'shadi.</summary>
        private static void AddWallOpening(OpeningInfo opening, double baseZ, double heightMeters, List<WallOpeningRect> list)
        {
            double width = opening.Width * 0.3048;
            if (width <= 0.001)
            {
                return;
            }

            double bottom;
            double top;
            if (opening.HasLevels)
            {
                bottom = (opening.BottomZ - baseZ) * 0.3048;
                top = (opening.TopZ - baseZ) * 0.3048;
            }
            else
            {
                // Balandlik olinmasa: eshik poldan boshlanadi, deraza devor o'rtasida deb olinadi.
                bottom = opening.IsDoor ? 0 : (heightMeters - opening.Height * 0.3048) / 2;
                top = bottom + opening.Height * 0.3048;
            }

            double low = Math.Max(0, Math.Min(bottom, heightMeters));
            double high = Math.Max(low, Math.Min(top, heightMeters));
            if (high - low <= 0.001)
            {
                return;
            }

            list.Add(new WallOpeningRect { Width = width, Bottom = low, Top = high });
        }

        private static OpeningInfo OpeningSize(Document doc, Element element, bool isDoor)
        {
            Element? type = doc.GetElement(element.GetTypeId());
            OpeningInfo info = new OpeningInfo { IsDoor = isDoor };

            BoundingBoxXYZ? box = null;
            try
            {
                box = element.get_BoundingBox(null);
                if (box is not null && box.Max.Z - box.Min.Z > 0.01)
                {
                    info.BottomZ = box.Min.Z;
                    info.TopZ = box.Max.Z;
                    info.HasLevels = true;
                }
            }
            catch (Exception)
            {
                // Balandlik olinmadi.
            }

            double width = Length(element, type, "Width", "Ширина", new[]
            {
                BuiltInParameter.DOOR_WIDTH,
                BuiltInParameter.WINDOW_WIDTH,
                BuiltInParameter.FAMILY_WIDTH_PARAM,
            });

            double height = Length(element, type, "Height", "Высота", new[]
            {
                BuiltInParameter.DOOR_HEIGHT,
                BuiltInParameter.WINDOW_HEIGHT,
                BuiltInParameter.FAMILY_HEIGHT_PARAM,
            });

            if (width > 0 && height > 0)
            {
                info.Width = width;
                info.Height = height;
                return info;
            }

            try
            {
                if (box is not null)
                {
                    double dx = Math.Abs(box.Max.X - box.Min.X);
                    double dy = Math.Abs(box.Max.Y - box.Min.Y);
                    double dz = Math.Abs(box.Max.Z - box.Min.Z);
                    info.Width = Math.Min(dx, dy);
                    info.Height = dz;
                }
            }
            catch (Exception)
            {
                // O'lcham olinmadi.
            }

            return info;
        }

        private static double Length(Element element, Element? type, string english, string russian, BuiltInParameter[] builtIns)
        {
            foreach (Element candidate in type is null ? new[] { element } : new[] { element, type })
            {
                foreach (BuiltInParameter builtIn in builtIns)
                {
                    Parameter? parameter = candidate.get_Parameter(builtIn);
                    if (parameter is not null && parameter.StorageType == StorageType.Double && parameter.AsDouble() > 0)
                    {
                        return parameter.AsDouble();
                    }
                }

                foreach (string name in new[] { russian, english })
                {
                    Parameter? parameter = candidate.LookupParameter(name);
                    if (parameter is not null && parameter.StorageType == StorageType.Double && parameter.AsDouble() > 0)
                    {
                        return parameter.AsDouble();
                    }
                }
            }

            return 0;
        }

        /// <summary>Element markasi: "Марка" yoki "Mark" parametri. Bo'sh bo'lsa bo'sh satr.</summary>
        private static string Mark(Element element, Element? type)
        {
            foreach (Element candidate in type is null ? new[] { element } : new[] { element, type })
            {
                foreach (string name in new[] { "Марка", "Mark", "Marka", "Маркировка" })
                {
                    string value = Text(candidate.LookupParameter(name));
                    if (value.Length > 0)
                    {
                        return value.Trim();
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>Markalarni tartib bilan birlashtiradi: D1, D2, D10.</summary>
        private static string JoinMarks(List<string> marks)
        {
            return string.Join(", ", marks
                .Where(mark => mark.Length > 0)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(mark => MarkPrefix(mark), StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(mark => MarkNumber(mark))
                .ThenBy(mark => mark, StringComparer.CurrentCultureIgnoreCase));
        }

        private static string MarkPrefix(string mark)
        {
            int index = 0;
            while (index < mark.Length && !char.IsDigit(mark[index]))
            {
                index++;
            }

            return mark.Substring(0, index).Trim();
        }

        private static int MarkNumber(string mark)
        {
            string digits = new string(mark.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out int value) ? value : 0;
        }

        private struct OpeningInfo
        {
            /// <summary>Eshik yoki deraza elementining id raqami.</summary>
            public ElementId Id { get; set; }

            public double Width { get; set; }

            /// <summary>Modeldagi marka (Марка).</summary>
            public string Mark { get; set; }

            public double Height { get; set; }

            /// <summary>Teshik pastki chegarasi, loyiha koordinatasida (fut).</summary>
            public double BottomZ { get; set; }

            /// <summary>Teshik yuqori chegarasi, loyiha koordinatasida (fut).</summary>
            public double TopZ { get; set; }

            /// <summary>Balandlik chegaralari topildimi.</summary>
            public bool HasLevels { get; set; }

            public bool IsDoor { get; set; }

            public double Area => Width * Height;
        }
    }
}
