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
                LongDescription = "Kutubxona oynasi: chapda papkalar, o'ngda katta rasmlar, qidiruv.\n" +
                    "Tanlangan oilani loyihaga yuklash yoki modelda joylashtirish mumkin.",
                Image = RibbonIcons.Library(16),
                LargeImage = RibbonIcons.Library(32),
            };
            panel.AddItem(library);

            PushButtonData sheetsPdf = new PushButtonData(
                "ArchHelperSheetsPdf",
                "Sheets\nPDF",
                assemblyPath,
                "ArchHelper.Commands.SheetsToPdfCommand")
            {
                ToolTip = "Barcha sheetlarni sheet raqami tartibida bitta PDF faylga chiqaradi.",
                Image = RibbonIcons.SheetsPdf(16),
                LargeImage = RibbonIcons.SheetsPdf(32),
            };
            panel.AddItem(sheetsPdf);

            RibbonPanel markPanel = application.CreateRibbonPanel(TabName, "Markirovka");

            PushButtonData finishSchedule = new PushButtonData(
                "ArchHelperFinishSchedule",
                "Ichki\npardozlash",
                assemblyPath,
                "ArchHelper.Commands.FinishScheduleCommand")
            {
                ToolTip = "Ichki pardozlash jadvalini oynada ko'rsatadi: devor, devor yuzasi, pol, pol yuzasi, plintus, otkos.",
                LongDescription = "Ustunlar: xona, devor, devor yuzasi, pol, pol yuzasi, plintus, otkos, eshik va deraza markalari.\n" +
                    "Devor maydoni: xona perimetri x balandlik - eshik/deraza teshiklari.\n" +
                    "Eshik va deraza markalarini o'zingiz qo'yasiz; jadval o'sha markalar bo'yicha tartiblanadi.\n" +
                    "Revit jadvali (schedule) yasalmaydi: kerak bo'lsa o'zingiz tuzasiz.",
                Image = RibbonIcons.Finish(16),
                LargeImage = RibbonIcons.Finish(32),
            };
            markPanel.AddItem(finishSchedule);
        }
    }
}
