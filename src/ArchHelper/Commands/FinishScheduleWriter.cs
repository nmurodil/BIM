using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvalini Revit jadvali (schedule) qilib yaratadi.
    /// Qiymatlar xona parametrlariga yoziladi, jadval o'sha parametrlardan o'qiydi.
    /// Sheet va list yasalmaydi: foydalanuvchi jadvalni o'zi listga tortadi.
    /// </summary>
    internal static class FinishScheduleWriter
    {
        /// <summary>Loyihada yasaladigan jadval nomi.</summary>
        public const string ScheduleName = "Ichki pardozlash jadvali";

        /// <summary>Eski nomlar: shu nomdagi jadval bo'lsa o'chiriladi.</summary>
        private static readonly string[] LegacyNames =
        {
            "BIM jadvallari - Ichki pardozlash",
        };

        /// <summary>Xona qiymatlarini yozadi va Revit jadvalini yaratadi.</summary>
        public static string Create(Document doc, IReadOnlyList<FinishRow> rows)
        {
            using Transaction transaction = new Transaction(doc, "BIM ichki pardozlash jadvali");

            try
            {
                transaction.Start();

                string note;
                FinishParams.Ensure(doc, rows, out note);
                FinishParams.Write(doc, rows);

                // Eski jadval har qanday holatda o'chiriladi.
                RemoveLegacy(doc);

                ViewSchedule schedule = Prepare(doc, rows);

                transaction.Commit();

                string text = "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                              rows.Count + " xona, " + schedule.Definition.GetFieldCount() + " ustun.\n" +
                              "Project Browser > Schedules/Quantities (Jadvallar) ichida turadi.";

                if (note.Length > 0)
                {
                    text += "\n" + note;
                }

                return text;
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

        /// <summary>Jadval bormi: ustunlari to'liq bo'lsa o'shani qaytaradi, aks holda yangidan yasaydi.</summary>
        private static ViewSchedule Prepare(Document doc, IReadOnlyList<FinishRow> rows)
        {
            List<(string Header, ElementId Id)> columns = FinishParams.Columns(doc, rows);
            ViewSchedule? existing = Find(doc);

            if (existing is not null && Ready(existing, columns))
            {
                return existing;
            }

            if (existing is not null)
            {
                try
                {
                    doc.Delete(existing.Id);
                }
                catch (Exception)
                {
                    // Eski jadval o'chmasa, yangisi yasaladi.
                }
            }

            ViewSchedule schedule = ViewSchedule.CreateSchedule(doc, new ElementId(BuiltInCategory.OST_Rooms));
            schedule.Name = ScheduleName;

            ScheduleDefinition definition = schedule.Definition;
            definition.IsItemized = true;
            definition.ShowTitle = true;
            definition.ShowHeaders = true;

            ScheduleField? first = null;

            foreach ((string header, ElementId id) in columns)
            {
                try
                {
                    ScheduleField field = definition.AddField(ScheduleFieldType.Instance, id);
                    field.ColumnHeading = header;
                    first ??= field;

                    // Yuza ustunlari uchun "Jami" satrida yig'indi chiqadi.
                    if (field.CanTotal())
                    {
                        field.DisplayType = ScheduleFieldDisplayType.Totals;
                    }
                }
                catch (Exception)
                {
                    // Ustun qo'shilmadi.
                }
            }

            if (first is not null)
            {
                try
                {
                    definition.AddSortGroupField(new ScheduleSortGroupField(first.FieldId, ScheduleSortOrder.Ascending));
                }
                catch (Exception)
                {
                    // Tartib qo'yilmadi, jadval baribir chiqadi.
                }
            }

            try
            {
                definition.ShowGrandTotal = true;
                definition.ShowGrandTotalTitle = false;
            }
            catch (Exception)
            {
                // "Jami" satri qo'shilmadi.
            }

            return schedule;
        }

        /// <summary>Jadval qayta yasalishi kerakmi: yo'q yoki ustunlari hozirgi sastavlarga mos emas.</summary>
        public static bool NeedsRebuild(Document doc, IReadOnlyList<FinishRow> rows)
        {
            ViewSchedule? existing = Find(doc);
            return existing is null || !Ready(existing, FinishParams.Columns(doc, rows));
        }

        /// <summary>Eski nomdagi jadvalni o'chiradi: ikkita bir xil jadval qolmasin.</summary>
        private static void RemoveLegacy(Document doc)
        {
            // Avval ro'yxat yig'iladi, keyin o'chiriladi: o'chirish paytida
            // kollektor bo'ylab yurish Revit xatosini beradi.
            List<ElementId> legacy = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .Where(item => LegacyNames.Any(name =>
                    string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
                .Select(item => item.Id)
                .ToList();

            foreach (ElementId id in legacy)
            {
                try
                {
                    doc.Delete(id);
                }
                catch (Exception)
                {
                    // O'chmasa, yangi jadval baribir yasaladi.
                }
            }
        }

        private static ViewSchedule? Find(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => item.Name == ScheduleName);
        }

        private static bool Ready(ViewSchedule schedule, IReadOnlyList<(string Header, ElementId Id)> columns)
        {
            try
            {
                ScheduleDefinition definition = schedule.Definition;
                if (columns.Count == 0 || definition.GetFieldCount() != columns.Count)
                {
                    return false;
                }

                for (int index = 0; index < columns.Count; index++)
                {
                    ScheduleField field = definition.GetField(index);
                    if (field.ParameterId != columns[index].Id || field.ColumnHeading != columns[index].Header)
                    {
                        return false;
                    }
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
