using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Listlarni tartiblash: "00" (betlik) listdan keyingi listlarga
    /// tartib bo'yicha yangi raqam beradi. Birinchi raqamni oyna so'raydi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class SheetNumberCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            System.Collections.Generic.List<SheetNumberRow> rows = SheetNumbering.Collect(doc);

            if (rows.Count == 0)
            {
                TaskDialog.Show("BIM - Tartiblash", "Loyihada list topilmadi.\n\nAvval listlar (sheet) yarating.");
                return Result.Cancelled;
            }

            bool apply;

            using (SheetNumberForm form = new SheetNumberForm(rows))
            {
                apply = form.ShowDialog() == System.Windows.Forms.DialogResult.OK;
            }

            if (!apply)
            {
                return Result.Cancelled;
            }

            TaskDialog.Show("BIM - Tartiblash", SheetNumbering.Apply(doc, rows));
            return Result.Succeeded;
        }
    }
}
