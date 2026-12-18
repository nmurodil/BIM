using System;
using System.Reflection;
using ArchHelper.Commands;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper
{
    /// <summary>
    /// Plugin ishga tushganda Revit lentasiga (ribbon) "BIM" tabini qo'shadi.
    /// </summary>
    public class App : IExternalApplication
    {
        public const string TabName = "BIM";

        private const string ProjectPanel = "Loyiha";

        private const string TablesPanel = "Arxitektura";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                CreateRibbon(application);

                // Model o'zgarganda jadval qiymatlari o'zi yangilanadi.
                BimUpdater.Register(application.ActiveAddInId);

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
            BimUpdater.Unregister(application.ActiveAddInId);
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

            RibbonPanel panel = application.CreateRibbonPanel(TabName, ProjectPanel);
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

            PushButtonData levels = new PushButtonData(
                "ArchHelperLevels",
                "Qavatlarni\nsozlash",
                assemblyPath,
                "ArchHelper.Commands.LevelsCommand")
            {
                ToolTip = "Qavatlar ro'yxatini ko'rsatadi va yangi qavat qo'shadi.",
                LongDescription = "Qavatlar orasidagi masofani metrda yozasiz va pastdagi qavatni tanlaysiz.\n" +
                    "Qo'shish tugmasi yangi qavatni shu masofada yuqoriga qo'yadi; bir nechta qavat qo'shish mumkin.\n" +
                    "Saqlash bosilganda yangi qavatlar loyihaga yoziladi.",
                Image = RibbonIcons.Levels(16),
                LargeImage = RibbonIcons.Levels(32),
            };
            panel.AddItem(levels);

            PulldownButtonData listsData = new PulldownButtonData("ArchHelperLists", "Listlar")
            {
                ToolTip = "Listlar bilan ishlash: tartiblash va yangi list qo'shish.",
                LongDescription = "\"Tartiblash\" mavjud listlar raqamini qayta yozadi." +
                    "\"List qo'shish\" yangi list yasaydi: nomini so'raydi, raqamni oldingi listlarga qarab o'zi tanlaydi.\n" +
                    "Ro'yxatdan kerakli amalni tanlang.",
                Image = RibbonIcons.Sheets(16),
                LargeImage = RibbonIcons.Sheets(32),
            };

            PulldownButton listsButton = (PulldownButton)panel.AddItem(listsData);

            listsButton.AddPushButton(new PushButtonData(
                "ArchHelperSheetNumber",
                "Tartiblash",
                assemblyPath,
                "ArchHelper.Commands.SheetNumberCommand")
            {
                ToolTip = "Listlar raqamini tartib bilan qayta yozadi: 00 listdan keyingi listlar tanlangan raqamdan boshlanadi.",
                LongDescription = "Oyna birinchi list qanday raqamlanishini so'raydi: 1, 2, 3 ... yoki 01, 02, 03 ... yoki boshqa (A-01).\n" +
                    "\"00\" raqamli list (betlik) o'zgarmaydi, undan keyingi listlar tartib bo'yicha raqamlanadi.\n" +
                    "Ro'yxatda har listning yangi raqami darhol ko'rinadi.",
                Image = RibbonIcons.Sort(16),
                LargeImage = RibbonIcons.Sort(32),
            });

            listsButton.AddPushButton(new PushButtonData(
                "ArchHelperSheetAdd",
                "List qo'shish",
                assemblyPath,
                "ArchHelper.Commands.SheetAddCommand")
            {
                ToolTip = "Yangi list yasaydi: list nomini so'raydi.",
                LongDescription = "Oyna list nomini so'raydi.\n" +
                    "Raqam oldingi listlarga qarab o'zi taklif qilinadi: oxirgi list 03 bo'lsa, yangi list 04 bo'ladi.\n" +
                    "Raqamni qo'lda ham o'zgartirsangiz bo'ladi; band raqam qabul qilinmaydi.",
                Image = RibbonIcons.SheetNew(16),
                LargeImage = RibbonIcons.SheetNew(32),
            });

            RibbonPanel tables = application.CreateRibbonPanel(TabName, TablesPanel);

            PushButtonData design = new PushButtonData(
                "ArchHelperFinishDesign",
                "Pardozlash",
                assemblyPath,
                "ArchHelper.Commands.FinishDesignCommand")
            {
                ToolTip = "Xonalar ro'yxati, tayyor shablonlar va har xona uchun devor, pol, shift pardozini tanlash.",
                LongDescription = "Chapda barcha xonalar turadi, yuqoridagi maydon filtrlaydi. Xonani tanlasangiz o'ngda pardoz menyusi ochiladi.\n" +
                    "Shablon: Sanuzel (1.5 m plitka), Oshxona, Yashash xonasi, Ofis va boshqa tayyor to'plamlar.\n" +
                    "Devor ikki zonaga bo'linadi: pastki (plitka) va yuqori (boyoq).\n" +
                    "Qatlamlar GOST tartibida: qalinlik, 1 m2 ga sarf va me'yor hujjati bilan.\n" +
                    "Ho'l xona uchun noto'g'ri material tanlansa ogohlantirish chiqadi.\n" +
                    "Spetsifikatsiya CSV faylga chiqadi. Saqlangan qiymat xona parametriga yozilib, \"Ichki pardozlash jadvali\" da ko'rinadi.",
                Image = RibbonIcons.Finish(16),
                LargeImage = RibbonIcons.Finish(32),
            };
            tables.AddItem(design);

            PushButtonData aiRender = new PushButtonData(
                "ArchHelperAiRender",
                "AI Render",
                assemblyPath,
                "ArchHelper.Commands.AiRenderCommand")
            {
                ToolTip = "Faol ko'rinishni AI yordamida render qiladi: uslub, xona turi, yorug'lik va ob-havoni tanlaysiz.",
                LongDescription = "KS_Plugin AI Render kabi oyna: Prompt, AI Engine, Render Style, Geometry Mode " +
                    "va Interior / Exterior / Floor Plan bo'limlari.\n" +
                    "Render bosilganda faol ko'rinish rasmi olinadi, AI uni qayta ishlaydi.\n" +
                    "Natija yangi \"AI Render - <ko'rinish>\" Drafting View ga rasm bo'lib qo'yiladi.\n" +
                    "Google Gemini kaliti ulangan; u rasm chiqarmasa bepul xizmat ishlatiladi.",
                Image = RibbonIcons.AiRender(16),
                LargeImage = RibbonIcons.AiRender(32),
            };
            tables.AddItem(aiRender);

            PulldownButtonData tablesData = new PulldownButtonData("ArchHelperTables", "Jadvallar")
            {
                ToolTip = "Jadval yaratish: ichki pardozlash, pol, eshik va derazalar, listlar.",
                LongDescription = "Ro'yxatdan jadval turini tanlang. Revit jadvali (schedule) " +
                    "Project Browser > Schedules/Quantities ichida \"BIM jadvallari\" nomi bilan yasaladi.\n" +
                    "Listga o'zingiz tortasiz.",
                Image = RibbonIcons.Finish(16),
                LargeImage = RibbonIcons.Finish(32),
            };

            PulldownButton tablesButton = (PulldownButton)tables.AddItem(tablesData);

            tablesButton.AddPushButton(new PushButtonData(
                "ArchHelperFinishSchedule",
                "Ichki pardozlash jadvali",
                assemblyPath,
                "ArchHelper.Commands.FinishScheduleCommand")
            {
                ToolTip = "Xonalar bo'yicha ichki pardozlash jadvalini ko'rsatadi va Revit jadvalini yaratadi.",
                LongDescription = "Ustunlar: xona, Shift sastavi, Devor sastavi, Pol sastavi, plintus, otkos. " +
                    "Har bir xil pardoz sastavi alohida ustunda turadi, oxirida Jami yuza.\nOynada \"Jadvalni yaratish\" ni bosing.",
                Image = RibbonIcons.Finish(16),
                LargeImage = RibbonIcons.Finish(32),
            });

            tablesButton.AddPushButton(new PushButtonData(
                "ArchHelperFloorSchedule",
                "Pol jadvali",
                assemblyPath,
                "ArchHelper.Commands.FloorScheduleCommand")
            {
                ToolTip = "Har bir xil pol sastavi uchun qator yasaydi: xonalar, belgi, chizma, sastav, jami maydon.",
                LongDescription = "Ustunlar: Xonalar, Satx (R, KGr...), Chizma (qatlamlar raqami), Pol sastavi, Maydon, m².\n" +
                    "Bir xil pol sastavli xonalar bitta qatorga yig'iladi, maydon jami bo'lib chiqadi.\n" +
                    "Oynada \"Jadvalni yaratish\" ni bosing.",
                Image = RibbonIcons.Finish(16),
                LargeImage = RibbonIcons.Finish(32),
            });

            tablesButton.AddPushButton(new PushButtonData(
                "ArchHelperSheetList",
                "Listlar jadvali",
                assemblyPath,
                "ArchHelper.Commands.SheetListCommand")
            {
                ToolTip = "Loyihadagi mavjud listlarni o'zi oladi va jadvalga list nomini avtomatik yozadi.",
                LongDescription = "Alohida ustun: list raqami, list nomi.\n" +
                    "Qatorlarni qo'lda yozish shart emas: yangi list qo'shsangiz jadval o'zi to'ladi.\n" +
                    "Jadval Project Browser > Schedules/Quantities ichida \"BIM jadvallari - Listlar\" nomi bilan yasaladi.",
                Image = RibbonIcons.Sheets(16),
                LargeImage = RibbonIcons.Sheets(32),
            });

            PushButtonData refresh = new PushButtonData(
                "ArchHelperRefresh",
                "Yangilash",
                assemblyPath,
                "ArchHelper.Commands.RefreshCommand")
            {
                ToolTip = "Pluginning hamma jadval qiymatlarini (eshik, deraza, ichki pardozlash) qayta hisoblaydi.",
                LongDescription = "Yangi eshik yoki deraza qo'shilgan bo'lsa, soni o'zgargan bo'lsa shu tugmani bosing.\n" +
                    "Eshik va deraza jadvali, ichki pardozlash jadvali joyida bo'lsa faqat qiymatlar yangilanadi.\n" +
                    "Jadval yo'q bo'lsa, qayta yasaladi.",
                Image = RibbonIcons.Refresh(16),
                LargeImage = RibbonIcons.Refresh(32),
            };
            tables.AddItem(refresh);

            tablesButton.AddPushButton(new PushButtonData(
                "ArchHelperOpeningSchedule",
                "Eshik va derazalar jadvali",
                assemblyPath,
                "ArchHelper.Commands.OpeningScheduleCommand")
            {
                ToolTip = "Eshik va deraza markalari bo'yicha jadval yaratadi: material, o'lcham, soni, maydon.",
                LongDescription = "Markani modelda o'zingiz qo'yasiz (\"Марка\" parametri).\n" +
                    "Jadval marka bo'yicha tartiblanadi: №, material, nomlanishi, kenglik, balandlik, soni, maydonlar.",
                Image = RibbonIcons.Mark(16),
                LargeImage = RibbonIcons.Mark(32),
            });

            tablesButton.AddPushButton(new PushButtonData(
                "ArchHelperMeshSchedule",
                "To'r jadvali",
                assemblyPath,
                "ArchHelper.Commands.MeshScheduleCommand")
            {
                ToolTip = "Devorlarga qo'yiladigan to'r (setka) uchun spetsifikatsiya jadvalini yaratadi.",
                LongDescription = "Loyihadagi devorlarni oladi: har 525 mm balandlikda to'r qatori hisoblanadi.\n" +
                    "Eshik va deraza ochilishiga tushgan qatorlar kengligi bo'yicha ayiriladi.\n" +
                    "To'r eni = devor qalinligi - 30 mm; bo'ylama Ø5 va ko'ndalang Ø3 sterjenlar, GOST 6727-80.\n" +
                    "Natija Project Browser > Schedules/Quantities ichida \"To'r jadvali\" bo'lib turadi.",
                Image = RibbonIcons.Sheets(16),
                LargeImage = RibbonIcons.Sheets(32),
            });
        }
    }
}
