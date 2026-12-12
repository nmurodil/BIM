using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Eshik va derazalar jadvali: "№" ustuni modeldagi "Маркировка типоразмера"
    /// parametridan o'qiladi. Bitta jadval: tepada eshiklar, pastda derazalar.
    /// Natija Revit jadvali (schedule) bo'lib Project Browser ga tushadi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class OpeningScheduleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            if (!OpeningParams.All(doc).Any())
            {
                TaskDialog.Show("BIM - Eshik va derazalar", "Loyihada eshik yoki deraza topilmadi.");
                return Result.Cancelled;
            }

            TaskDialog.Show("BIM - Eshik va derazalar", OpeningScheduleWriter.Create(doc));
            return Result.Succeeded;
        }
    }
}
