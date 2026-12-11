using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Kutubxona" tugmasi: papkadagi barcha .rfa oilalarni rasmi bilan ko'rsatadi
    /// va tanlanganini ochiq loyihaga yuklaydi yoki joylashtiradi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class FamilyLibraryCommand : IExternalCommand
    {
        private static Library.LibraryForm? _form;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            if (commandData.Application.ActiveUIDocument?.Document is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            if (_form is not null && !_form.IsDisposed)
            {
                _form.Activate();
                return Result.Succeeded;
            }

            Library.LibraryRequestHandler handler = new Library.LibraryRequestHandler();
            ExternalEvent externalEvent = ExternalEvent.Create(handler);

            Library.LibraryForm form = new Library.LibraryForm(commandData.Application, handler, externalEvent);
            handler.Form = form;

            form.FormClosed += (sender, args) =>
            {
                handler.Form = null;
                externalEvent.Dispose();
                _form = null;
            };

            _form = form;
            form.Show(form.OwnerWindow);

            return Result.Succeeded;
        }
    }
}
