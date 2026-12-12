using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Eshik va deraza jadvali: avval oynada ko'rsatiladi, keyin Revit jadvali yasaladi.
    /// "№" ustuni modeldagi "Маркировка типоразмера" parametridan o'qiladi.
    /// Bitta jadval: tepada eshiklar, pastda derazalar.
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

            List<OpeningRow> rows = OpeningScheduleData.Collect(doc);

            if (rows.Count == 0)
            {
                TaskDialog.Show("BIM - Eshik va derazalar", "Loyihada eshik yoki deraza topilmadi.");
                return Result.Cancelled;
            }

            bool create;
            using (OpeningScheduleForm form = new OpeningScheduleForm(rows))
            {
                create = form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.CreateSchedule;
            }

            if (create)
            {
                TaskDialog.Show("BIM - Eshik va derazalar", OpeningScheduleWriter.Create(doc, rows));
            }

            return Result.Succeeded;
        }
    }
}
