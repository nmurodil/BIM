using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Modeldagi asosiy arxitektura elementlarini sanaydi.
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class ModelInfoCommand : IExternalCommand
    {
        private static readonly (string Label, BuiltInCategory Category)[] Items =
        {
            ("Devorlar", BuiltInCategory.OST_Walls),
            ("Eshiklar", BuiltInCategory.OST_Doors),
            ("Derazalar", BuiltInCategory.OST_Windows),
            ("Xonalar", BuiltInCategory.OST_Rooms),
            ("Pollar", BuiltInCategory.OST_Floors),
            ("Shiftlar", BuiltInCategory.OST_Ceilings),
            ("Zinapoyalar", BuiltInCategory.OST_Stairs),
        };

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("ArchHelper", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Loyiha: " + doc.Title);
            sb.AppendLine();

            foreach ((string label, BuiltInCategory category) in Items)
            {
                int count = new FilteredElementCollector(doc)
                    .OfCategory(category)
                    .WhereElementIsNotElementType()
                    .GetElementCount();

                sb.AppendLine(label + ": " + count);
            }

            TaskDialog.Show("ArchHelper - Model Info", sb.ToString());
            return Result.Succeeded;
        }
    }
}
