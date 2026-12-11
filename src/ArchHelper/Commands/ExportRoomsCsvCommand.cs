using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Xonalar ro'yxatini CSV faylga chiqaradi (raqam, nom, qavat, maydon m2).
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class ExportRoomsCsvCommand : IExternalCommand
    {
        private const double SquareMetersPerSquareFoot = 0.09290304;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("ArchHelper", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<Room> rooms = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<Room>()
                .OrderBy(room => room.Number)
                .ToList();

            if (rooms.Count == 0)
            {
                TaskDialog.Show("ArchHelper", "Loyihada xona topilmadi.");
                return Result.Cancelled;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Number,Name,Level,Area_m2");

            foreach (Room room in rooms)
            {
                sb.AppendLine(string.Join(",",
                    Quote(room.Number),
                    Quote(room.Name),
                    Quote(room.Level?.Name ?? string.Empty),
                    (room.Area * SquareMetersPerSquareFoot).ToString("0.00", CultureInfo.InvariantCulture)));
            }

            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "ArchHelper_rooms.csv");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));

            TaskDialog.Show("ArchHelper", rooms.Count + " xona chiqarildi:\n" + path);
            return Result.Succeeded;
        }

        private static string Quote(string? value)
        {
            value ??= string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
