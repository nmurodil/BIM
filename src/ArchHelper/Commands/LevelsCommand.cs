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
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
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

            List<LevelRow> rows = levels.Select(level => new LevelRow
            {
                Name = level.Name,
                Elevation = ToMeters(level.Elevation),
            }).ToList();

            List<LevelRow> pending;

            using (LevelsForm form = new LevelsForm(rows))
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
