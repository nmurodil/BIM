using System;
using System.Reflection;
using Autodesk.Revit.UI;

namespace ArchHelper
{
    /// <summary>
            /// Plugin ishga tushganda Revit lentasiga (ribbon) "BIM" tabini qo'shadi.
    /// </summary>
    public class App : IExternalApplication
    {
        public const string TabName = "BIM";
        private const string PanelName = "Loyiha";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                CreateRibbon(application);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("ArchHelper", "Panel yaratilmadi: " + ex.Message);
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        private static void CreateRibbon(UIControlledApplication application)
        {
            // Tab allaqachon bor bo'lsa, xato bermasdan o'tib ketamiz.
            try
            {
                application.CreateRibbonTab(TabName);
            }
            catch (Exception)
            {
                // Tab mavjud.
            }

            RibbonPanel panel = application.CreateRibbonPanel(TabName, PanelName);
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            PushButtonData library = new PushButtonData(
                "ArchHelperLibrary",
                "Kutubxona",
                assemblyPath,
                "ArchHelper.Commands.FamilyLibraryCommand")
            {
                ToolTip = "Papkadagi oilalarni (mebel, santexnika, eshik...) rasmi bilan ko'rsatadi va loyihaga yuklaydi.",
                LongDescription = "Kutubxona oynasi: katta rasmlar, qidiruv, bo'lim bo'yicha tanlash.\n" +
                    "Tanlangan oilani loyihaga yuklash yoki modelda joylashtirish mumkin.",
            };
            panel.AddItem(library);

            PushButtonData modelInfo = new PushButtonData(
                "ArchHelperModelInfo",
                "Model\nInfo",
                assemblyPath,
                "ArchHelper.Commands.ModelInfoCommand")
            {
                ToolTip = "Modeldagi devor, eshik, deraza va xonalar sonini ko'rsatadi.",
            };
            panel.AddItem(modelInfo);

            PushButtonData roomsCsv = new PushButtonData(
                "ArchHelperRoomsCsv",
                "Rooms\nCSV",
                assemblyPath,
                "ArchHelper.Commands.ExportRoomsCsvCommand")
            {
                ToolTip = "Barcha xonalarni raqami, nomi, qavati va maydoni bilan CSV faylga chiqaradi.",
            };
            panel.AddItem(roomsCsv);

            PushButtonData sheetsPdf = new PushButtonData(
                "ArchHelperSheetsPdf",
                "Sheets\nPDF",
                assemblyPath,
                "ArchHelper.Commands.SheetsToPdfCommand")
            {
                ToolTip = "Barcha sheetlarni sheet raqami tartibida bitta PDF faylga chiqaradi.",
            };
            panel.AddItem(sheetsPdf);
        }
    }
}
