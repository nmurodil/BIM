using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Ichki pardozlash jadvalini "Ichki pardozlash" sheetiga chizadi.
    /// Jadval alohida chizma ko'rinishida (drafting view) turadi va sheetga qo'yiladi.
    /// Mazmun o'zgarsa eski chiziq va yozuvlar o'chirilib, qaytadan chiziladi.
    /// </summary>
    internal static class FinishSheetWriter
    {
        public const string SheetName = "Ichki pardozlash";

        public const string ViewName = "Ichki pardozlash jadvali";

        private const double MmToFeet = 1.0 / 304.8;

        /// <summary>Loyihada jadval (chizma va sheet) bormi.</summary>
        public static bool HasTable(Document doc)
        {
            return FindView(doc) is not null;
        }

        /// <summary>
        /// Jadvalni sheetga yozadi. Mazmun o'zgarmagan bo'lsa hech narsa qilmaydi.
        /// </summary>
        public static string Update(Document doc, IReadOnlyList<FinishRow> rows, out ViewSheet? sheet)
        {
            sheet = null;

            FinishTable table = FinishTable.Build(rows);
            string hash = Hash(table.Signature());

            ViewSheet? existingSheet = FindSheet(doc);
            ViewDrafting? existingView = FindView(doc);

            if (existingSheet is not null &&
                existingView is not null &&
                ViewHash(existingView) == hash &&
                HasViewport(doc, existingSheet, existingView))
            {
                sheet = existingSheet;
                return "Jadval o'zgarmadi.";
            }

            using Transaction transaction = new Transaction(doc, "Ichki pardozlash jadvali");
            transaction.Start();

            try
            {
                ViewSheet target = existingSheet ?? CreateSheet(doc);
                ViewDrafting view = existingView ?? CreateView(doc);

                ClearView(doc, view);

                TableDrawing drawing = FinishTableLayout.Build(table);
                List<long> ids = new List<long>();
                Draw(doc, view, drawing, ids);

                view.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set(hash);

                try
                {
                    view.Scale = 1;
                }
                catch (Exception)
                {
                    // Masshtab o'zgarmasa, chizma ko'rinishi baribir chiqadi.
                }

                PlaceViewport(doc, target, view);

                transaction.Commit();
                sheet = target;

                return "Jadval \"" + SheetName + "\" sheetiga yozildi.\n" +
                       table.Rows.Count + " xona, " + (table.Columns.Count - 2) + " ustun.";
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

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

        private static ViewDrafting? FindView(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewDrafting))
                .Cast<ViewDrafting>()
                .FirstOrDefault(item => item.Name == ViewName);
        }

        private static ViewDrafting CreateView(Document doc)
        {
            ViewFamilyType? type = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(item => item.ViewFamily == ViewFamily.Drafting);

            if (type is null)
            {
                throw new InvalidOperationException("Drafting view turi topilmadi.");
            }

            ViewDrafting view = ViewDrafting.Create(doc, type.Id);
            view.Name = ViewName;
            view.CropBoxActive = false;
            return view;
        }

        /// <summary>Jadval chizmasi sheetda ko'rinib turibdimi.</summary>
        private static bool HasViewport(Document doc, ViewSheet sheet, View view)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Viewport))
                .Cast<Viewport>()
                .Any(item => item.ViewId == view.Id && item.SheetId == sheet.Id);
        }

        private static void PlaceViewport(Document doc, ViewSheet sheet, View view)
        {
            Viewport? viewport = new FilteredElementCollector(doc)
                .OfClass(typeof(Viewport))
                .Cast<Viewport>()
                .FirstOrDefault(item => item.ViewId == view.Id && item.SheetId == sheet.Id);

            if (viewport is null)
            {
                viewport = Viewport.Create(doc, sheet.Id, view.Id, new XYZ(0, 0, 0));
            }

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

                viewport.SetBoxCenter(new XYZ(centerX, centerY, 0));
            }
            catch (Exception)
            {
                // Joylash olinmasa, viewport o'z joyida qoladi.
            }
        }

        /// <summary>Chizma ichidagi eski chiziq va yozuvlarni o'chiradi.</summary>
        private static void ClearView(Document doc, View view)
        {
            List<ElementId> ids = new FilteredElementCollector(doc, view.Id)
                .WhereElementIsNotElementType()
                .Where(element => element is TextNote || element is CurveElement)
                .Select(element => element.Id)
                .ToList();

            for (int index = 0; index < ids.Count; index += 100)
            {
                List<ElementId> batch = ids.GetRange(index, Math.Min(100, ids.Count - index));

                try
                {
                    doc.Delete(batch);
                }
                catch (Exception)
                {
                    // Ba'zi elementlar allaqachon o'chirilgan bo'lishi mumkin.
                }
            }
        }

        // -------------------------------------------------------------- chizish

        private static void Draw(Document doc, View view, TableDrawing drawing, List<long> ids)
        {
            foreach (TableLine line in drawing.Lines)
            {
                XYZ start = new XYZ(line.X1 * MmToFeet, -line.Y1 * MmToFeet, 0);
                XYZ end = new XYZ(line.X2 * MmToFeet, -line.Y2 * MmToFeet, 0);

                if (start.DistanceTo(end) < 0.0001)
                {
                    continue;
                }

                ids.Add(doc.Create.NewDetailCurve(view, Line.CreateBound(start, end)).Id.Value);
            }

            foreach (TableText text in drawing.Texts)
            {
                XYZ origin = new XYZ(
                    text.X * MmToFeet,
                    -((text.Y + (text.SizeMm / 2)) * MmToFeet),
                    0);

                TextNoteOptions options = new TextNoteOptions(TextTypeFor(doc, text.SizeMm))
                {
                    HorizontalAlignment = HorizontalTextAlignment.Center,
                    Rotation = text.Rotated ? Math.PI / 2 : 0,
                };

                ids.Add(TextNote.Create(doc, view.Id, origin, text.Text, options).Id.Value);
            }
        }

        /// <summary>Yozuv turi: kerakli o'lchamga eng yaqin tur, bo'lmasa nusxa yaratiladi.</summary>
        private static ElementId TextTypeFor(Document doc, double sizeMm)
        {
            double target = sizeMm >= 4 ? 5 : 2.5;
            double targetFeet = target * MmToFeet;

            List<TextNoteType> types = new FilteredElementCollector(doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>()
                .ToList();

            TextNoteType? best = null;
            double bestDelta = double.MaxValue;

            foreach (TextNoteType type in types)
            {
                Parameter? parameter = type.get_Parameter(BuiltInParameter.TEXT_SIZE);
                if (parameter is null || parameter.StorageType != StorageType.Double)
                {
                    continue;
                }

                double delta = Math.Abs(parameter.AsDouble() - targetFeet);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    best = type;
                }
            }

            if (best is not null && bestDelta < 0.3 * MmToFeet)
            {
                return best.Id;
            }

            if (best is null)
            {
                return doc.GetDefaultElementTypeId(ElementTypeGroup.TextNoteType);
            }

            try
            {
                ElementType? copy = best.Duplicate("BIM " + target.ToString("0.##", CultureInfo.InvariantCulture) + " mm");
                copy?.get_Parameter(BuiltInParameter.TEXT_SIZE)?.Set(targetFeet);
                return copy is null ? best.Id : copy.Id;
            }
            catch (Exception)
            {
                return best.Id;
            }
        }

        // -------------------------------------------------------------- yordamchi

        private static string ViewHash(View view)
        {
            try
            {
                return view.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Jadval mazmuni uchun qisqa imzo (FNV-1a 64).</summary>
        private static string Hash(string text)
        {
            const ulong offset = 14695981039346656037;
            const ulong prime = 1099511628211;

            ulong hash = offset;
            foreach (char symbol in text)
            {
                hash ^= symbol;
                hash *= prime;
            }

            return hash.ToString("x16", CultureInfo.InvariantCulture);
        }
    }
}
