using System;
using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Yangilash" tugmasi: plugin jadval qiymatlarini qaytadan hisoblaydi.
    /// Eshik va deraza o'lchami, maydoni, turi; xona pardozlash qiymatlari yoziladi.
    /// Jadval yo'q bo'lsa yoki eski turda bo'lsa, qayta yasaladi.
    /// Model o'zgarganda buni bosish shart emas: updater o'zi yangilaydi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class RefreshCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            int openings = 0;
            int rooms = 0;

            try
            {
                // Parametrlar alohida tranzaksiyada yaratiladi va bog'lanadi:
                // keyingi tranzaksiyada ular elementlarda ko'rinadi.
                List<FinishRow> initial = FinishScheduleData.Collect(doc);
                using (Transaction setup = new Transaction(doc, "BIM parametrlar"))
                {
                    setup.Start();

                    string openingNote;
                    OpeningParams.Ensure(doc, out openingNote);

                    string finishNote;
                    FinishParams.Ensure(doc, initial, out finishNote);

                    setup.Commit();
                }

                using Transaction transaction = new Transaction(doc, "BIM yangilash");

                transaction.Start();

                doc.Regenerate();

                // Eshik va deraza: o'lcham, maydon, qisqa nom, tur, material.
                openings = OpeningParams.Write(doc);

                // Xona: devor, pol, plintus, otkos.
                List<FinishRow> rows = FinishScheduleData.Collect(doc);
                rooms = rows.Count;

                FinishParams.Write(doc, rows);

                transaction.Commit();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("BIM - Yangilash", "Yangilanmadi: " + ex.Message);
                return Result.Failed;
            }

            List<string> lines = new List<string>
            {
                "BIM yangilandi.",
                string.Empty,
                "Eshik va deraza: " + openings + " ta element, o'lcham va maydon yozildi.",
                "Xona: " + rooms + " ta, pardozlash qiymatlari yozildi.",
                string.Empty,
            };

            // Jadval joyida bo'lsa, faqat qiymatlar yangilanadi: sheetdan joyi siljimaydi.
            lines.Add(OpeningScheduleWriter.NeedsRebuild(doc)
                ? OpeningScheduleWriter.Create(doc, null)
                : "Eshik va deraza jadvali joyida: qiymatlar yangilandi.");

            lines.Add(string.Empty);

            List<FinishRow> current = FinishScheduleData.Collect(doc);
            if (FinishScheduleWriter.NeedsRebuild(doc, current))
            {
                lines.Add(FinishScheduleWriter.Create(doc, current));
            }
            else
            {
                lines.Add("Ichki pardozlash jadvali joyida: qiymatlar yangilandi.");
            }

            if (MeshScheduleWriter.Exists(doc))
            {
                lines.Add(string.Empty);
                lines.Add(MeshScheduleWriter.Create(doc));
            }

            TaskDialog.Show("BIM - Yangilash", string.Join(Environment.NewLine, lines));
            return Result.Succeeded;
        }
    }
}
