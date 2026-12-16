using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// AI Render: KS_Plugin AI Render kabi sozlamalar oynasi ochiladi,
    /// faol ko'rinish AI orqali render qilinadi va natija yangi Drafting View ga qo'yiladi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class AiRenderCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument? ui = commandData.Application.ActiveUIDocument;
            if (ui is null)
            {
                TaskDialog.Show("AI Render", "Open a project first.");
                return Result.Cancelled;
            }

            using (AiRenderForm form = new AiRenderForm(ui))
            {
                if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
                    !string.IsNullOrEmpty(form.ResultViewName))
                {
                    TaskDialog.Show("AI Render",
                        "Render is ready.\n\nView: " + form.ResultViewName);
                }
            }

            return Result.Succeeded;
        }
    }
}
