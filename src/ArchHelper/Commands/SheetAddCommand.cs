using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// List qo'shish: oyna list nomini so'raydi, raqam oldingi listlarga
    /// qarab o'zi taklif qilinadi (masalan 03 dan keyin 04).
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class SheetAddCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<SheetNumberRow> rows = SheetNumbering.Collect(doc);
            string next = SheetNumbering.NextNumber(rows);

            bool add;

            using (SheetAddForm form = new SheetAddForm(rows, next))
            {
                add = form.ShowDialog() == System.Windows.Forms.DialogResult.OK;

                if (!add)
                {
                    return Result.Cancelled;
                }

                TaskDialog.Show("BIM - List qo'shish", SheetNumbering.CreateSheet(doc, form.SheetName, form.SheetNumber));
            }

            return Result.Succeeded;
        }
    }
}
