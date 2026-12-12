using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvali (ведомость отделки помещений).
    /// Har xona uchun pol, devor va shift maydonlari hisoblanadi,
    /// pardoz kodlari xona parametrlaridan o'qiladi va jadval chiqadi.
    /// Devor maydoni: xona perimetri x balandlik - eshik/deraza teshiklari.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class FinishScheduleCommand : IExternalCommand
    {
        /// <summary>1 kvadrat fut = 0.09290304 m².</summary>
        private const double SquareFeetToSquareMeters = 0.09290304;

        /// <summary>Parametr topilmasa ishlatiladigan balandlik (fut).</summary>
        private const double FallbackHeightFeet = 3.0 * 3.280839895;

        private static readonly string[] CeilingNames = { "Отделка потолка", "Ceiling Finish", "Отделка потолка (код)", "Потолок" };
        private static readonly string[] WallNames = { "Отделка стен", "Wall Finish", "Отделка стен (код)", "Стены" };
        private static readonly string[] FloorNames = { "Отделка пола", "Floor Finish", "Отделка пола (код)", "Пол" };

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<Room> rooms = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<Room>()
                .Where(room => room.Area > 0)
                .OrderBy(room => RoomNumber(room), StringComparer.CurrentCulture)
                .ToList();

            if (rooms.Count == 0)
            {
                TaskDialog.Show("BIM", "Loyihada joylashtirilgan xona topilmadi.\n\n" +
                    "Avval xonalarni (Room) modelga qo'ying.");
                return Result.Cancelled;
            }

            Dictionary<ElementId, double> openings = CollectOpenings(doc);

            List<FinishRow> rows = new List<FinishRow>();
            foreach (Room room in rooms)
            {
                double height = GetRoomHeight(room);
                double perimeter = GetWallPerimeter(doc, room, out HashSet<ElementId> walls);

                double grossWall = perimeter * height;
                double holes = 0;
                foreach (ElementId wallId in walls)
                {
                    if (openings.TryGetValue(wallId, out double area))
                    {
                        holes += area;
                    }
                }

                double wallArea = Math.Max(0, grossWall - holes) * SquareFeetToSquareMeters;
                double floorArea = room.Area * SquareFeetToSquareMeters;

                rows.Add(new FinishRow
                {
                    RoomIdValue = room.Id.Value,
                    Number = RoomNumber(room),
                    Name = RoomName(room),
                    Level = room.Level?.Name ?? string.Empty,
                    CeilingFinish = ReadFinish(room, CeilingNames),
                    WallFinish = ReadFinish(room, WallNames),
                    FloorFinish = ReadFinish(room, FloorNames),
                    CeilingArea = floorArea,
                    WallArea = wallArea,
                    FloorArea = floorArea,
                    Height = height * 0.3048,
                });
            }

            bool writeBack;
            using (FinishScheduleForm form = new FinishScheduleForm(rows))
            {
                writeBack = form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.WriteBack;
            }

            if (!writeBack)
            {
                return Result.Succeeded;
            }

            int saved = 0;
            int missing = 0;

            using (Transaction transaction = new Transaction(doc, "Ichki pardozlash"))
            {
                transaction.Start();

                foreach (FinishRow row in rows)
                {
                    if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                    {
                        continue;
                    }

                    bool ceiling = WriteFinish(room, CeilingNames, row.CeilingFinish);
                    bool wall = WriteFinish(room, WallNames, row.WallFinish);
                    bool floor = WriteFinish(room, FloorNames, row.FloorFinish);

                    if (ceiling || wall || floor)
                    {
                        saved++;
                    }

                    if (!ceiling || !wall || !floor)
                    {
                        missing++;
                    }
                }

                transaction.Commit();
            }

            string text = "Pardoz kodlari " + saved + " ta xonaga yozildi.";
            if (missing > 0)
            {
                text += "\n" + missing + " xonada ba'zi parametrlar yo'q yoki o'qish uchun yopiq.";
            }

            TaskDialog.Show("BIM - Ichki pardozlash", text);
            return Result.Succeeded;
        }

        // ------------------------------------------------------------ xona nomi

        private static string RoomNumber(Room room)
        {
            Parameter? parameter = room.get_Parameter(BuiltInParameter.ROOM_NUMBER);
            string value = Text(parameter);
            return value.Length > 0 ? value : room.Id.ToString();
        }

        private static string RoomName(Room room)
        {
            Parameter? parameter = room.get_Parameter(BuiltInParameter.ROOM_NAME);
            string value = Text(parameter);
            return value.Length > 0 ? value : "(nomsiz)";
        }

        // ------------------------------------------------------------- pardoz

        /// <summary>Pardoz kodini xona parametridan o'qiydi. Topilmasa bo'sh satr.</summary>
        private static string ReadFinish(Element room, string[] names)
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

        /// <summary>Pardoz kodini xona parametriga yozadi. Parametr yo'q bo'lsa false.</summary>
        private static bool WriteFinish(Element room, string[] names, string value)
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
                foreach (string name in new[] { "Смещение верхней границы", "Limit Offset", "Upper Limit Offset" })
                {
                    Parameter? limit = room.LookupParameter(name);
                    if (limit is not null && limit.StorageType == StorageType.Double)
                    {
                        offset = limit.AsDouble();
                        break;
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

        /// <summary>Devor bo'yicha teshiklar: devor id -> eshik/deraza maydoni (fut²).</summary>
        private static Dictionary<ElementId, double> CollectOpenings(Document doc)
        {
            Dictionary<ElementId, double> result = new Dictionary<ElementId, double>();

            foreach (BuiltInCategory category in new[] { BuiltInCategory.OST_Doors, BuiltInCategory.OST_Windows })
            {
                foreach (Element element in new FilteredElementCollector(doc)
                             .OfCategory(category)
                             .WhereElementIsNotElementType())
                {
                    ElementId hostId = HostId(element);
                    if (hostId == ElementId.InvalidElementId)
                    {
                        continue;
                    }

                    double area = OpeningArea(doc, element);
                    if (area <= 0)
                    {
                        continue;
                    }

                    result[hostId] = result.TryGetValue(hostId, out double old) ? old + area : area;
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

        private static double OpeningArea(Document doc, Element element)
        {
            Element? type = doc.GetElement(element.GetTypeId());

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
                return width * height;
            }

            try
            {
                BoundingBoxXYZ? box = element.get_BoundingBox(null);
                if (box is not null)
                {
                    double dx = Math.Abs(box.Max.X - box.Min.X);
                    double dy = Math.Abs(box.Max.Y - box.Min.Y);
                    double dz = Math.Abs(box.Max.Z - box.Min.Z);
                    return Math.Min(dx, dy) * dz;
                }
            }
            catch (Exception)
            {
                // O'lcham olinmadi.
            }

            return 0;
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
    }
}
