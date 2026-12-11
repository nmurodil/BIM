using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Modeldagi eshik va derazalarni tiporazmeri bo'yicha markalaydi.
    /// Bir xil turdagi (bir xil tiporazmer) barcha elementlar bir xil marka oladi:
    /// eshiklar "D-1", "D-2" ...; derazalar "O-1", "O-2" ...
    /// Marka "Mark" (Марка) parametriga yoziladi.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class MarkDoorsWindowsCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document? doc = commandData.Application.ActiveUIDocument?.Document;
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

            int doorTypes = 0;
            int windowTypes = 0;

            using (Transaction transaction = new Transaction(doc, "Eshik va deraza markirovkasi"))
            {
                transaction.Start();

                doorTypes = MarkGroup(doc, doors, "D");
                windowTypes = MarkGroup(doc, windows, "O");

                transaction.Commit();
            }

            TaskDialog dialog = new TaskDialog("ArchHelper - Markirovka");
            dialog.MainInstruction = "Markirovka bajarildi.";
            dialog.MainContent =
                "Eshiklar: " + doorTypes + " ta tur, " + doors.Count + " ta element.\n" +
                "Derazalar: " + windowTypes + " ta tur, " + windows.Count + " ta element.\n\n" +
                "Marka \"Mark\" (Марка) parametriga yozildi.";
            dialog.Show();

            return Result.Succeeded;
        }

        /// <summary>Bir kategoriya elementlarini tiporazmer bo'yicha guruhlab markalaydi.</summary>
        private static int MarkGroup(Document doc, List<Element> elements, string prefix)
        {
            Dictionary<ElementId, List<Element>> groups = new Dictionary<ElementId, List<Element>>();

            foreach (Element element in elements)
            {
                ElementId typeId = element.GetTypeId();
                if (typeId == ElementId.InvalidElementId)
                {
                    continue;
                }

                if (!groups.TryGetValue(typeId, out List<Element>? list))
                {
                    list = new List<Element>();
                    groups[typeId] = list;
                }

                list.Add(element);
            }

            List<KeyValuePair<ElementId, List<Element>>> ordered = groups
                .OrderBy(pair => GetTypeName(doc, pair.Key), StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            int index = 1;
            foreach (KeyValuePair<ElementId, List<Element>> pair in ordered)
            {
                string mark = prefix + "-" + index;

                foreach (Element element in pair.Value)
                {
                    SetMark(element, mark);
                }

                index++;
            }

            return ordered.Count;
        }

        private static string GetTypeName(Document doc, ElementId typeId)
        {
            Element? type = doc.GetElement(typeId);
            if (type is null)
            {
                return typeId.ToString();
            }

            string name = type.Name ?? string.Empty;
            if (type is FamilySymbol symbol && !string.IsNullOrWhiteSpace(symbol.FamilyName))
            {
                return symbol.FamilyName + " : " + name;
            }

            return name;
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
    }
}
