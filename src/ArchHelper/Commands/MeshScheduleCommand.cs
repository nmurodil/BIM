using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "To'r jadvali": modeldagi devorlar uchun to'r armatura jadvalini yaratadi.
    /// Har 525 mm balandlikda qator olinadi, eshik/deraza ochilishlari ayiriladi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class MeshScheduleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            TaskDialog.Show("BIM - To'r jadvali", MeshScheduleWriter.Create(doc));
            return Result.Succeeded;
        }
    }
}
