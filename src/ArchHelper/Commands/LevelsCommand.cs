using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using DialogResult = System.Windows.Forms.DialogResult;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Bitta qavat qatori: nomi va balandligi (metr).
    /// </summary>
    internal sealed class LevelRow
    {
        public string Name { get; set; } = string.Empty;

        public double Elevation { get; set; }

        public bool IsNew { get; set; }

        /// <summary>Revit element id (metr). Yangi qavat uchun null.</summary>
        public long? LevelId { get; set; }

        /// <summary>Hozir aktiv bo'lgan qavat.</summary>
        public bool IsActive { get; set; }

        public override string ToString()
        {
            return Name + " — " + Elevation.ToString("0.00", CultureInfo.InvariantCulture) + " m";
        }
    }

    /// <summary>
    /// "Qavatlarni sozlash": mavjud qavatlarni ko'rsatadi va yangi qavat qo'shadi.
    /// Yangi qavatning balandligi = tanlangan qavat balandligi + qavatlar orasidagi masofa.
    /// Masofa oynada metrda yoziladi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class LevelsCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument? uidoc = commandData.Application.ActiveUIDocument;
            Document? doc = uidoc?.Document;
            if (uidoc is null || doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            if (doc.IsFamilyDocument)
            {
                TaskDialog.Show("BIM - Qavatlarni sozlash", "Bu buyruq faqat loyiha (.rvt) faylida ishlaydi.");
                return Result.Cancelled;
            }

            List<Level> levels = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(level => level.Elevation)
                .ToList();

            long? activeLevelId = null;
            if (uidoc.ActiveView is ViewPlan activePlan && activePlan.GenLevel is not null)
            {
                activeLevelId = activePlan.GenLevel.Id.Value;
            }

            List<LevelRow> rows = levels.Select(level => new LevelRow
            {
                Name = level.Name,
                Elevation = ToMeters(level.Elevation),
                LevelId = level.Id.Value,
                IsActive = level.Id.Value == activeLevelId,
            }).ToList();

            List<LevelRow> pending;

            using (LevelsForm form = new LevelsForm(rows, activeLevelId, row => ActivateLevel(uidoc, row), row => RemovePlanView(uidoc, row)))
            {
                if (form.ShowDialog() != DialogResult.OK)
                {
                    return Result.Cancelled;
                }

                pending = form.NewLevels.ToList();
            }

            if (pending.Count == 0)
            {
                TaskDialog.Show("BIM - Qavatlarni sozlash", "Qo'shiladigan qavat belgilanmadi.");
                return Result.Cancelled;
            }

            HashSet<string> used = new HashSet<string>(
                levels.Select(level => level.Name),
                StringComparer.OrdinalIgnoreCase);

            List<string> lines = new List<string>();

            try
            {
                using Transaction transaction = new Transaction(doc, "BIM qavatlar");
                transaction.Start();

                foreach (LevelRow row in pending)
                {
                    Level level = Level.Create(doc, FromMeters(row.Elevation));

                    string name = UniqueName(used, row.Name);
                    try
                    {
                        level.Name = name;
                    }
                    catch (Exception)
                    {
                        // Nom band bo'lsa Revit o'z nomini beradi.
                    }

                    used.Add(name);
                    lines.Add(name + " — " + row.Elevation.ToString("0.00", CultureInfo.InvariantCulture) + " m");
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("BIM - Qavatlarni sozlash", "Qavat qo'shilmadi: " + ex.Message);
                return Result.Failed;
            }

            TaskDialog.Show(
                "BIM - Qavatlarni sozlash",
                pending.Count + " ta qavat qo'shildi:" + Environment.NewLine + Environment.NewLine +
                    string.Join(Environment.NewLine, lines));

            return Result.Succeeded;
        }

        /// <summary>Tanlangan qavatning reja ko'rinishini aktiv qiladi. Xato bo'lsa matn qaytaradi.</summary>
        private static string? ActivateLevel(UIDocument uidoc, LevelRow row)
        {
            if (row.LevelId is null)
            {
                return "Bu qavat hali saqlanmagan. Avval \"Saqlash\" ni bosing.";
            }

            Document doc = uidoc.Document;
            Level? level = doc.GetElement(new ElementId(row.LevelId.Value)) as Level;
            if (level is null)
            {
                return "Qavat topilmadi. Oynani yangilang.";
            }

            try
            {
                ViewPlan? view = FindPlanView(doc, level) ?? CreatePlanView(doc, level);
                if (view is null)
                {
                    return "Bu qavat uchun reja ko'rinishi topilmadi.";
                }

                if (uidoc.ActiveView.Id != view.Id)
                {
                    uidoc.ActiveView = view;
                }

                return null;
            }
            catch (Exception ex)
            {
                return "Qavat faollashtirilmadi: " + ex.Message;
            }
        }

        /// <summary>Qavatning reja ko'rinishini Project Browser'dan olib tashlaydi (o'chiradi).</summary>
        private static string? RemovePlanView(UIDocument uidoc, LevelRow row)
        {
            if (row.LevelId is null)
            {
                return "Bu qavat hali saqlanmagan.";
            }

            Document doc = uidoc.Document;
            Level? level = doc.GetElement(new ElementId(row.LevelId.Value)) as Level;
            if (level is null)
            {
                return "Qavat topilmadi. Oynani yangilang.";
            }

            ViewPlan? view = FindPlanView(doc, level);
            if (view is null)
            {
                return "Bu qavatning reja ko'rinishi yo'q.";
            }

            try
            {
                if (uidoc.ActiveView.Id == view.Id)
                {
                    ViewPlan? other = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewPlan))
                        .Cast<ViewPlan>()
                        .FirstOrDefault(candidate => !candidate.IsTemplate
                            && candidate.ViewType == ViewType.FloorPlan
                            && candidate.Id.Value != view.Id.Value);

                    if (other is null)
                    {
                        return "Boshqa reja ko'rinishi yo'q, shuning uchun o'chirib bo'lmaydi.";
                    }

                    uidoc.ActiveView = other;
                }

                using Transaction transaction = new Transaction(doc, "BIM qavat ko'rinishi o'chirish");
                transaction.Start();
                doc.Delete(view.Id);
                transaction.Commit();

                return null;
            }
            catch (Exception ex)
            {
                return "Ko'rinish o'chirilmadi: " + ex.Message;
            }
        }

        /// <summary>Qavatning mavjud reja ko'rinishi.</summary>
        private static ViewPlan? FindPlanView(Document doc, Level level)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewPlan))
                .Cast<ViewPlan>()
                .Where(view => !view.IsTemplate
                    && view.ViewType == ViewType.FloorPlan
                    && view.GenLevel is not null
                    && view.GenLevel.Id.Value == level.Id.Value)
                .OrderBy(view => view.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }

        /// <summary>Reja ko'rinishi yo'q bo'lsa yangisini yaratadi (yangi qavatlar uchun).</summary>
        private static ViewPlan? CreatePlanView(Document doc, Level level)
        {
            ViewFamilyType? type = null;
            ElementId? preferred = PreferredPlanTypeId(doc);
            if (preferred is not null && doc.GetElement(preferred) is ViewFamilyType preferredType)
            {
                type = preferredType;
            }

            type ??= new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(candidate => candidate.ViewFamily == ViewFamily.FloorPlan);

            if (type is null)
            {
                return null;
            }

            using Transaction transaction = new Transaction(doc, "BIM qavat ko'rinishi");
            transaction.Start();

            ViewPlan view = ViewPlan.Create(doc, type.Id, level.Id);

            try
            {
                view.Name = UniqueViewName(doc, level.Name);
            }
            catch (Exception)
            {
                // Nom band bo'lsa Revit o'z nomini beradi.
            }

            transaction.Commit();
            return view;
        }

        /// <summary>
        /// Loyihada qavat rejalari qaysi "Tip vida" bilan yasalgan bo'lsa, o'shani tanlaydi.
        /// Shu bilan yangi ko'rinish Project Browser'da o'sha guruhga tushadi.
        /// </summary>
        private static ElementId? PreferredPlanTypeId(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewPlan))
                .Cast<ViewPlan>()
                .Where(view => !view.IsTemplate
                    && view.ViewType == ViewType.FloorPlan
                    && view.GenLevel is not null)
                .GroupBy(view => view.GetTypeId().Value)
                .OrderByDescending(group => group.Count())
                .Select(group => group.First().GetTypeId())
                .FirstOrDefault(id => id is not null && id != ElementId.InvalidElementId);
        }

        /// <summary>Ko'rinish nomi takrorlanmasin.</summary>
        private static string UniqueViewName(Document doc, string name)
        {
            HashSet<string> used = new HashSet<string>(
                new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Select(view => view.Name),
                StringComparer.OrdinalIgnoreCase);

            string baseName = string.IsNullOrWhiteSpace(name) ? "Reja" : name.Trim();
            if (!used.Contains(baseName))
            {
                return baseName;
            }

            for (int number = 2; number < 1000; number++)
            {
                string candidate = baseName + " " + number;
                if (!used.Contains(candidate))
                {
                    return candidate;
                }
            }

            return baseName;
        }

        /// <summary>Nom band bo'lsa oxiriga son qo'shadi.</summary>
        private static string UniqueName(HashSet<string> used, string name)
        {
            string baseName = string.IsNullOrWhiteSpace(name) ? "Qavat" : name.Trim();

            if (!used.Contains(baseName))
            {
                return baseName;
            }

            for (int number = 2; number < 1000; number++)
            {
                string candidate = baseName + " " + number;
                if (!used.Contains(candidate))
                {
                    return candidate;
                }
            }

            return baseName;
        }

        private static double ToMeters(double internalUnits)
        {
            return UnitUtils.ConvertFromInternalUnits(internalUnits, UnitTypeId.Meters);
        }

        private static double FromMeters(double meters)
        {
            return UnitUtils.ConvertToInternalUnits(meters, UnitTypeId.Meters);
        }
    }
}
