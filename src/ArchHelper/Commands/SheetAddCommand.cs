using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// List qo'shish: nom va raqamni so'raydi.
    /// Yangi list oxirgi listdan nusxa oladi, faqat raqami va nomi boshqa bo'ladi.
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

            using (SheetAddForm form = new SheetAddForm(rows, next))
            {
                if (form.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                {
                    return Result.Cancelled;
                }

                string result = SheetNumbering.CreateSheet(
                    doc,
                    form.SheetName,
                    form.SheetNumber,
                    form.TemplateSheetId);

                TaskDialog.Show("BIM - List qo'shish", result);
            }

            return Result.Succeeded;
        }
    }
}
