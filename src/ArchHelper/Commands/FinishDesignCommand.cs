using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// "Pardozlash" tugmasi: barcha xonalar ro'yxati chiqadi.
    /// Xona tanlanadi, devor ikki zona (pastki/yuqori), pol va shift pardozlari tanlanadi.
    /// Qiymatlar xona parametrlariga yoziladi, shuning uchun mavjud
    /// "Ichki pardozlash jadvali" o'zi yangilanadi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class FinishDesignCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            if (doc is null)
            {
                TaskDialog.Show("BIM", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<FinishDesignRow> rows = Collect(doc);

            if (rows.Count == 0)
            {
                TaskDialog.Show("BIM", "Loyihada joylashtirilgan xona topilmadi.\n\n" +
                    "Avval xonalarni (Room) modelga qo'ying.");
                return Result.Cancelled;
            }

            bool apply;
            using (FinishDesignForm form = new FinishDesignForm(rows))
            {
                apply = form.ShowDialog() == System.Windows.Forms.DialogResult.OK;
                rows = form.Rooms.ToList();
            }

            if (!apply)
            {
                return Result.Cancelled;
            }

            List<FinishDesignRow> changed = rows.Where(row => row.Done).ToList();

            if (changed.Count == 0)
            {
                TaskDialog.Show("BIM - Pardozlash", "Hech bir xona o'zgartirilmadi.");
                return Result.Cancelled;
            }

            string ensureNote;
            FinishParams.EnsureCommitted(doc, null, out ensureNote);

            try
            {
                using Transaction transaction = new Transaction(doc, "BIM pardozlash");
                transaction.Start();

                FinishParams.WriteDesign(doc, changed);

                transaction.Commit();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("BIM - Pardozlash", "Pardoz yozilmadi: " + ex.Message);
                return Result.Failed;
            }

            string text = FinishScheduleWriter.Create(doc, FinishScheduleData.Collect(doc));
            if (ensureNote.Length > 0)
            {
                text += "\n" + ensureNote;
            }

            TaskDialog.Show("BIM - Pardozlash",
                changed.Count + " xona pardozlandi.\n\n" + text);

            return Result.Succeeded;
        }

        /// <summary>Xonalar va ularning hozirgi pardoz sozlamalari.</summary>
        private static List<FinishDesignRow> Collect(Document doc)
        {
            List<FinishDesignRow> rows = new List<FinishDesignRow>();

            foreach (FinishRow row in FinishScheduleData.Collect(doc))
            {
                if (doc.GetElement(new ElementId(row.RoomIdValue)) is not Room room)
                {
                    continue;
                }

                double zone = Number(room, FinishParams.WallZone);

                // Parametrda qatlamlar zanjiri turadi; oynaga material nomi kerak.
                string bottom = Name(FinishCatalog.Walls,
                    row.WallFinish.Length > 0 ? row.WallFinish : "Emulsiya");
                string upper = Name(FinishCatalog.Walls, Text(room, FinishParams.WallUpper));

                rows.Add(new FinishDesignRow
                {
                    RoomIdValue = row.RoomIdValue,
                    Number = row.Number,
                    Name = row.Name,
                    Level = row.Level,
                    WallArea = row.WallArea,
                    WallPerimeter = row.WallPerimeter,
                    WallOpenings = row.WallOpenings,
                    FloorArea = row.FloorArea,
                    CeilingArea = row.CeilingArea,
                    ThresholdArea = row.ThresholdArea,
                    Height = row.Height,
                    WallBottom = bottom,
                    WallUpper = upper.Length > 0 ? upper : bottom,
                    ZoneHeight = zone,
                    Floor = Name(FinishCatalog.Floors,
                        row.FloorFinish.Length > 0 ? row.FloorFinish : "Laminat"),
                    Ceiling = Name(FinishCatalog.Ceilings, Text(room, FinishParams.CeilingKind)) is string ceiling &&
                              ceiling.Length > 0
                        ? ceiling
                        : "Emulsiya",
                });
            }

            return rows;
        }

        /// <summary>Jadval matnidan (qatlamlar zanjiri ham bo'lishi mumkin) material nomi.</summary>
        private static string Name(FinishCatalog.Finish[] list, string text)
        {
            FinishCatalog.Finish? finish = FinishCatalog.Resolve(list, text);
            return finish is not null ? finish.Name : (text ?? string.Empty).Trim();
        }

        private static string Text(Element element, string name)
        {
            Parameter? parameter = element.LookupParameter(name);
            if (parameter is null || parameter.StorageType != StorageType.String)
            {
                return string.Empty;
            }

            return (parameter.AsString() ?? string.Empty).Trim();
        }

        /// <summary>Uzunlik parametri metrda.</summary>
        private static double Number(Element element, string name)
        {
            Parameter? parameter = element.LookupParameter(name);
            if (parameter is null || parameter.StorageType != StorageType.Double)
            {
                return 0;
            }

            return parameter.AsDouble() * 0.3048;
        }
    }
}
