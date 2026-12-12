using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Modeldagi eshik va derazalarni tiporazmeri (o'lchami) bo'yicha markalaydi.
    /// Bir xil o'lchamdagi barcha elementlar bir xil marka oladi:
    /// eshiklar "D1", "D2" ...; derazalar "Ok1", "Ok2" ...
    /// Marka "Mark" (Марка) parametriga yoziladi.
    /// Faol planda tegishli teglar joylashtiriladi va jadval ko'rsatiladi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class MarkDoorsWindowsCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
            UIDocument? uidoc = commandData.Application.ActiveUIDocument;
            if (doc is null)
            {
                TaskDialog.Show("ArchHelper", "Ochiq loyiha topilmadi. Avval loyihani oching.");
                return Result.Cancelled;
            }

            List<Element> doors = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Doors)
                .WhereElementIsNotElementType()
                .ToList();

            List<Element> windows = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Windows)
                .WhereElementIsNotElementType()
                .ToList();

            if (doors.Count == 0 && windows.Count == 0)
            {
                TaskDialog.Show("ArchHelper", "Loyihada eshik va deraza topilmadi.");
                return Result.Cancelled;
            }

            List<MarkRow> allRows = new List<MarkRow>();
            int tagged = 0;

            using (Transaction transaction = new Transaction(doc, "Eshik va deraza markirovkasi"))
            {
                transaction.Start();

                allRows.AddRange(MarkGroup(doc, doors, "D", out int _));
                allRows.AddRange(MarkGroup(doc, windows, "Ok", out int _));

                // Faol planda teglar joylashtirish
                View? activeView = uidoc?.ActiveView;
                if (activeView is not null && IsPlanView(activeView))
                {
                    tagged = PlaceTags(doc, activeView, doors.Concat(windows).ToList());
                }

                transaction.Commit();
            }

            int doorTypes = allRows.Count(r => r.Mark.StartsWith("D"));
            int windowTypes = allRows.Count(r => r.Mark.StartsWith("Ok"));

            string summary =
                "Eshiklar: " + doorTypes + " ta tur, " + doors.Count + " ta element.\n" +
                "Derazalar: " + windowTypes + " ta tur, " + windows.Count + " ta element.\n" +
                "Marka \"Mark\" (Марка) parametriga yozildi." +
                (tagged > 0 ? "\nPlanga " + tagged + " ta teg qo'yildi." : "");

            MarkTableForm form = new MarkTableForm(allRows, summary);
            form.ShowDialog();

            return Result.Succeeded;
        }

        private static List<MarkRow> MarkGroup(Document doc, List<Element> elements, string prefix, out int typeCount)
        {
            // O'lcham bo'yicha guruhlash
            Dictionary<(int w, int h), List<Element>> groups = new Dictionary<(int, int), List<Element>>();

            foreach (Element element in elements)
            {
                (double wf, double hf) = GetSize(element, doc);
                int wmm = (int)Math.Round(wf * 304.8);
                int hmm = (int)Math.Round(hf * 304.8);
                if (wmm <= 0) wmm = 0;
                if (hmm <= 0) hmm = 0;

                var key = (wmm, hmm);
                if (!groups.TryGetValue(key, out List<Element>? list))
                {
                    list = new List<Element>();
                    groups[key] = list;
                }
                list.Add(element);
            }

            // O'lcham bo'yicha tartiblash (maydon, keyin eni)
            List<KeyValuePair<(int w, int h), List<Element>>> ordered = groups
                .OrderBy(pair => (long)pair.Key.w * pair.Key.h)
                .ThenBy(pair => pair.Key.w)
                .ThenBy(pair => pair.Key.h)
                .ToList();

            List<MarkRow> rows = new List<MarkRow>();
            int index = 1;
            foreach (KeyValuePair<(int w, int h), List<Element>> pair in ordered)
            {
                string mark = prefix + index;
                List<Element> group = pair.Value;

                foreach (Element element in group)
                {
                    SetMark(element, mark);
                }

                Element sample = group[0];
                string material = GetMaterial(sample, doc);
                double wf = pair.Key.w / 304.8;
                double hf = pair.Key.h / 304.8;
                double unitArea = wf * hf * 0.09290304;
                double totalArea = unitArea * group.Count;

                rows.Add(new MarkRow
                {
                    Mark = mark,
                    Material = material,
                    Dimensions = pair.Key.w + " x " + pair.Key.h,
                    Count = group.Count,
                    UnitArea = unitArea,
                    TotalArea = totalArea,
                });

                index++;
            }

            typeCount = ordered.Count;
            return rows;
        }

        private static (double width, double height) GetSize(Element element, Document doc)
        {
            Element? type = doc.GetElement(element.GetTypeId());

            double w = GetParamLength(element, "Width", "Ширина", "W");
            double h = GetParamLength(element, "Height", "Высота", "H");

            if (w <= 0 || h <= 0)
            {
                if (type is not null)
                {
                    w = GetParamLength(type, "Width", "Ширина", "W");
                    h = GetParamLength(type, "Height", "Высота", "H");
                }
            }

            // Built-in param fallbacks
            if (w <= 0)
            {
                try
                {
                    Parameter? bp = element.get_Parameter(BuiltInParameter.DOOR_WIDTH) ??
                                    element.get_Parameter(BuiltInParameter.WINDOW_WIDTH);
                    if (bp is not null && bp.StorageType == StorageType.Double && bp.AsDouble() > 0) w = bp.AsDouble();
                    else if (type is not null)
                    {
                        bp = type.get_Parameter(BuiltInParameter.DOOR_WIDTH) ?? type.get_Parameter(BuiltInParameter.WINDOW_WIDTH);
                        if (bp is not null && bp.StorageType == StorageType.Double && bp.AsDouble() > 0) w = bp.AsDouble();
                    }
                }
                catch { }
            }
            if (h <= 0)
            {
                try
                {
                    Parameter? bp = element.get_Parameter(BuiltInParameter.DOOR_HEIGHT) ??
                                    element.get_Parameter(BuiltInParameter.WINDOW_HEIGHT);
                    if (bp is not null && bp.StorageType == StorageType.Double && bp.AsDouble() > 0) h = bp.AsDouble();
                    else if (type is not null)
                    {
                        bp = type.get_Parameter(BuiltInParameter.DOOR_HEIGHT) ?? type.get_Parameter(BuiltInParameter.WINDOW_HEIGHT);
                        if (bp is not null && bp.StorageType == StorageType.Double && bp.AsDouble() > 0) h = bp.AsDouble();
                    }
                }
                catch { }
            }

            if (w <= 0 || h <= 0)
            {
                BoundingBoxXYZ? bb = element.get_BoundingBox(null);
                if (bb is not null)
                {
                    double dx = Math.Abs(bb.Max.X - bb.Min.X);
                    double dy = Math.Abs(bb.Max.Y - bb.Min.Y);
                    double dz = Math.Abs(bb.Max.Z - bb.Min.Z);
                    // eni = katta gorizontal, balandlik = vertikal
                    w = Math.Max(dx, dy);
                    h = dz > 0 ? dz : Math.Min(dx, dy);
                }
            }

            return (w, h);
        }

        private static double GetParamLength(Element element, params string[] names)
        {
            foreach (string name in names)
            {
                Parameter? p = element.LookupParameter(name);
                if (p is null) continue;
                if (p.StorageType == StorageType.Double)
                {
                    double v = p.AsDouble();
                    if (v > 0) return v;
                }
                else if (p.StorageType == StorageType.String)
                {
                    string? s = p.AsString();
                    if (!string.IsNullOrWhiteSpace(s) && double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double d) && d > 0)
                    {
                        // agar mm da berilgan bo'lsa, metrga? Revit length param odatda feet. String bo'lsa mm deb qabul qilamiz.
                        return d / 304.8;
                    }
                }
            }
            return 0;
        }

        private static string GetMaterial(Element element, Document doc)
        {
            Element? type = doc.GetElement(element.GetTypeId());
            string[] names = { "Материал", "Material", "Материал рамы", "Frame Material", "Материал полотна", "Construction Type", "Наименование" };
            foreach (string name in names)
            {
                Parameter? p = element.LookupParameter(name) ?? type?.LookupParameter(name);
                if (p is null) continue;
                string v = p.AsString() ?? p.AsValueString() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(v)) return v;
            }
            if (type is FamilySymbol fs && !string.IsNullOrWhiteSpace(fs.FamilyName)) return fs.FamilyName;
            return type?.Name ?? string.Empty;
        }

        private static void SetMark(Element element, string mark)
        {
            Parameter? parameter = element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);

            if (parameter is null || parameter.IsReadOnly)
            {
                parameter = element.LookupParameter("Марка");
            }

            if (parameter is null || parameter.IsReadOnly)
            {
                parameter = element.LookupParameter("Mark");
            }

            if (parameter is not null && !parameter.IsReadOnly)
            {
                parameter.Set(mark);
            }
        }

        private static bool IsPlanView(View view)
        {
            return view.ViewType == ViewType.FloorPlan ||
                   view.ViewType == ViewType.CeilingPlan ||
                   view.ViewType == ViewType.AreaPlan ||
                   view.ViewType == ViewType.EngineeringPlan;
        }

        private static int PlaceTags(Document doc, View view, List<Element> elements)
        {
            int count = 0;

            FamilySymbol? doorTag = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(BuiltInCategory.OST_DoorTags)
                .Cast<FamilySymbol>()
                .FirstOrDefault(s => s.IsActive);

            FamilySymbol? windowTag = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(BuiltInCategory.OST_WindowTags)
                .Cast<FamilySymbol>()
                .FirstOrDefault(s => s.IsActive);

            // already tagged element ids in this view
            HashSet<ElementId> taggedIds = new HashSet<ElementId>();
            foreach (IndependentTag t in new FilteredElementCollector(doc, view.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>())
            {
                foreach (Reference r in t.GetTaggedReferences())
                {
                    try { taggedIds.Add(r.ElementId); } catch { }
                }
            }

            foreach (Element el in elements)
            {
                if (taggedIds.Contains(el.Id)) continue;

                FamilySymbol? symbol = el.Category?.Id?.Value == (int)BuiltInCategory.OST_Doors
                    ? doorTag
                    : windowTag;
                if (symbol is null) continue;

                XYZ? point = GetElementPoint(el);
                if (point is null) continue;

                foreach (Reference reference in GetTagReferences(el, view))
                {
                    try
                    {
                        IndependentTag tag = IndependentTag.Create(doc, view.Id, reference, false, TagMode.TM_ADDBY_CATEGORY, TagOrientation.Horizontal, point);
                        if (tag is not null)
                        {
                            count++;
                            break;
                        }
                    }
                    catch
                    {
                        // Boshqa havolani sinab ko'ramiz.
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Teg uchun havolalar: avval elementning o'zi, keyin uning ko'rinadigan yuzalari.
        /// Revit ba'zi oilalarda element havolasini rad etadi, shunda yuzalar ishlatiladi.
        /// </summary>
        private static IEnumerable<Reference> GetTagReferences(Element el, View view)
        {
            yield return new Reference(el);

            GeometryElement? geometry = null;
            try
            {
                Options options = new Options { ComputeReferences = true, View = view };
                geometry = el.get_Geometry(options);
            }
            catch
            {
                geometry = null;
            }

            if (geometry is null) yield break;

            foreach (GeometryObject obj in geometry)
            {
                if (obj is Solid solid && solid.Faces.Size > 0)
                {
                    foreach (Face face in solid.Faces)
                    {
                        if (face.Reference is not null) yield return face.Reference;
                    }
                }
                else if (obj is PlanarFace planar && planar.Reference is not null)
                {
                    yield return planar.Reference;
                }
            }
        }

        private static XYZ? GetElementPoint(Element el)
        {
            if (el.Location is LocationPoint lp) return lp.Point;
            if (el.Location is LocationCurve lc) return lc.Curve.Evaluate(0.5, true);
            BoundingBoxXYZ? bb = el.get_BoundingBox(null);
            if (bb is not null)
            {
                return (bb.Min + bb.Max) * 0.5;
            }
            return null;
        }
    }
}
