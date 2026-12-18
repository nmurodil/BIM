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
            string note = string.Empty;

            // Yangi parametrlar alohida tranzaksiyada yaratiladi va bog'lanadi:
            // keyingi tranzaksiyada ular xonalarda ko'rinadi.
            try
            {
                using (Transaction setup = new Transaction(doc, "BIM ichki pardozlash parametrlari"))
                {
                    setup.Start();
                    FinishParams.Ensure(doc, rows, out note);
                    setup.Commit();
                }
            }
            catch (Exception ex)
            {
                return "Jadval yaratilmadi: " + ex.Message;
            }

            try
            {
                doc.Regenerate();
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham davom etamiz.
            }

            using Transaction transaction = new Transaction(doc, "BIM ichki pardozlash jadvali");

            try
            {
                transaction.Start();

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
            List<(string Header, ElementId Id, string Group)> columns = FinishParams.Columns(doc, rows);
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
            List<(string Group, int Index)> grouped = new List<(string Group, int Index)>();
            int fieldIndex = 0;

            foreach ((string header, ElementId id, string group) in columns)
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

                    if (group.Length > 0)
                    {
                        grouped.Add((group, fieldIndex));
                    }

                    fieldIndex++;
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

            GroupHeaders(doc, schedule, grouped);
            return schedule;
        }

        /// <summary>Bir xil turdagi ustunlar ustiga guruh sarlavhasini qo'yadi:
        /// "Shift, m²" bir necha sastav ustuni ustida bitta birlashgan katak bo'lib turadi.</summary>
        private static void GroupHeaders(Document doc, ViewSchedule schedule, List<(string Group, int Index)> grouped)
        {
            try
            {
                doc.Regenerate();
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham guruhlashga urinamiz.
            }

            int start = 0;
            while (start < grouped.Count)
            {
                int end = start;
                while (end + 1 < grouped.Count &&
                       grouped[end + 1].Group == grouped[start].Group &&
                       grouped[end + 1].Index == grouped[end].Index + 1)
                {
                    end++;
                }

                int left = grouped[start].Index;
                int right = grouped[end].Index;

                try
                {
                    if (schedule.CanGroupHeaders(0, left, 0, right))
                    {
                        schedule.GroupHeaders(0, left, 0, right, grouped[start].Group);
                    }
                }
                catch (Exception)
                {
                    // Guruh sarlavhasi qo'yilmadi, ustunlar baribir qoladi.
                }

                start = end + 1;
            }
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

        private static bool Ready(ViewSchedule schedule, IReadOnlyList<(string Header, ElementId Id, string Group)> columns)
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
