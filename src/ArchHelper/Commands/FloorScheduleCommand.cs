using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Pol jadvali: har bir xil pol sastavi bitta qatorda turadi.
    /// Xonalar, shartli belgi, qatlamlar chizmasi, ruscha sastav va jami maydon.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class FloorScheduleCommand : IExternalCommand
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
                TaskDialog.Show("BIM - Pol jadvali", "Loyihada joylashtirilgan xona topilmadi.\n\n" +
                    "Avval xonalarni (Room) modelga qo'ying.");
                return Result.Cancelled;
            }

            List<FloorTableRow> table = FinishFloorTable.Build(rows);

            if (table.Count == 0)
            {
                TaskDialog.Show("BIM - Pol jadvali", "Xonalarda pol sastavi topilmadi.\n\n" +
                    "Avval \"Pardozlash\" oynasida xonalarga pol materialini tanlang.");
                return Result.Cancelled;
            }

            bool create;
            using (FloorScheduleForm form = new FloorScheduleForm(table, rows.Count))
            {
                create = form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.CreateSchedule;
            }

            if (create)
            {
                TaskDialog.Show("BIM - Pol jadvali", FloorScheduleWriter.Create(doc, rows));
            }

            return Result.Succeeded;
        }
    }
}
