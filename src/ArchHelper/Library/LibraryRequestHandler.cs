using System;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Library
{
    internal enum LibraryAction
    {
        /// <summary>Oilani faqat loyihaga yuklaydi.</summary>
        Load,

        /// <summary>Oilani yuklaydi va modelda joylashtirishni boshlaydi.</summary>
        Place,
    }

    internal sealed class LibraryJob
    {
        public string Path { get; set; } = string.Empty;

        public LibraryAction Action { get; set; }
    }

    /// <summary>
    /// Revit API faqat o'z oqimida ishlaydi. Shuning uchun oyna (modeless)
    /// ishni shu yerga topshiradi, bu yerda Revit oqimida bajariladi.
    /// </summary>
    internal sealed class LibraryRequestHandler : IExternalEventHandler
    {
        public LibraryForm? Form { get; set; }

        private LibraryJob? _job;

        public void Queue(LibraryJob job)
        {
            _job = job;
        }

        public string GetName()
        {
            return "BIM - kutubxona";
        }

        public void Execute(UIApplication app)
        {
            LibraryJob? job = _job;
            _job = null;

            if (job is null)
            {
                return;
            }

            UIApplication application = app;
            UIDocument? uidoc = application.ActiveUIDocument;
            Document? doc = uidoc?.Document;
            LibraryForm? form = Form;

            if (doc is null || uidoc is null)
            {
                form?.ReportResult("Loyiha ochilmagan. Avval loyihani oching.", true);
                return;
            }

            string familyName = Path.GetFileNameWithoutExtension(job.Path);
            Family? family = null;

            try
            {
                using (Transaction transaction = new Transaction(doc, "Kutubxonadan yuklash"))
                {
                    transaction.Start();
                    doc.LoadFamily(job.Path, FamilyLoadOptions.Instance, out family);
                    transaction.Commit();
                }
            }
            catch (Exception ex)
            {
                form?.ReportResult(familyName + " yuklanmadi. " + ex.Message, true);
                return;
            }

            // Oila allaqachon loyihada bo'lsa, mavjudini olamiz.
            family ??= new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .Cast<Family>()
                .FirstOrDefault(item => string.Equals(item.Name, familyName, StringComparison.OrdinalIgnoreCase));

            if (job.Action == LibraryAction.Load)
            {
                form?.ReportResult(familyName + " loyihaga yuklandi.", false);
                return;
            }

            FamilySymbol? symbol = family?
                .GetFamilySymbolIds()
                .Select(id => doc.GetElement(id))
                .OfType<FamilySymbol>()
                .FirstOrDefault();

            if (symbol is null)
            {
                form?.ReportResult(familyName + " yuklandi, lekin buni joylashtirib bo'lmaydi.", true);
                return;
            }

            try
            {
                if (!symbol.IsActive)
                {
                    using (Transaction transaction = new Transaction(doc, "Oilani faollashtirish"))
                    {
                        transaction.Start();
                        symbol.Activate();
                        transaction.Commit();
                    }
                }
            }
            catch (Exception ex)
            {
                form?.ReportResult("Oilani faollashtirishda xato: " + ex.Message, true);
                return;
            }

            form?.BeforePlacement();

            try
            {
                uidoc.PromptForFamilyInstancePlacement(symbol);
                form?.ReportResult(familyName + " joylashtirish tugadi.", false);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                form?.ReportResult("Joylashtirish bekor qilindi.", false);
            }
            catch (Exception ex)
            {
                form?.ReportResult("Joylashtirishda xato: " + ex.Message, true);
            }
            finally
            {
                form?.AfterPlacement();
            }
        }
    }

    /// <summary>
    /// Oila loyihada bo'lsa ham yuklashga ruxsat beradi.
    /// Loyihadagi qiymatlar o'zgarmaydi (overwrite = false).
    /// </summary>
    internal sealed class FamilyLoadOptions : IFamilyLoadOptions
    {
        public static readonly FamilyLoadOptions Instance = new FamilyLoadOptions();

        public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
        {
            overwriteParameterValues = false;
            return true;
        }

        public bool OnSharedFamilyFound(
            Family sharedFamily,
            bool familyInUse,
            out FamilySource source,
            out bool overwriteParameterValues)
        {
            source = FamilySource.Project;
            overwriteParameterValues = false;
            return true;
        }
    }
}
