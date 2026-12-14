using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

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

        /// <summary>Revit element id. Hali loyihaga yozilmagan qavat uchun null.</summary>
        public long? LevelId { get; set; }

        /// <summary>Hozir aktiv bo'lgan qavat.</summary>
        public bool IsActive { get; set; }

        /// <summary>Oynada qavat yonidagi katakcha belgilangan.</summary>
        public bool IsChecked { get; set; }

        public override string ToString()
        {
            return Name + " — " + Elevation.ToString("0.00", CultureInfo.InvariantCulture) + " m";
        }
    }

    /// <summary>
    /// "Qavatlarni sozlash": mavjud qavatlarni ko'rsatadi, yangi qavat qo'shadi.
    /// Belgilangan qavatlar "Faollashtirish" bilan bir vaqtda tayyorlanadi:
    /// qavat yo'q bo'lsa yasaladi, reja ko'rinishi yasaladi va aktiv bo'ladi.
    /// "Saqlash" faqat qavatni yozadi, reja ko'rinishi yasamaydi.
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

            using (LevelsForm form = new LevelsForm(
                rows,
                activeLevelId,
                list => ActivateLevels(uidoc, list),
                list => CreateLevels(doc, list),
                row => RemovePlanView(uidoc, row)))
            {
                form.ShowDialog();
            }

            return Result.Succeeded;
        }

        /// <summary>
        /// Belgilangan qavatlarni tayyorlaydi: qavat yo'q bo'lsa yasaydi,
        /// reja ko'rinishini yasaydi va birinchisini aktiv qiladi.
        /// Xato bo'lsa matn qaytaradi.
        /// </summary>
        private static string? ActivateLevels(UIDocument uidoc, IReadOnlyList<LevelRow> rows)
        {
            if (rows.Count == 0)
            {
                return "Avval qavat yonidagi katakchani belgilang.";
            }

            Document doc = uidoc.Document;
            HashSet<string> usedNames = ExistingLevelNames(doc);
            List<ViewPlan> views = new List<ViewPlan>();

            try
            {
                using Transaction transaction = new Transaction(doc, "BIM qavat rejalari");
                transaction.Start();

                foreach (LevelRow row in rows)
                {
                    Level? level = FindLevel(doc, row);
                    if (level is null)
                    {
                        level = CreateLevel(doc, row, usedNames);
                    }

                    ViewPlan view = FindPlanView(doc, level) ?? CreatePlanView(doc, level);
                    SyncViewName(doc, level, view);
                    views.Add(view);
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                foreach (LevelRow row in rows)
                {
                    FindLevel(doc, row);
                }

                return "Qavat faollashtirilmadi: " + ex.Message;
            }

            try
            {
                uidoc.ActiveView = views[0];
            }
            catch (Exception ex)
            {
                return "Qavat rejasi tayyor, lekin aktiv bo'lmadi: " + ex.Message;
            }

            return null;
        }

        /// <summary>Yangi qavatlarni reja ko'rinishisiz loyihaga yozadi.</summary>
        private static string? CreateLevels(Document doc, IReadOnlyList<LevelRow> rows)
        {
            List<LevelRow> todo = rows.Where(row => FindLevel(doc, row) is null).ToList();
            if (todo.Count == 0)
            {
                return null;
            }

            HashSet<string> usedNames = ExistingLevelNames(doc);

            try
            {
                using Transaction transaction = new Transaction(doc, "BIM qavatlar");
                transaction.Start();

                foreach (LevelRow row in todo)
                {
                    CreateLevel(doc, row, usedNames);
                }

                transaction.Commit();
                return null;
            }
            catch (Exception ex)
            {
                foreach (LevelRow row in todo)
                {
                    row.LevelId = null;
                    row.IsNew = true;
                }

                return "Qavat qo'shilmadi: " + ex.Message;
            }
        }

        /// <summary>Qavatni loyihaga yozadi va qatorga uning Id sini beradi.</summary>
        private static Level CreateLevel(Document doc, LevelRow row, HashSet<string> usedNames)
        {
            Level level = Level.Create(doc, FromMeters(row.Elevation));

            string name = UniqueName(usedNames, row.Name);
            try
            {
                level.Name = name;
            }
            catch (Exception)
            {
                // Nom band bo'lsa Revit o'z nomini beradi.
            }

            usedNames.Add(level.Name);

            row.Name = level.Name;
            row.LevelId = level.Id.Value;
            row.IsNew = false;
            return level;
        }

        /// <summary>Qatorning qavatini topadi; qavat o'chirilgan bo'lsa qatorni yangilaydi.</summary>
        private static Level? FindLevel(Document doc, LevelRow row)
        {
            if (row.LevelId is null)
            {
                return null;
            }

            Level? level = doc.GetElement(new ElementId(row.LevelId.Value)) as Level;
            if (level is null)
            {
                row.LevelId = null;
                row.IsNew = true;
            }

            return level;
        }

        /// <summary>Qavatning reja ko'rinishini Project Browser'dan olib tashlaydi (o'chiradi).</summary>
        private static string? RemovePlanView(UIDocument uidoc, LevelRow row)
        {
            Document doc = uidoc.Document;
            Level? level = FindLevel(doc, row);
            if (level is null)
            {
                return "Bu qavat hali loyihaga yozilmagan.";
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

        /// <summary>
        /// Reja ko'rinishi yo'q bo'lsa yangisini yaratadi.
        /// Revit ko'rinishga qavat nomini o'zi beradi.
        /// </summary>
        private static ViewPlan CreatePlanView(Document doc, Level level)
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
                throw new InvalidOperationException("Reja tipi (ViewFamilyType) topilmadi.");
            }

            ViewPlan view = ViewPlan.Create(doc, type.Id, level.Id);
            if (view is null)
            {
                throw new InvalidOperationException("Reja ko'rinishi yaratilmadi: " + level.Name);
            }

            return view;
        }

        /// <summary>
        /// Ko'rinish nomi qavat nomidan farq qilsa (masalan "Qavat 5 2"),
        /// nom bo'sh bo'lsa qavat nomiga qaytaradi.
        /// </summary>
        private static void SyncViewName(Document doc, Level level, ViewPlan view)
        {
            if (string.Equals(view.Name, level.Name, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool taken = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Any(other => other.Id.Value != view.Id.Value
                    && string.Equals(other.Name, level.Name, StringComparison.OrdinalIgnoreCase));

            if (taken)
            {
                return;
            }

            try
            {
                view.Name = level.Name;
            }
            catch (Exception)
            {
                // Nom band bo'lsa eski nom qoladi.
            }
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

        private static HashSet<string> ExistingLevelNames(Document doc)
        {
            return new HashSet<string>(
                new FilteredElementCollector(doc)
                    .OfClass(typeof(Level))
                    .Cast<Level>()
                    .Select(level => level.Name),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Nom band bo'lsa oxiriga son qo'shadi.</summary>
        private static string UniqueName(HashSet<string> usedNames, string name)
        {
            string baseName = string.IsNullOrWhiteSpace(name) ? "Qavat" : name.Trim();

            if (!usedNames.Contains(baseName))
            {
                return baseName;
            }

            for (int number = 2; number < 1000; number++)
            {
                string candidate = baseName + " " + number;
                if (!usedNames.Contains(candidate))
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
