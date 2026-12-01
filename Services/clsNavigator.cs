// ============================================================
// الملف المنقل
// الدور فتح الشاشات والنوافذ المنبثقة بسطر واحد من اي مكان
// المشكلة التي يعالجها ان كل شاشة كانت تكرر نفس الكود
//   البحث عن الحاوية الرئيسية
//   ربط حدث الاغلاق
//   استدعاء محرك الانتقال لاخفاء الشاشة ثم تنفيذ عمل بعد الاغلاق
// فجمعت هذه الخطوات هنا ليبقى كود الشاشات قصيرا وواضحا
// ويوفر ايضا نافذة تاكيد جاهزة تعيد النتيجة بالانتظار
// await
// بدلا من نوافذ الرسائل التقليدية
// ويسجل المنقل كل شاشة مفتوحة حتى تعرف النافذة الرئيسية
//   هل توجد صفحات مفتوحة فيتحول زر ادارة الحسابات الى زر الرئيسية
//   وهل توجد نافذة منبثقة مفتوحة فيعطل الزر مؤقتا
// ويوفر اغلاق كل الصفحات دفعة واحدة والعودة للصفحة الرئيسية
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.UserControls;

namespace GoldCashApp.Services
{
    #region =============================( فئة المنقل )=============================

    /// <summary>
    /// فئة ساكنة تفتح الشاشات داخل الحاوية الرئيسية وتغلقها
    /// </summary>
    public static class clsNavigator
    {
        #region ------------------( الانواع المتداخلة )------------------

        /// <summary>
        /// سجل شاشة مفتوحة
        /// </summary>
        private sealed class nclsEntry
        {
            /// <summary>
            /// الحاوية التي فتحت فيها الشاشة
            /// </summary>
            public Panel Host;

            /// <summary>
            /// الشاشة نفسها
            /// </summary>
            public UserControl View;

            /// <summary>
            /// واجهة طلب الاغلاق في الشاشة
            /// </summary>
            public ICloseableView Closeable;

            /// <summary>
            /// معالج طلب الاغلاق المربوط بالشاشة
            /// </summary>
            public CloseRequestedHandler Handler;
        }

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// الشاشات المفتوحة حاليا بترتيب الفتح
        /// </summary>
        private static readonly List<nclsEntry> __Entries = new List<nclsEntry>();

        #endregion

        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند فتح شاشة او بدء اغلاقها
        /// </summary>
        public static event EventHandler StackChanged;

        #endregion

        #region ------------------( حالة الشاشات )------------------

        /// <summary>
        /// يعيد عدد الصفحات المفتوحة في حاوية دون النوافذ المنبثقة
        /// </summary>
        /// <param name="host">
        /// الحاوية الرئيسية
        /// </param>
        /// <returns>
        /// عدد الصفحات المفتوحة
        /// </returns>
        public static int GetPageCount(Panel host)
        {
            return __Entries.Count(e => ReferenceEquals(e.Host, host) && e.View is not IDialogView);
        }

        /// <summary>
        /// يتحقق من وجود نافذة منبثقة مفتوحة في حاوية
        /// </summary>
        /// <param name="host">
        /// الحاوية الرئيسية
        /// </param>
        /// <returns>
        /// صحيح اذا وجدت نافذة منبثقة مفتوحة
        /// </returns>
        public static bool HasDialog(Panel host)
        {
            return __Entries.Any(e => ReferenceEquals(e.Host, host) && e.View is IDialogView);
        }

        /// <summary>
        /// يطلق حدث تغير الشاشات المفتوحة
        /// </summary>
        private static void __RaiseStackChanged()
        {
            StackChanged?.Invoke(null, EventArgs.Empty);
        }

        #endregion

        #region ------------------( فتح الشاشات )------------------

