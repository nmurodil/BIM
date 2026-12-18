using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Tosh/g'isht devorlarga qo'yiladigan to'r (setka) hisobi.
    /// Qator balandligi 525 mm: z = 525 * k (k = 1..n), n = H / 525 butun qismi.
    /// Ochilishga (eshik, deraza) tushgan qatorlar soni ochilish kengligiga
    /// ko'paytirilib, devor uzunligidan ayiriladi.
    /// To'r o'lchami: uzunligi 1000 mm, eni = devor qalinligi - 30 mm.
    /// </summary>
    internal static class MeshCalc
    {
        public const double StepMm = 525;

        public const double PieceLengthMm = 1000;

        public const double CoverMm = 30;

        public const double LongSpacingMm = 100;

        public const double ShortSpacingMm = 350;

        public const double LongWireKgPerM = 0.154;

        public const double ShortWireKgPerM = 0.0555;

        public const double MinMeshWidthMm = 50;

        /// <summary>Devor balandligi bo'yicha qatorlar soni: 3000 / 525 = 5,7 -> 5.</summary>
        public static int RowCount(double heightMm)
        {
            if (heightMm <= 0)
            {
                return 0;
            }

            return (int)Math.Floor((heightMm + 0.001) / StepMm);
        }

        /// <summary>Ochilish oralig'iga tushgan qatorlar soni.
        /// Pastki va yuqori chegara ham hisobga olinadi: eshik 2100 mm bo'lsa 2100 qatori kiradi.</summary>
        public static int OpeningRows(double bottomMm, double topMm, int rows)
        {
            int count = 0;

            for (int k = 1; k <= rows; k++)
            {
                double z = k * StepMm;

                if (z >= bottomMm - 0.5 && z <= topMm + 0.5)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Bo'ylama Ø5 sterjenlar soni (eni bo'yicha, qadam 100 mm dan oshmaydi).</summary>
        public static int LongBarCount(double meshWidthMm)
        {
            return (int)Math.Ceiling(meshWidthMm / LongSpacingMm) + 1;
        }

        /// <summary>Ko'ndalang Ø3 sterjenlar soni (to'r uzunligi 1000 mm, qadam 350 mm).</summary>
        public static int ShortBarCount()
        {
            return (int)Math.Ceiling(PieceLengthMm / ShortSpacingMm);
        }

        /// <summary>1 dona to'r (1000 mm) massasi, kg.</summary>
        public static double UnitMassKg(double meshWidthMm)
        {
            double longTotal = LongBarCount(meshWidthMm) * (PieceLengthMm / 1000.0) * LongWireKgPerM;
            double shortTotal = ShortBarCount() * (meshWidthMm / 1000.0) * ShortWireKgPerM;

            return longTotal + shortTotal;
        }

        /// <summary>Sonni vergul bilan yozadi: 184,80.</summary>
        public static string Number(double value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }

    /// <summary>Devordagi bitta ochilish (mm).</summary>
    internal sealed class MeshOpening
    {
        public double BottomMm { get; set; }

        public double TopMm { get; set; }

        public double WidthMm { get; set; }
    }

    /// <summary>Hisob uchun bitta devor (mm).</summary>
    internal sealed class MeshWall
    {
        public double LengthMm { get; set; }

        public double HeightMm { get; set; }

        public int ThicknessMm { get; set; }

        public List<MeshOpening> Openings { get; set; } = new List<MeshOpening>();
    }

    /// <summary>Jadvalning bitta qatori: Marka, GOST, Nomlanishi, O'lcham, Soni, Massa 1 dona, Massa.</summary>
    internal sealed class MeshRow
    {
        public string[] Cells { get; set; } = new string[7];
    }

    /// <summary>Bir xil enli to'r bo'yicha yig'indi.</summary>
    internal sealed class MeshBrand
    {
        public int WidthMm { get; set; }

        public double LengthM { get; set; }

        public int Walls { get; set; }
    }

    /// <summary>Modeldagi devorlarni va ochilishlarni yig'adi.</summary>
    internal static class MeshScheduleData
    {
        private const double FeetPerMeter = 1 / 0.3048;

        private const double MmPerFoot = 304.8;

        /// <summary>Barcha to'siq devorlar (pardadevorlardan tashqari).</summary>
        public static List<MeshWall> Collect(Document doc)
        {
            List<MeshWall> result = new List<MeshWall>();

            foreach (Wall wall in new FilteredElementCollector(doc)
                         .OfClass(typeof(Wall))
                         .WhereElementIsNotElementType()
                         .Cast<Wall>())
            {
                try
                {
                    if (wall.IsStackedWall)
                    {
                        continue;
                    }

                    WallType? type = wall.WallType;
                    if (type is not null && type.Kind == WallKind.Curtain)
                    {
                        continue;
                    }

                    if (wall.CurtainGrid is not null)
                    {
                        continue;
                    }

                    Curve? curve = (wall.Location as LocationCurve)?.Curve;
                    BoundingBoxXYZ? box = wall.get_BoundingBox(null);
                    if (curve is null || box is null)
                    {
                        continue;
                    }

                    double lengthMm = curve.Length * MmPerFoot;
                    double heightMm = (box.Max.Z - box.Min.Z) * MmPerFoot;
                    double thicknessMm = wall.Width * MmPerFoot;

                    if (lengthMm <= 1 || heightMm < MeshCalc.StepMm - 0.5)
                    {
                        continue;
                    }

                    if (thicknessMm <= MeshCalc.CoverMm + 1)
                    {
                        continue;
                    }

                    MeshWall item = new MeshWall
                    {
                        LengthMm = lengthMm,
                        HeightMm = heightMm,
                        ThicknessMm = (int)Math.Round(thicknessMm),
                        Openings = CollectOpenings(doc, wall, box, curve),
                    };

                    result.Add(item);
                }
                catch (Exception)
                {
                    // Buzilgan devor o'tkazib yuboriladi.
                }
            }

            return result;
        }

        /// <summary>Devorning to'rli qismlari: eni bo'yicha yig'indi.</summary>
        public static List<MeshBrand> Brands(IEnumerable<MeshWall> walls)
        {
            Dictionary<int, MeshBrand> map = new Dictionary<int, MeshBrand>();

            foreach (MeshWall wall in walls)
            {
                int rows = MeshCalc.RowCount(wall.HeightMm);
                if (rows == 0)
                {
                    continue;
                }

                double netMm = wall.LengthMm * rows;

                foreach (MeshOpening opening in wall.Openings)
                {
                    int hit = MeshCalc.OpeningRows(opening.BottomMm, opening.TopMm, rows);
                    netMm -= hit * opening.WidthMm;
                }

                if (netMm <= 0)
                {
                    continue;
                }

                int width = Math.Max((int)MeshCalc.MinMeshWidthMm, wall.ThicknessMm - (int)MeshCalc.CoverMm);

                if (!map.TryGetValue(width, out MeshBrand? brand))
                {
                    brand = new MeshBrand { WidthMm = width };
                    map[width] = brand;
                }

                brand.LengthM += netMm / 1000.0;
                brand.Walls++;
            }

            return map.Values
                .OrderByDescending(item => item.WidthMm)
                .ToList();
        }

        /// <summary>Jadval qatorlari: har to'r markasi uchun sarlavha va 2 ta sterjen qatori.</summary>
        public static List<MeshRow> Rows(IReadOnlyList<MeshBrand> brands)
        {
            List<MeshRow> rows = new List<MeshRow>();
            int position = 0;

            for (int index = 0; index < brands.Count; index++)
            {
                MeshBrand brand = brands[index];
                int number = index + 1;
                int longCount = MeshCalc.LongBarCount(brand.WidthMm);
                int shortCount = MeshCalc.ShortBarCount();

                double longUnit = MeshCalc.LongWireKgPerM * (MeshCalc.PieceLengthMm / 1000.0);
                double longTotal = longCount * longUnit;
                double shortUnit = (brand.WidthMm / 1000.0) * MeshCalc.ShortWireKgPerM;
                double shortTotal = shortCount * shortUnit;
                double unitMass = longTotal + shortTotal;
                double totalMass = brand.LengthM * unitMass;

                rows.Add(new MeshRow
                {
                    Cells = new[]
                    {
                        "Сг-" + number,
                        string.Empty,
                        "Сетка сг-" + number + "  L общ.=" + MeshCalc.Number(brand.LengthM, "0.##") + " п/м",
                        string.Empty,
                        MeshCalc.Number(brand.LengthM, "0.00"),
                        MeshCalc.Number(unitMass, "0.####"),
                        MeshCalc.Number(totalMass, "0.00"),
                    },
                });

                position++;
                rows.Add(new MeshRow
                {
                    Cells = new[]
                    {
                        position.ToString(CultureInfo.InvariantCulture),
                        "GOST 6727-80",
                        "Ø5 BpI",
                        "L=1000",
                        longCount.ToString(CultureInfo.InvariantCulture),
                        MeshCalc.Number(longUnit, "0.###"),
                        MeshCalc.Number(longTotal, "0.00"),
                    },
                });

                position++;
                rows.Add(new MeshRow
                {
                    Cells = new[]
                    {
                        position.ToString(CultureInfo.InvariantCulture),
                        "GOST 6727-80",
                        "Ø3 BpI",
                        "L=" + brand.WidthMm.ToString(CultureInfo.InvariantCulture),
                        shortCount.ToString(CultureInfo.InvariantCulture),
                        MeshCalc.Number(shortUnit, "0.###"),
                        MeshCalc.Number(shortTotal, "0.00"),
                    },
                });
            }

            return rows;
        }

        /// <summary>Devor ichidagi eshik, deraza va to'g'ri to'rtburchak ochilishlar (mm).</summary>
        private static List<MeshOpening> CollectOpenings(Document doc, Wall wall, BoundingBoxXYZ wallBox, Curve curve)
        {
            List<MeshOpening> result = new List<MeshOpening>();
            ICollection<ElementId> ids;

            try
            {
                ids = wall.FindInserts(true, false, false, false);
            }
            catch (Exception)
            {
                return result;
            }

            foreach (ElementId id in ids)
            {
                Element? element = doc.GetElement(id);
                if (element is null)
                {
                    continue;
                }

                if (element is not FamilyInstance && element is not Opening)
                {
                    continue;
                }

                try
                {
                    BoundingBoxXYZ? box = element.get_BoundingBox(null);
                    if (box is null)
                    {
                        continue;
                    }

                    double bottomMm = (box.Min.Z - wallBox.Min.Z) * MmPerFoot;
                    double topMm = (box.Max.Z - wallBox.Min.Z) * MmPerFoot;

                    if (topMm - bottomMm < 10)
                    {
                        continue;
                    }

                    double widthFt = 0;

                    if (element is FamilyInstance)
                    {
                        ElementType? type = doc.GetElement(element.GetTypeId()) as ElementType;
                        (double width, double height) = OpeningParams.Measure(element, type);

                        if (width > 0 && height > 0)
                        {
                            widthFt = width;
                        }
                    }

                    if (widthFt <= 0)
                    {
                        widthFt = WidthAlongWall(curve, box);
                    }

                    double widthMm = widthFt * MmPerFoot;
                    if (widthMm < 10)
                    {
                        continue;
                    }

                    result.Add(new MeshOpening
                    {
                        BottomMm = Math.Max(0, bottomMm),
                        TopMm = topMm,
                        WidthMm = widthMm,
                    });
                }
                catch (Exception)
                {
                    // Ochilish o'lchami olinmasa, o'tkazib yuboriladi.
                }
            }

            return result;
        }

        /// <summary>Ochilish eni: chegara qutisini devor yo'nalishiga proyeksiya qiladi.</summary>
        private static double WidthAlongWall(Curve curve, BoundingBoxXYZ box)
        {
            double dx = box.Max.X - box.Min.X;
            double dy = box.Max.Y - box.Min.Y;

            if (curve is Line line)
            {
                XYZ direction = line.GetEndPoint(1) - line.GetEndPoint(0);
                double length = direction.GetLength();

                if (length > 1e-9)
                {
                    direction = direction / length;
                    double centerX = (box.Min.X + box.Max.X) / 2;
                    double centerY = (box.Min.Y + box.Max.Y) / 2;
                    double min = double.MaxValue;
                    double max = double.MinValue;

                    foreach (double x in new[] { box.Min.X, box.Max.X })
                    {
                        foreach (double y in new[] { box.Min.Y, box.Max.Y })
                        {
                            double projected = ((x - centerX) * direction.X) + ((y - centerY) * direction.Y);
                            min = Math.Min(min, projected);
                            max = Math.Max(max, projected);
                        }
                    }

                    return max - min;
                }
            }

            return Math.Min(dx, dy);
        }
    }

    /// <summary>To'r jadvali ustunlari uchun devor parametrlari.</summary>
    internal static class MeshParams
    {
        public const string Key = "BIM To'r markasi";

        public const string Gost = "BIM To'r GOST";

        public const string Name = "BIM To'r nomlanishi";

        public const string Size = "BIM To'r o'lcham";

        public const string Count = "BIM To'r soni";

        public const string UnitMass = "BIM To'r massasi 1 dona";

        public const string Mass = "BIM To'r massasi";

        private const string GroupName = "BIM";

        private sealed class Item
        {
            public Item(string name, string guid)
            {
                Name = name;
                Guid = guid;
            }

            public string Name { get; }

            public string Guid { get; }
        }

        private static readonly Item[] Items =
        {
            new Item(Gost, "6f2c1d0a-9b31-4a51-8d11-000000000301"),
            new Item(Name, "6f2c1d0a-9b31-4a51-8d11-000000000302"),
            new Item(Size, "6f2c1d0a-9b31-4a51-8d11-000000000303"),
            new Item(Count, "6f2c1d0a-9b31-4a51-8d11-000000000304"),
            new Item(UnitMass, "6f2c1d0a-9b31-4a51-8d11-000000000305"),
            new Item(Mass, "6f2c1d0a-9b31-4a51-8d11-000000000306"),
        };

        /// <summary>Parametrlar devor kategoriyasiga bog'langanmi.</summary>
        public static bool Ready(Document doc)
        {
            Wall? wall = FirstWall(doc);
            if (wall is null)
            {
                return false;
            }

            foreach (Item item in Items)
            {
                if (wall.LookupParameter(item.Name) is null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Parametrlarni yaratadi va devor kategoriyasiga bog'laydi.</summary>
        public static bool Ensure(Document doc, out string note)
        {
            note = string.Empty;

            if (Ready(doc))
            {
                return true;
            }

            Application app = doc.Application;
            string previous = string.Empty;

            try
            {
                previous = app.SharedParametersFilename;
            }
            catch (Exception)
            {
                // Eski sozlama o'qilmadi.
            }

            try
            {
                string path = FinishParams.SharedFilePath();
                if (!File.Exists(path))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                    File.WriteAllText(path, Header);
                }

                app.SharedParametersFilename = path;

                DefinitionFile? file = app.OpenSharedParameterFile();
                if (file is null)
                {
                    note = "Umumiy parametr fayli ochilmadi: " + path;
                    return false;
                }

                DefinitionGroup? group = null;
                foreach (DefinitionGroup candidate in file.Groups)
                {
                    if (candidate.Name == GroupName)
                    {
                        group = candidate;
                        break;
                    }
                }

                group ??= file.Groups.Create(GroupName);

                Category? walls = doc.Settings.Categories.get_Item(BuiltInCategory.OST_Walls);
                if (walls is null)
                {
                    note = "Devor kategoriyasi topilmadi.";
                    return false;
                }

                CategorySet categories = app.Create.NewCategorySet();
                categories.Insert(walls);

                List<string> failed = new List<string>();

                foreach (Item item in Items)
                {
                    Definition? definition = Find(group, item.Name) ?? Create(group, item);

                    if (definition is null)
                    {
                        failed.Add(item.Name);
                        continue;
                    }

                    if (doc.ParameterBindings.Contains(definition))
                    {
                        continue;
                    }

                    InstanceBinding binding = app.Create.NewInstanceBinding(categories);

                    if (!doc.ParameterBindings.Insert(definition, binding, GroupTypeId.Data)
                        && !doc.ParameterBindings.ReInsert(definition, binding, GroupTypeId.Data))
                    {
                        failed.Add(item.Name);
                    }
                }

                if (failed.Count > 0)
                {
                    note = "parametr yaratilmadi: " + string.Join(", ", failed);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                note = "Parametr yaratilmadi: " + ex.Message;
                return false;
            }
            finally
            {
                try
                {
                    app.SharedParametersFilename = previous;
                }
                catch (Exception)
                {
                    // Sozlamani qaytarish o'xshamasa ham jadval baribir chiqadi.
                }
            }
        }

        private static Wall? FirstWall(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType()
                .Cast<Wall>()
                .FirstOrDefault(wall => !wall.IsStackedWall &&
                                        wall.WallType is not null &&
                                        wall.WallType.Kind != WallKind.Curtain);
        }

        private static Definition? Find(DefinitionGroup group, string name)
        {
            try
            {
                return group.Definitions.get_Item(name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Definition? Create(DefinitionGroup group, Item item)
        {
            try
            {
                ExternalDefinitionCreationOptions options = new ExternalDefinitionCreationOptions(item.Name, SpecTypeId.String.Text)
                {
                    GUID = new Guid(item.Guid),
                    Visible = true,
                    UserModifiable = true,
                    Description = "BIM to'r jadvali",
                };

                return group.Definitions.Create(options);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private const string Header =
            "# This is a Revit shared parameter file.\n" +
            "*META\tVERSION\tMINVERSION\n" +
            "META\t2\t1\n" +
            "*GROUP\tID\tNAME\n" +
            "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\n";
    }

    /// <summary>
    /// "To'r jadvali" Revit jadvalini (key schedule) yaratadi va yangilaydi.
    /// Qatorlar: har to'r markasi uchun sarlavha satri va sterjenlar satrlari.
    /// </summary>
    internal static class MeshScheduleWriter
    {
        public const string ScheduleName = "To'r jadvali";

        private const string MarkHeader = "Marka";

        private static readonly (string Param, string Header)[] Columns =
        {
            (MeshParams.Gost, "GOST"),
            (MeshParams.Name, "Nomlanishi"),
            (MeshParams.Size, "O'lcham"),
            (MeshParams.Count, "Soni"),
            (MeshParams.UnitMass, "Massa 1 dona, kg"),
            (MeshParams.Mass, "Massa, kg"),
        };

        /// <summary>Jadval loyihada bormi.</summary>
        public static bool Exists(Document doc)
        {
            return Find(doc) is not null;
        }

        /// <summary>Hisoblash, jadval yaratish yoki yangilash.</summary>
        public static string Create(Document doc)
        {
            // Yozish paytida updater o'chirib turiladi.
            bool wasPaused = BimUpdater.Paused;
            BimUpdater.Paused = true;

            try
            {
                return CreateCore(doc);
            }
            finally
            {
                BimUpdater.Paused = wasPaused;
            }
        }

        private static string CreateCore(Document doc)
        {
            List<MeshWall> walls = MeshScheduleData.Collect(doc);

            if (walls.Count == 0)
            {
                return "Devor topilmadi.\n\nAvval devorlar yarating, keyin bu tugmani bosing.";
            }

            List<MeshBrand> brands = MeshScheduleData.Brands(walls);

            if (brands.Count == 0)
            {
                return "To'r qo'yiladigan devor topilmadi.\n\nDevor balandligi 525 mm dan katta bo'lishi kerak.";
            }

            List<MeshRow> rows = MeshScheduleData.Rows(brands);

            string note = string.Empty;
            bool ensured;

            // Parametrlar alohida tranzaksiyada yaratiladi va bog'lanadi.
            using (Transaction setup = new Transaction(doc, "BIM to'r jadvali parametrlari"))
            {
                try
                {
                    setup.Start();
                    ensured = MeshParams.Ensure(doc, out note);
                    setup.Commit();
                }
                catch (Exception ex)
                {
                    if (setup.HasStarted())
                    {
                        setup.RollBack();
                    }

                    return "To'r jadvali yaratilmadi: " + ex.Message;
                }
            }

            if (!ensured && note.Length > 0)
            {
                return "To'r jadvali yaratilmadi: " + note;
            }

            using Transaction transaction = new Transaction(doc, "BIM to'r jadvali");

            try
            {
                transaction.Start();

                try
                {
                    doc.Regenerate();
                }
                catch (Exception)
                {
                    // Regenerate o'tmasa ham davom etamiz.
                }

                ViewSchedule? existing = Find(doc);
                ViewSchedule schedule;

                if (existing is not null && Ready(doc, existing))
                {
                    schedule = existing;
                }
                else
                {
                    if (existing is not null)
                    {
                        try
                        {
                            doc.Delete(existing.Id);
                        }
                        catch (Exception)
                        {
                            // Eski jadval o'chmasa, yangisi yasaladi.
                        }
                    }

                    schedule = CreateSchedule(doc);
                }

                if (!Fill(doc, schedule, rows))
                {
                    // Qatorlarni joyida yangilab bo'lmadi: jadval qaytadan yasaladi.
                    try
                    {
                        doc.Delete(schedule.Id);
                    }
                    catch (Exception)
                    {
                        // O'chmasa xato yuqoriga chiqadi.
                    }

                    schedule = CreateSchedule(doc);

                    if (!Fill(doc, schedule, rows))
                    {
                        throw new InvalidOperationException("jadval qatorlari yozilmadi.");
                    }
                }

                try
                {
                    doc.Regenerate();
                }
                catch (Exception)
                {
                    // Regenerate o'tmasa ham jadval qoladi.
                }

                transaction.Commit();

                double totalLength = brands.Sum(item => item.LengthM);
                double totalMass = brands.Sum(item => item.LengthM * MeshCalc.UnitMassKg(item.WidthMm));
                int wallCount = brands.Sum(item => item.Walls);

                string text = "Revit jadvali tayyor: \"" + schedule.Name + "\"\n" +
                              brands.Count + " xil to'r, " + wallCount + " devor.\n" +
                              "Jami: " + MeshCalc.Number(totalLength, "0.00") + " п/м, " +
                              MeshCalc.Number(totalMass, "0.00") + " kg.\n" +
                              "Project Browser > Schedules/Quantities (Jadvallar) ichida turadi.";

                if (note.Length > 0)
                {
                    text += "\n" + note;
                }

                return text;
            }
            catch (Exception ex)
            {
                if (transaction.HasStarted())
                {
                    transaction.RollBack();
                }

                return "To'r jadvali yaratilmadi: " + ex.Message;
            }
        }

        private static ViewSchedule CreateSchedule(Document doc)
        {
            ViewSchedule schedule = ViewSchedule.CreateKeySchedule(doc, new ElementId(BuiltInCategory.OST_Walls));
            schedule.Name = UniqueName(doc, ScheduleName);

            try
            {
                schedule.KeyScheduleParameterName = MeshParams.Key;
            }
            catch (Exception)
            {
                // Shu nomdagi kalit parametri allaqachon bo'lsa, standart nom qoladi.
            }

            ScheduleDefinition definition = schedule.Definition;

            try
            {
                definition.ShowTitle = true;
                definition.ShowHeaders = true;
            }
            catch (Exception)
            {
                // Sarlavha sozlamasi qo'yilmadi.
            }

            try
            {
                definition.GetField(0).ColumnHeading = MarkHeader;
            }
            catch (Exception)
            {
                // Kalit ustuni sarlavhasi o'zgarmadi.
            }

            Dictionary<string, SchedulableField> fields =
                new Dictionary<string, SchedulableField>(StringComparer.OrdinalIgnoreCase);

            foreach (SchedulableField field in definition.GetSchedulableFields())
            {
                try
                {
                    string name = field.GetName(doc);
                    if (name.Length > 0 && !fields.ContainsKey(name))
                    {
                        fields[name] = field;
                    }
                }
                catch (Exception)
                {
                    // Nomsiz maydon o'tkazib yuboriladi.
                }
            }

            foreach ((string param, string header) in Columns)
            {
                if (!fields.TryGetValue(param, out SchedulableField? field))
                {
                    continue;
                }

                try
                {
                    ScheduleField added = definition.AddField(field);
                    added.ColumnHeading = header;
                }
                catch (Exception)
                {
                    // Ustun qo'shilmadi.
                }
            }

            return schedule;
        }

        private static bool Ready(Document doc, ViewSchedule schedule)
        {
            try
            {
                ScheduleDefinition definition = schedule.Definition;

                if (!definition.IsKeySchedule)
                {
                    return false;
                }

                if (definition.CategoryId != new ElementId(BuiltInCategory.OST_Walls))
                {
                    return false;
                }

                if (definition.GetFieldCount() != Columns.Length + 1)
                {
                    return false;
                }

                if (!string.Equals(definition.GetField(0).ColumnHeading, MarkHeader, StringComparison.Ordinal))
                {
                    return false;
                }

                Wall? sample = MeshParams.Ready(doc) ? FirstWall(doc) : null;
                if (sample is null)
                {
                    return false;
                }

                for (int index = 0; index < Columns.Length; index++)
                {
                    ScheduleField field = definition.GetField(index + 1);
                    Parameter? parameter = sample.LookupParameter(Columns[index].Param);
                    if (parameter is null || field.ParameterId != parameter.Id)
                    {
                        return false;
                    }

                    if (!string.Equals(field.ColumnHeading, Columns[index].Header, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool Fill(Document doc, ViewSchedule schedule, IReadOnlyList<MeshRow> rows)
        {
            try
            {
                TableSectionData body = schedule.GetTableData().GetSectionData(SectionType.Body);

                List<Element> old = new FilteredElementCollector(doc, schedule.Id)
                    .WhereElementIsNotElementType()
                    .ToElements()
                    .ToList();

                // Eski qatorlar bo'lsa o'chiramiz.
                if (old.Count > 0)
                {
                    for (int row = body.LastRowNumber; row >= body.FirstRowNumber; row--)
                    {
                        try
                        {
                            if (body.CanRemoveRow(row))
                            {
                                body.RemoveRow(row);
                            }
                        }
                        catch (Exception)
                        {
                            // O'chmaydigan qator qoldiriladi.
                        }
                    }
                }

                for (int index = 0; index < rows.Count; index++)
                {
                    body.InsertRow(body.LastRowNumber + 1);
                }

                List<Element> keys = new FilteredElementCollector(doc, schedule.Id)
                    .WhereElementIsNotElementType()
                    .ToElements()
                    .OrderBy(item => item.Id.Value)
                    .ToList();

                if (keys.Count != rows.Count)
                {
                    return false;
                }

                ElementId keyFieldId = schedule.Definition.GetField(0).ParameterId;

                for (int index = 0; index < rows.Count; index++)
                {
                    Element key = keys[index];
                    MeshRow data = rows[index];

                    Parameter? keyName = null;
                    foreach (Parameter candidate in key.Parameters)
                    {
                        if (candidate.Id == keyFieldId)
                        {
                            keyName = candidate;
                            break;
                        }
                    }

                    if (keyName is null || keyName.IsReadOnly || !SetString(keyName, data.Cells[0]))
                    {
                        return false;
                    }

                    for (int column = 0; column < Columns.Length; column++)
                    {
                        Parameter? parameter = key.LookupParameter(Columns[column].Param);
                        if (parameter is null || parameter.IsReadOnly || !SetString(parameter, data.Cells[column + 1]))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool SetString(Parameter parameter, string value)
        {
            try
            {
                if (parameter.StorageType != StorageType.String)
                {
                    return false;
                }

                parameter.Set(value ?? string.Empty);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static ViewSchedule? Find(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .FirstOrDefault(item => string.Equals(item.Name, ScheduleName, StringComparison.OrdinalIgnoreCase));
        }

        private static Wall? FirstWall(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType()
                .Cast<Wall>()
                .FirstOrDefault(wall => !wall.IsStackedWall &&
                                        wall.WallType is not null &&
                                        wall.WallType.Kind != WallKind.Curtain);
        }

        private static string UniqueName(Document doc, string wanted)
        {
            bool exists = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .Any(item => string.Equals(item.Name, wanted, StringComparison.OrdinalIgnoreCase));

            return exists ? wanted + " 2" : wanted;
        }
    }
}
