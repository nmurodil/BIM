using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Pol jadvalini Revit jadvali (schedule) qilib yaratadi.
    /// Har bir xil pol sastavi bitta qatorda turadi: xonalar, belgi, chizma,
    /// sastav va jami maydon. Qiymatlar xona parametrlaridan o'qiladi.
    /// </summary>
    internal static class FloorScheduleWriter
    {
        /// <summary>Loyihada yasaladigan jadval nomi.</summary>
        public const string ScheduleName = "Pol jadvali";

        /// <summary>Eski nomlar: shu nomdagi jadval bo'lsa o'chiriladi.</summary>
        private static readonly string[] LegacyNames =
        {
            "BIM jadvallari - Pol",
        };

        private static readonly string[] Headings =
        {
            "Xonalar",
            "Satx",
            "Chizma",
            "Pol sastavi",
            "Maydon, m²",
        };

        /// <summary>Xona qiymatlarini yozadi va Revit jadvalini yaratadi.</summary>
        public static string Create(Document doc, IReadOnlyList<FinishRow> rows)
        {
            // Yozish paytida updater o'chirib turiladi: u tranzaksiya ichida
            // qayta yozib, Revit tranzaksiyani bekor qiladi.
            bool wasPaused = BimUpdater.Paused;
            BimUpdater.Paused = true;

            try
            {
                return CreateCore(doc, rows);
            }
            finally
            {
                BimUpdater.Paused = wasPaused;
            }
        }

        private static string CreateCore(Document doc, IReadOnlyList<FinishRow> rows)
        {
            // 1. Yangi parametrlarni alohida tranzaksiyada yaratib bog'laymiz.
            // Bog'langan parametrlar keyingi tranzaksiyada xonalarda ko'rinadi.
            string note = string.Empty;
            bool ensured;

            using (Transaction paramsTx = new Transaction(doc, "BIM pol jadvali parametrlari"))
            {
                try
                {
                    paramsTx.Start();
                    ensured = FinishParams.Ensure(doc, rows, out note);
                    paramsTx.Commit();
                }
                catch (Exception ex)
                {
                    if (paramsTx.HasStarted())
                    {
                        paramsTx.RollBack();
                    }

                    return "Pol jadvali yaratilmadi: " + ex.Message;
                }
            }

            if (!ensured && note.Length > 0)
            {
                return "Pol jadvali yaratilmadi: " + note;
            }

            try
            {
                doc.Regenerate();
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham davom etamiz.
            }

            // 2. Qiymatlarni yozib, jadvalni yasaymiz.
            using Transaction transaction = new Transaction(doc, "BIM pol jadvali");

            try
            {
                transaction.Start();

                FinishParams.Write(doc, rows);

                try
                {
                    doc.Regenerate();
                }
                catch (Exception)
                {
                    // Regenerate o'tmasa ham davom etamiz.
                }

                RemoveLegacy(doc);
                ViewSchedule schedule = Prepare(doc);

                transaction.Commit();

                int kinds = FinishFloorTable.Build(rows).Count;
                string text = "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                              kinds + " xil pol sastavi, " + rows.Count + " xona.\n" +
                              "Project Browser > Schedules/Quantities (Jadvallar) ichida turadi.\n" +
                              "Chizma rasmi jadval varag'ida (sheet) ko'rinadi.";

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

                return "Pol jadvali yaratilmadi: " + ex.Message;
            }
        }

        /// <summary>Jadval bormi: ustunlari mos bo'lsa o'shani qaytaradi, aks holda yangidan yasaydi.</summary>
        private static ViewSchedule Prepare(Document doc)
        {
            Room? room = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<Room>()
                .FirstOrDefault();

            if (room is null)
            {
                throw new InvalidOperationException("xona topilmadi.");
            }

            // Chizma ustuni: rasm parametri bo'lsa rasm, bo'lmasa qatlam raqamlari matni.
            string drawingParameter = room.LookupParameter(FinishParams.FloorDrawingImage) is null
                ? FinishParams.FloorDrawing
                : FinishParams.FloorDrawingImage;

            string[] parameters =
            {
                FinishParams.FloorRooms,
                FinishParams.FloorSymbol,
                drawingParameter,
                FinishParams.FloorComposition,
                FinishParams.FloorTotalArea,
            };

            ElementId[] ids = parameters
                .Select(name => room.LookupParameter(name)?.Id ?? ElementId.InvalidElementId)
                .ToArray();

            List<string> missing = new List<string>();
            for (int index = 0; index < parameters.Length; index++)
            {
                if (ids[index] == ElementId.InvalidElementId)
                {
                    missing.Add(parameters[index]);
                }
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException("parametr topilmadi: " + string.Join(", ", missing));
            }

            ViewSchedule? existing = Find(doc);
            if (existing is not null && Ready(existing, ids))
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
            definition.IsItemized = false;
            definition.ShowTitle = true;
            definition.ShowHeaders = true;
            definition.ShowGrandTotal = false;

            List<ScheduleField> fields = new List<ScheduleField>();

            for (int index = 0; index < parameters.Length; index++)
            {
                ScheduleField field = definition.AddField(ScheduleFieldType.Instance, ids[index]);
                field.ColumnHeading = Headings[index];

                if (index == 2 && drawingParameter == FinishParams.FloorDrawingImage)
                {
                    try
                    {
                        field.SheetColumnWidth = 0.55;
                        field.GridColumnWidth = 0.55;
                    }
                    catch (Exception)
                    {
                        // Ustun kengligi sozlanmadi.
                    }
                }

                if (index == parameters.Length - 1)
                {
                    try
                    {
                        if (field.CanTotal())
                        {
                            field.DisplayType = ScheduleFieldDisplayType.Totals;
                        }
                    }
                    catch (Exception)
                    {
                        // Yig'indi sozlanmadi.
                    }
                }

                fields.Add(field);
            }

            // Bir xil sastav bitta qatorga yig'iladi.
            try
            {
                ScheduleField composition = fields[3];
                definition.AddSortGroupField(new ScheduleSortGroupField(composition.FieldId, ScheduleSortOrder.Ascending)
                {
                    ShowHeader = false,
                    ShowBlankLine = false,
                });
            }
            catch (Exception)
            {
                // Tartib qo'yilmadi.
            }

            // Pol sastavi bo'sh xonalar jadvalga kirmaydi.
            try
            {
                definition.AddFilter(new ScheduleFilter(fields[3].FieldId, ScheduleFilterType.HasValue));
            }
            catch (Exception)
            {
                // Filtr qo'yilmadi.
            }

            try
            {
                doc.Regenerate();

                // Filtr hamma qatorni yashirsa, filtrsiz qoldiramiz.
                int? bodyRows = Rows(schedule);
                if (bodyRows == 0)
                {
                    definition.ClearFilters();
                }
            }
            catch (Exception)
            {
                // Regenerate o'tmasa ham jadval qoladi.
            }

            return schedule;
        }

        /// <summary>Eski nomdagi jadvalni o'chiradi.</summary>
        private static void RemoveLegacy(Document doc)
        {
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
                .FirstOrDefault(item => string.Equals(item.Name, ScheduleName, StringComparison.OrdinalIgnoreCase));
        }

        private static bool Ready(ViewSchedule schedule, ElementId[] ids)
        {
            try
            {
                ScheduleDefinition definition = schedule.Definition;
                if (definition.IsItemized || definition.GetFieldCount() != Headings.Length)
                {
                    return false;
                }

                for (int index = 0; index < Headings.Length; index++)
                {
                    ScheduleField field = definition.GetField(index);
                    if (field.ParameterId != ids[index] || field.ColumnHeading != Headings[index])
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

        private static int? Rows(ViewSchedule schedule)
        {
            try
            {
                return schedule.GetTableData().GetSectionData(SectionType.Body).NumberOfRows;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