        /// <summary>
        /// يفتح شاشة جديدة فوق الشاشة الحالية
        /// </summary>
        /// <param name="from">
        /// اي عنصر داخل الشاشة الحالية ويستخدم للوصول للحاوية الرئيسية
        /// </param>
        /// <param name="view">
        /// الشاشة الجديدة ويجب ان تطبق الواجهة التالية
        /// ICloseableView
        /// </param>
        /// <param name="direction">
        /// اتجاه دخول الشاشة
        /// </param>
        /// <param name="onClosed">
        /// عمل يستدعى بعد اغلاق الشاشة بالكامل مثل اعادة تحميل البيانات
        /// </param>
        /// <returns>
        /// صحيح اذا فتحت الشاشة
        /// </returns>
        public static bool Open(DependencyObject from, UserControl view,
                                enSlideDirection direction = enSlideDirection.FromLeft,
                                Action onClosed = null)
        {
            Panel host = clsVisualHelper.FindHost(from);

            // لا توجد حاوية او الشاشة لا تطلب الاغلاق بنفسها
            if (host == null || view is not ICloseableView closeable) return false;

            var entry = new nclsEntry { Host = host, View = view, Closeable = closeable };

            // عند طلب الاغلاق نخفي الشاشة وننفذ العمل التالي مرة واحدة
            entry.Handler = (_, __) =>
            {
                closeable.CloseRequested -= entry.Handler;

                // الشاشة لم تعد فعالة فتزال من السجل قبل بدء انميشن الاغلاق
                if (__Entries.Remove(entry)) __RaiseStackChanged();

                clsPanelAnimator.Hide(host, view, onClosed);
            };

            closeable.CloseRequested += entry.Handler;

            // التسجيل قبل الاظهار لان الشاشة قد تطلب الاغلاق اثناء بنائها
            __Entries.Add(entry);

            // الشاشة مفتوحة اصلا فنلغي الربط والتسجيل
            if (!clsPanelAnimator.Show(host, view, direction))
            {
                closeable.CloseRequested -= entry.Handler;
                __Entries.Remove(entry);
                return false;
            }

            __RaiseStackChanged();
            return true;
        }

        /// <summary>
        /// يفتح نافذة منبثقة من الاسفل
        /// </summary>
        /// <param name="from">
        /// عنصر داخل الشاشة الحالية
        /// </param>
        /// <param name="dialog">
        /// النافذة
        /// </param>
        /// <param name="onClosed">
        /// عمل بعد الاغلاق
        /// </param>
        /// <returns>
        /// صحيح اذا فتحت النافذة
        /// </returns>
        public static bool OpenDialog(DependencyObject from, UserControl dialog, Action onClosed = null)
        {
            return Open(from, dialog, enSlideDirection.FromBottom, onClosed);
        }

        #endregion

        #region ------------------( اغلاق كل الصفحات )------------------

        /// <summary>
        /// يغلق كل الصفحات المفتوحة في حاوية دفعة واحدة ويعيد المستخدم للصفحة الرئيسية
        /// لا تنفذ اعمال الاغلاق الخاصة بكل صفحة لان كلها تزول معا
        /// وينفذ العمل المرسل مرة واحدة بعد اكتمال الاخفاء
        /// </summary>
        /// <param name="host">
        /// الحاوية الرئيسية
        /// </param>
        /// <param name="onAllClosed">
        /// عمل يستدعى بعد اغلاق الكل مثل اعادة تحميل البيانات
        /// </param>
        public static void CloseAll(Panel host, Action onAllClosed = null)
        {
            // مرحلة فك الارتباط بكل الشاشات حتى لا تعالج طلبات اغلاق متأخرة
            foreach (nclsEntry entry in __Entries.Where(e => ReferenceEquals(e.Host, host)).ToList())
            {
                entry.Closeable.CloseRequested -= entry.Handler;
                __Entries.Remove(entry);
            }

            __RaiseStackChanged();

            // مرحلة الاخفاء المتزامن
            clsPanelAnimator.HideAll(host, onAllClosed);
        }

        #endregion

        #region ------------------( نافذة التاكيد )------------------

        /// <summary>
        /// يعرض نافذة تاكيد وينتظر قرار المستخدم
        /// </summary>
        /// <param name="from">
        /// عنصر داخل الشاشة الحالية
        /// </param>
        /// <param name="title">
        /// عنوان النافذة
        /// </param>
        /// <param name="message">
        /// نص السؤال
        /// </param>
        /// <param name="confirmText">
        /// نص زر التاكيد
        /// </param>
        /// <param name="danger">
        /// صحيح اذا كان الفعل خطيرا فيلون الزر بالاحمر
        /// </param>
        /// <returns>
        /// صحيح اذا اكد المستخدم
        /// </returns>
        public static Task<bool> ConfirmAsync(DependencyObject from, string title, string message,
                                              string confirmText = "تأكيد", bool danger = false)
        {
            var tcs = new TaskCompletionSource<bool>();
            var dialog = new ucConfirmDialog(title, message, confirmText, danger);

            // عند اكتمال الاغلاق نعيد قرار المستخدم
            bool opened = OpenDialog(from, dialog, () => tcs.TrySetResult(dialog.Confirmed));

            // تعذر فتح النافذة فنعتبر القرار رفضا
            if (!opened) tcs.TrySetResult(false);

            return tcs.Task;
        }

        #endregion
    }

    #endregion
}
