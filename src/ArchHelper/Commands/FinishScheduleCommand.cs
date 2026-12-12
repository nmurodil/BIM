using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvali (ведомость отделки помещений).
    /// Xonalar o'qiladi, jadval oynada ko'rsatiladi.
    /// "Jadvalni yaratish" bosilsa Revit jadvali (schedule) yasaladi.
    /// Eshik va deraza markalarini foydalanuvchi o'zi qo'yadi; plugin o'sha markalarni o'qiydi.
    /// Devor maydoni: xona perimetri x balandlik - eshik/deraza teshiklari.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class FinishScheduleCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<FinishRow> rows = FinishScheduleData.Collect(doc);

            if (rows.Count == 0)
            {
                TaskDialog.Show("BIM", "Loyihada joylashtirilgan xona topilmadi.\n\n" +
                    "Avval xonalarni (Room) modelga qo'ying.");
                return Result.Cancelled;
            }

            bool create;
            using (FinishScheduleForm form = new FinishScheduleForm(rows))
            {
                create = form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.CreateSchedule;
            }

            if (create)
            {
                TaskDialog.Show("BIM - Ichki pardozlash", FinishScheduleWriter.Create(doc, rows));
            }

            return Result.Succeeded;
        }
    }
}
