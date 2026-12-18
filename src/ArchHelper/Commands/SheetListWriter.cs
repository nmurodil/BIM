using System;
using System.Linq;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Listlar (sheet) jadvalini yaratadi.
    /// Revit o'zi loyihadagi hamma listni oladi va jadvalga list nomini,
    /// list raqamini avtomatik yozadi. Foydalanuvchi qo'l bilan qator kiritmaydi.
    /// </summary>
    internal static class SheetListWriter
    {
        /// <summary>Loyihada yasaladigan jadval nomi.</summary>
        public const string ScheduleName = "BIM jadvallari - Listlar";

        /// <summary>Listlar jadvalini yaratadi yoki mavjudini qaytaradi.</summary>
        public static string Create(Document doc)
        {
            int count = CountSheets(doc);

            if (count == 0)
            {
                return "Loyihada list topilmadi.\n\nAvval listlar (sheet) yarating, keyin bu tugmani bosing.";
            }

            using Transaction transaction = new Transaction(doc, "BIM listlar jadvali");

            try
            {
                transaction.Start();

                ViewSchedule? existing = Find(doc);

                if (existing is not null)
                {
                    transaction.Commit();

                    return "Jadval allaqachon bor: \"" + existing.Name + "\"\n" +
                           count + " list, " + FieldCount(existing) + " ustun.\n" +
                           "Yangi list qo'shsangiz jadval o'zi to'ladi.";
                }

                ViewSchedule schedule = ViewSchedule.CreateSheetList(doc);
                schedule.Name = UniqueName(doc, ScheduleName);

                try
                {
                    ScheduleDefinition definition = schedule.Definition;
                    definition.ShowTitle = true;
                    definition.ShowHeaders = true;
                }
                catch (Exception)
                {
                    // Sarlavha sozlamasi qo'yilmadi, jadval baribir chiqadi.
                }

                transaction.Commit();

                return "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                       count + " list, " + FieldCount(schedule) + " ustun.\n" +
                       "List nomi va raqami jadvalga o'zi yozildi.\n" +
                       "Project Browser > Schedules/Quantities (Jadvallar) ichida turadi.";
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

                return "Jadval yaratilmadi: " + ex.Message;
            }
        }

        /// <summary>Loyihadagi listlar soni.</summary>
        public static int CountSheets(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Count(sheet => !sheet.IsPlaceholder);
        }

        private static ViewSchedule? Find(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => string.Equals(item.Name, ScheduleName, StringComparison.OrdinalIgnoreCase));
        }

        private static int FieldCount(ViewSchedule schedule)
        {
            try
            {
                return schedule.Definition.GetFieldCount();
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static string UniqueName(Document doc, string wanted)
        {
            bool exists = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .Any(item => item.Name == wanted);

            return exists ? wanted + " 2" : wanted;
        }
    }
}
