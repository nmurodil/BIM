using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// AI Render: foydalanuvchi binoni matnda tasvirlaydi,
    /// bepul AI xizmati shu tavsif bo'yicha rasm chizadi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class AiRenderCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            using (AiRenderForm form = new AiRenderForm())
            {
                form.ShowDialog();
            }

            return Result.Succeeded;
        }
    }
}
