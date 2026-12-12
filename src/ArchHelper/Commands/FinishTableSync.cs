using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace ArchHelper.Commands
{
    /// <summary>
    /// Model o'zgarganda ichki pardozlash jadvalini o'zi yangilaydi.
    /// O'zgarishlar to'plangach (2 soniya tinchlik) jadval qayta chiziladi.
    /// </summary>
    internal static class FinishTableSync
    {
        private static UIApplication? _application;

        private static bool _hooked;

        private static bool _dirty;

        private static bool _busy;

        private static DateTime _lastChange = DateTime.MinValue;

        /// <summary>Shu plugin o'zi ochadigan tranzaksiyalar. Ular jadvalni qayta chizmaydi.</summary>
        private static readonly HashSet<string> OwnTransactions = new HashSet<string>(StringComparer.Ordinal)
        {
            "Ichki pardozlash",
            "Ichki pardozlash jadvali",
        };

        /// <summary>Hodisalarni bir marta ulaydi.</summary>
        public static void Hook(UIApplication application)
        {
            _application = application;

            if (_hooked)
            {
                return;
            }

            try
            {
                application.Application.DocumentChanged += OnDocumentChanged;
                application.Idling += OnIdling;
                _hooked = true;
            }
            catch (Exception)
            {
                // Hodisa ulanmasa, jadval faqat tugma bosilganda yangilanadi.
            }
        }

        private static void OnDocumentChanged(object? sender, DocumentChangedEventArgs args)
        {
            if (_busy)
            {
                return;
            }

            // Faqat boshqa amallar jadvalni yangilantiradi, aks holda halqa hosil bo'ladi.
            foreach (string name in args.GetTransactionNames())
            {
                if (!OwnTransactions.Contains(name))
                {
                    _dirty = true;
                    _lastChange = DateTime.UtcNow;
                    return;
                }
            }
        }

        private static void OnIdling(object? sender, IdlingEventArgs args)
        {
            if (!_hooked || _busy || !_dirty)
            {
                return;
            }

            if ((DateTime.UtcNow - _lastChange).TotalSeconds < 2)
            {
                return;
            }

            _dirty = false;

            Document? doc = _application?.ActiveUIDocument?.Document;
            if (doc is null || doc.IsReadOnly || doc.IsFamilyDocument)
            {
                return;
            }

            _busy = true;
            try
            {
                if (!FinishScheduleWriter.HasSchedule(doc))
                {
                    return;
                }

                FinishScheduleWriter.Update(doc, FinishScheduleData.Collect(doc), out _);
            }
            catch (Exception)
            {
                // Model o'zgarishi paytida jadval yangilanmasa, keyingi o'zgarishda sinaladi.
            }
            finally
            {
                _busy = false;
                _dirty = false;
            }
        }
    }
}
