// ============================================================
// الملف مؤشر الانشغال
// الدور تتبع عدد العمليات الجارية في الخلفية
// لتظهر الواجهة شريط تقدم رفيع طالما هناك عملية واحدة على الاقل
// ويعتمد على عداد وليس على قيمة منطقية
// لان عمليتين متزامنتين لو انتهت احداهما لا يجوز ان يختفي المؤشر
// ============================================================
using System;

namespace GoldCashApp.Services
{
    #region =============================( فئة مؤشر الانشغال )=============================

    /// <summary>
    /// فئة ساكنة تحتفظ بعداد العمليات الجارية
    /// </summary>
    public static class clsBusyIndicator
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// عدد العمليات الجارية
        /// </summary>
        private static int __Count;

        #endregion

        #region ------------------( الخصائص والاحداث )------------------

        /// <summary>
        /// صحيح اذا كانت هناك عملية جارية
        /// </summary>
        public static bool IsBusy => __Count > 0;

        /// <summary>
        /// يحدث عند تغير حالة الانشغال من خامل الى منشغل او العكس
        /// </summary>
        public static event EventHandler BusyChanged;

        #endregion

        #region ------------------( التحكم )------------------

        /// <summary>
        /// يسجل بدء عملية جديدة
        /// يجب استدعاء الميثود التالية بعد انتهائها
        /// End
        /// </summary>
        public static void Begin()
        {
            __Count++;

            // الانتقال من الخمول الى الانشغال
            if (__Count == 1) BusyChanged?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// يسجل انتهاء عملية
        /// </summary>
        public static void End()
        {
            // لا يوجد ما ينهى
            if (__Count == 0) return;

            __Count--;

            // الانتقال من الانشغال الى الخمول
            if (__Count == 0) BusyChanged?.Invoke(null, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
