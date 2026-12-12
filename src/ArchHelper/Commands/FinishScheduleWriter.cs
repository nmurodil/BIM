using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvalini Revit jadvali (schedule) qilib chizadi
    /// va "Ichki pardozlash" sheetiga qo'yadi.
    /// Ustunlar: №, xona, devor, devor yuzasi, pol, pol yuzasi, plintus, otkos.
    /// Revit jadvali xona parametrlaridan o'qiydi, shuning uchun model o'zgarsa jadval o'zi yangilanadi.
    /// </summary>
    internal static class FinishScheduleWriter
    {
        public const string SheetName = "Ichki pardozlash";

        public const string ScheduleName = "Ichki pardozlash ishlari";

        /// <summary>Eski versiya chizgan chizma ko'rinishi (o'chiriladi).</summary>
        private const string OldViewName = "Ichki pardozlash jadvali";

        private const double MmToFeet = 1.0 / 304.8;

        /// <summary>Loyihada shu jadval bormi.</summary>
        public static bool HasSchedule(Document doc)
        {
            return FindSchedule(doc) is not null;
        }

        /// <summary>
        /// Xona qiymatlarini yozadi va jadvalni sheetga qo'yadi.
        /// </summary>
        public static string Update(Document doc, IReadOnlyList<FinishRow> rows, out ViewSheet? sheet)
        {
            sheet = null;

            using Transaction transaction = new Transaction(doc, "Ichki pardozlash jadvali");

            try
            {
                transaction.Start();

                string note;
                FinishParams.Ensure(doc, out note);
                FinishParams.Write(doc, rows);

                ViewSheet target = FindSheet(doc) ?? CreateSheet(doc);
                ViewSchedule schedule = PrepareSchedule(doc);
                PlaceSchedule(doc, target, schedule);

                RemoveOldView(doc);

                transaction.Commit();
                sheet = target;

                string text = "Jadval \"" + SheetName + "\" sheetiga qo'yildi.\n" +
                              rows.Count + " xona, " + schedule.Definition.GetFieldCount() + " ustun.";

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

                Log(ex);
                return "Jadval yozilmadi: " + ex.Message;
            }
        }

        // ---------------------------------------------------------------- sheet

        private static ViewSheet? FindSheet(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .FirstOrDefault(item => item.Name == SheetName);
        }

        private static ViewSheet CreateSheet(Document doc)
        {
            ElementId titleBlock = ElementId.InvalidElementId;

            foreach (Element type in new FilteredElementCollector(doc)
                         .OfCategory(BuiltInCategory.OST_TitleBlocks)
                         .WhereElementIsElementType())
            {
                titleBlock = type.Id;
                break;
            }

            ViewSheet sheet = ViewSheet.Create(doc, titleBlock);
            sheet.Name = SheetName;
            return sheet;
        }

        // -------------------------------------------------------------- jadval

        private static ViewSchedule? FindSchedule(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => item.Name == ScheduleName);
        }

        /// <summary>Jadvalni tayyorlaydi: ustunlar to'liq bo'lsa o'zi qaytadi, aks holda yangidan yasaladi.</summary>
        private static ViewSchedule PrepareSchedule(Document doc)
        {
            ViewSchedule? existing = FindSchedule(doc);

            if (existing is not null && FieldsReady(doc, existing))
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
                    // Eski jadval o'chmasa, yangisi boshqa nom bilan yasaladi.
                }
            }

            ViewSchedule schedule = ViewSchedule.CreateSchedule(doc, new ElementId(BuiltInCategory.OST_Rooms));
            schedule.Name = ScheduleName;

            ScheduleDefinition definition = schedule.Definition;
            definition.IsItemized = true;
            definition.ShowTitle = true;
            definition.ShowHeaders = true;

            List<(string Header, ElementId Id)> columns = FinishParams.Columns(doc);

            ScheduleField? first = null;
            foreach ((string header, ElementId id) in columns)
            {
                try
                {
                    ScheduleField field = definition.AddField(ScheduleFieldType.Instance, id);
                    field.ColumnHeading = header;
                    first ??= field;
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
                definition.ShowGrandTotalTitle = true;
                definition.GrandTotalTitle = "Jami";
            }
            catch (Exception)
            {
                // "Jami" satri qo'shilmadi.
            }

            return schedule;
        }

        private static bool FieldsReady(Document doc, ViewSchedule schedule)
        {
            int expected = FinishParams.Columns(doc).Count;

            try
            {
                return schedule.Definition.GetFieldCount() >= expected && expected > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void PlaceSchedule(Document doc, ViewSheet sheet, ViewSchedule schedule)
        {
            ScheduleSheetInstance? instance = new FilteredElementCollector(doc, sheet.Id)
                .OfClass(typeof(ScheduleSheetInstance))
                .Cast<ScheduleSheetInstance>()
                .FirstOrDefault(item => item.ScheduleId == schedule.Id);

            if (instance is not null)
            {
                Centre(doc, sheet, instance);
                return;
            }

            instance = ScheduleSheetInstance.Create(doc, sheet.Id, schedule.Id, StartPoint(sheet));
            Centre(doc, sheet, instance);
        }

        /// <summary>Jadvalni sheet o'rtasiga qo'yadi.</summary>
        private static void Centre(Document doc, ViewSheet sheet, ScheduleSheetInstance instance)
        {
            try
            {
                BoundingBoxUV outline = sheet.Outline;
                double centerX = (outline.Min.U + outline.Max.U) / 2;
                double centerY = (outline.Min.V + outline.Max.V) / 2;

                if (Math.Abs(centerX) < 0.01 && Math.Abs(centerY) < 0.01)
                {
                    // Bo'sh sheet: A3 o'rtasi.
                    centerX = 210 * MmToFeet;
                    centerY = 148 * MmToFeet;
                }

                XYZ target = new XYZ(centerX, centerY, 0);
                XYZ current = instance.Point;

                BoundingBoxXYZ? box = instance.get_BoundingBox(sheet);
                if (box is not null)
                {
                    current = new XYZ((box.Min.X + box.Max.X) / 2, (box.Min.Y + box.Max.Y) / 2, 0);
                }

                instance.Point = new XYZ(
                    target.X + (instance.Point.X - current.X),
                    target.Y + (instance.Point.Y - current.Y),
                    0);
            }
            catch (Exception)
            {
                // Joylash o'zgarmasa, jadval o'z joyida qoladi.
            }
        }

        /// <summary>Jadvalning chap yuqori burchagi uchun joy (sheet chetidan 20 mm).</summary>
        private static XYZ StartPoint(ViewSheet sheet)
        {
            double left = 20 * MmToFeet;
            double top = (297 - 20) * MmToFeet;

            try
            {
                BoundingBoxUV outline = sheet.Outline;

                if (outline.Max.U - outline.Min.U > 100 * MmToFeet &&
                    outline.Max.V - outline.Min.V > 100 * MmToFeet)
                {
                    left = outline.Min.U + (20 * MmToFeet);
                    top = outline.Max.V - (20 * MmToFeet);
                }
            }
            catch (Exception)
            {
                // Sheet o'lchami olinmasa, A3 o'lchami ishlatiladi.
            }

            return new XYZ(left, top, 0);
        }

        /// <summary>Eski versiya qoldirgan chizma ko'rinishini o'chiradi.</summary>
        private static void RemoveOldView(Document doc)
        {
            List<ElementId> ids = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewDrafting))
                .Cast<ViewDrafting>()
                .Where(item => item.Name == OldViewName)
                .Select(item => item.Id)
                .ToList();

            foreach (ElementId id in ids)
            {
                try
                {
                    doc.Delete(id);
                }
                catch (Exception)
                {
                    // Eski ko'rinish o'chmadi.
                }
            }
        }

        /// <summary>Xato sababini faylga yozadi (keyingi safar tekshirish uchun).</summary>
        private static void Log(Exception ex)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "BIM-ichki-pardozlash.log");
                File.AppendAllText(path, DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
            }
            catch (Exception)
            {
                // Jurnal yozilmadi.
            }
        }
    }
}
