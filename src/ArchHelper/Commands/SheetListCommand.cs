using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Listlar jadvali: loyihadagi mavjud listlarni o'zi oladi va
    /// jadvalga list nomini avtomatik yozadi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class SheetListCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            TaskDialog.Show("BIM - Listlar jadvali", SheetListWriter.Create(doc));
            return Result.Succeeded;
        }
    }
}
