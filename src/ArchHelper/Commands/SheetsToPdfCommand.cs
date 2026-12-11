using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using DialogResult = System.Windows.Forms.DialogResult;
using FolderBrowserDialog = System.Windows.Forms.FolderBrowserDialog;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Modeldagi barcha sheetlarni bitta PDF faylga chiqaradi.
    /// Sahifalar tartibi: sheet raqami bo'yicha (A-1, A-2, A-10 ...).
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class SheetsToPdfCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("ArchHelper", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<ViewSheet> sheets = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Where(sheet => !sheet.IsPlaceholder)
                .OrderBy(sheet => sheet.SheetNumber, NaturalStringComparer.Instance)
                .ToList();

            if (sheets.Count == 0)
            {
                TaskDialog.Show("ArchHelper", "Loyihada sheet topilmadi.");
                return Result.Cancelled;
            }

            string nearFolder = GetProjectFolder(doc);

            TaskDialog choice = new TaskDialog("ArchHelper - Sheets PDF");
            choice.MainInstruction = sheets.Count + " ta sheet bitta PDF ga chiqariladi.";
            choice.MainContent = "PDF qayerga saqlansin?";
            choice.AddCommandLink(
                TaskDialogCommandLinkId.CommandLink1,
                "Qo'lda tanlash",
                "Papka oynasi ochiladi va joyni o'zingiz ko'rsatasiz.");

            if (nearFolder.Length > 0)
            {
                choice.AddCommandLink(
                    TaskDialogCommandLinkId.CommandLink2,
                    "Loyiha yoniga",
                    Path.Combine(nearFolder, "PDF"));
            }

            choice.CommonButtons = TaskDialogCommonButtons.Cancel;

            TaskDialogResult choiceResult = choice.Show();

            string? folder;
            if (choiceResult == TaskDialogResult.CommandLink2 && nearFolder.Length > 0)
            {
                folder = Path.Combine(nearFolder, "PDF");
            }
            else if (choiceResult == TaskDialogResult.CommandLink1)
            {
                folder = AskFolder(nearFolder.Length > 0 ? Path.Combine(nearFolder, "PDF") : nearFolder);
            }
            else
            {
                return Result.Cancelled;
            }

            if (folder is null)
            {
                return Result.Cancelled;
            }

            Directory.CreateDirectory(folder);

            string fileName = MakeFileName(doc.Title);
            string fullPath = Path.Combine(folder, fileName + ".pdf");

            PDFExportOptions options = new PDFExportOptions
            {
                Combine = true,
                FileName = fileName,
                ColorDepth = ColorDepthType.Color,
                PaperFormat = ExportPaperFormat.Default,
                HideCropBoundaries = true,
                HideScopeBoxes = true,
                HideReferencePlane = true,
                HideUnreferencedViewTags = true,
                MaskCoincidentLines = true,
            };

            List<ElementId> sheetIds = sheets.Select(sheet => sheet.Id).ToList();
            bool success = doc.Export(folder, sheetIds, options);

            if (!success)
            {
                TaskDialog.Show("ArchHelper", "PDF chiqarilmadi. Revit log faylini tekshiring.");
                return Result.Failed;
            }

            TaskDialog dialog = new TaskDialog("ArchHelper - Sheets PDF");
            dialog.MainInstruction = sheets.Count + " ta sheet bitta PDF ga chiqarildi.";
            dialog.MainContent = fullPath;
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Papkani ochish");
            if (dialog.Show() == TaskDialogResult.CommandLink1)
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + fullPath + "\"")
                {
                    UseShellExecute = true,
                });
            }

            return Result.Succeeded;
        }

        /// <summary>Loyiha (.rvt) turgan papka. Saqlanmagan loyihada bo'sh satr.</summary>
        private static string GetProjectFolder(Document doc)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(doc.PathName))
                {
                    return string.Empty;
                }

                return Path.GetDirectoryName(doc.PathName) ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Papka tanlash oynasi. Bekor qilinsa null.</summary>
        private static string? AskFolder(string suggested)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "PDF saqlanadigan papkani tanlang";
                dialog.UseDescriptionForTitle = true;

                if (suggested.Length > 0 && Directory.Exists(suggested))
                {
                    dialog.SelectedPath = suggested;
                }
                else
                {
                    dialog.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                }

                return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
            }
        }

        private static string MakeFileName(string docTitle)
        {
            string raw = string.IsNullOrWhiteSpace(docTitle) ? "Model" : docTitle;
            char[] invalid = Path.GetInvalidFileNameChars();
            string clean = new string(raw.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            return clean + "_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// "A-2" ni "A-10" dan oldin qo'yadi (sonni son sifatida solishtiradi).
    /// </summary>
    internal sealed class NaturalStringComparer : IComparer<string>
    {
        public static readonly NaturalStringComparer Instance = new NaturalStringComparer();

        public int Compare(string? x, string? y)
        {
            x ??= string.Empty;
            y ??= string.Empty;

            int i = 0;
            int j = 0;

            while (i < x.Length && j < y.Length)
            {
                if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
                {
                    int startX = i;
                    int startY = j;
                    while (i < x.Length && char.IsDigit(x[i])) i++;
                    while (j < y.Length && char.IsDigit(y[j])) j++;

                    string numberX = x.Substring(startX, i - startX).TrimStart('0');
                    string numberY = y.Substring(startY, j - startY).TrimStart('0');

                    if (numberX.Length != numberY.Length) return numberX.Length - numberY.Length;

                    int numberCompare = string.CompareOrdinal(numberX, numberY);
                    if (numberCompare != 0) return numberCompare;
                }
                else
                {
                    int charCompare = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                    if (charCompare != 0) return charCompare;
                    i++;
                    j++;
                }
            }

            return (x.Length - i) - (y.Length - j);
        }
    }
}
