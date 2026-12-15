using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Model o'zgarganda jadval qiymatlarini o'zi yangilaydi:
    /// eshik/deraza nomi, material, maydon va xona pardozlash qiymatlari.
    /// Shu sababli jadvalni qayta yasash kerak bo'lmaydi.
    /// </summary>
    internal sealed class BimUpdater : IUpdater
    {
        /// <summary>Updater ning doimiy id raqami.</summary>
        private static readonly Guid UpdaterGuid = new Guid("6f2c1d0a-9b31-4a51-8d11-0000000000ff");

        /// <summary>Xona juda ko'p bo'lsa, har o'zgarishda qayta hisoblanmaydi.</summary>
        private const int RoomLimit = 200;

        private static bool _busy;

        /// <summary>Buyruq o'zi yozayotganda updater o'chirib turiladi.</summary>
        public static bool Paused { get; set; }

        private readonly UpdaterId _id;

        private BimUpdater(UpdaterId id)
        {
            _id = id;
        }

        /// <summary>Updaterni ro'yxatga oladi va triggerlarni qo'shadi.</summary>
        public static void Register(AddInId addInId)
        {
            try
            {
                UpdaterId id = new UpdaterId(addInId, UpdaterGuid);

                if (!UpdaterRegistry.IsUpdaterRegistered(id))
                {
                    // isOptional = false: updater har loyihada ishlaydi, o'chib qolmaydi.
                    UpdaterRegistry.RegisterUpdater(new BimUpdater(id), false);
                }

                // Eski triggerlar qolib ketmasin: qayta ro'yxatga olishda tozalanadi.
                try
                {
                    UpdaterRegistry.RemoveAllTriggers(id);
                }
                catch (Exception)
                {
                    // Trigger yo'q edi.
                }

                ElementFilter openings = new LogicalOrFilter(
                    new ElementCategoryFilter(BuiltInCategory.OST_Doors),
                    new ElementCategoryFilter(BuiltInCategory.OST_Windows));

                // Yangi eshik/deraza qo'shilsa, o'lchami o'zgarsa, o'chirilsa.
                UpdaterRegistry.AddTrigger(id, openings, Element.GetChangeTypeAny());
                UpdaterRegistry.AddTrigger(id, openings, Element.GetChangeTypeElementAddition());
                UpdaterRegistry.AddTrigger(id, openings, Element.GetChangeTypeElementDeletion());

                ElementFilter rooms = new ElementCategoryFilter(BuiltInCategory.OST_Rooms);

                UpdaterRegistry.AddTrigger(id, rooms, Element.GetChangeTypeAny());
                UpdaterRegistry.AddTrigger(id, rooms, Element.GetChangeTypeElementAddition());
                UpdaterRegistry.AddTrigger(id, rooms, Element.GetChangeTypeElementDeletion());

                // Devor siljisa, xona yuzalari o'zgaradi.
                ElementFilter walls = new ElementCategoryFilter(BuiltInCategory.OST_Walls);
                UpdaterRegistry.AddTrigger(id, walls, Element.GetChangeTypeGeometry());

                UpdaterRegistry.SetIsUpdaterOptional(id, false);
            }
            catch (Exception)
            {
                // Trigger qo'shilmadi: jadval faqat tugma bilan yangilanadi.
            }
        }

        /// <summary>Revit yopilganda updater olib tashlanadi.</summary>
        public static void Unregister(AddInId addInId)
        {
            try
            {
                UpdaterId id = new UpdaterId(addInId, UpdaterGuid);
                if (UpdaterRegistry.IsUpdaterRegistered(id))
                {
                    UpdaterRegistry.UnregisterUpdater(id);
                }
            }
            catch (Exception)
            {
                // Updater qolmadi.
            }
        }

        public UpdaterId GetUpdaterId()
        {
            return _id;
        }

        public ChangePriority GetChangePriority()
        {
            return ChangePriority.DoorsOpeningsWindows;
        }

        public string GetUpdaterName()
        {
            return "BIM jadval qiymatlari";
        }

        public string GetAdditionalInformation()
        {
            return "Eshik, deraza va xona jadval parametrlarini yangilaydi.";
        }

        /// <summary>Revit o'zgarishdan keyin o'zi chaqiradi. Yangi tranzaksiya ochilmaydi.</summary>
        public void Execute(UpdaterData data)
        {
            if (_busy || Paused)
            {
                return;
            }

            Document doc = data.GetDocument();
            if (doc is null)
            {
                return;
            }

            _busy = true;

            try
            {
                // Parametr yo'q bo'lsa, Write uni jimgina o'tkazib yuboradi.
                OpeningParams.Write(doc);

                if (RoomCount(doc) <= RoomLimit)
                {
                    List<FinishRow> rows = FinishScheduleData.Collect(doc);

                    // Rasm faqat buyruqda yaratiladi, updater ichida emas.
                    FinishParams.Write(doc, rows, false);
                }
            }
            catch (Exception)
            {
                // Xato bo'lsa, model o'zgarmay qoladi va tranzaksiya buzilmaydi.
            }
            finally
            {
                _busy = false;
            }
        }

        private static int RoomCount(Document doc)
        {
            try
            {
                return new FilteredElementCollector(doc)
                    .OfCategory(BuiltInCategory.OST_Rooms)
                    .WhereElementIsNotElementType()
                    .GetElementCount();
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}
