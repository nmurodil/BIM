using System;
using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvali (ведомость отделки помещений).
    /// Xonalar o'qiladi, oyna ochiladi va jadval "Ichki pardozlash" sheetiga qo'yiladi.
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

            bool writeBack;
            using (FinishScheduleForm form = new FinishScheduleForm(rows))
            {
                writeBack = form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.WriteBack;
            }

            string text = writeBack ? WriteBack(doc, rows) : string.Empty;

            ViewSheet? sheet;
            text += (text.Length > 0 ? "\n\n" : string.Empty) +
                    FinishScheduleWriter.Update(doc, rows, out sheet);

            // Model o'zgarganda jadval o'zi yangilanadi.
            FinishTableSync.Hook(commandData.Application);

            if (sheet is not null)
            {
                try
                {
                    commandData.Application.ActiveUIDocument!.ActiveView = sheet;
                }
                catch (Exception)
                {
                    // Faol ko'rinishni almashtirib bo'lmadi; sheet baribir loyihada turadi.
                }
            }

            TaskDialog.Show("BIM - Ichki pardozlash", text);
            return Result.Succeeded;
        }

        /// <summary>Oynada kiritilgan pardoz kodlarini xona parametrlariga yozadi.</summary>
        private static string WriteBack(Document doc, List<FinishRow> rows)
        {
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

                    bool ceiling = FinishScheduleData.WriteFinish(room, FinishScheduleData.CeilingParameters, row.CeilingFinish);
                    bool wall = FinishScheduleData.WriteFinish(room, FinishScheduleData.WallParameters, row.WallFinish);
                    bool floor = FinishScheduleData.WriteFinish(room, FinishScheduleData.FloorParameters, row.FloorFinish);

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

            return text;
        }
    }
}
