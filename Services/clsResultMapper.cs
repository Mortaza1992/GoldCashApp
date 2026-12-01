// ============================================================
// الملف محول النتائج
// الدور تحويل اكواد الارجاع القادمة من الاجراءات المخزنة الى
// استثناءات عربية مفهومة بدلا من تكرار نفس الشرط في كل خدمة
// ============================================================
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( فئة محول النتائج )=============================

    /// <summary>
    /// فئة ساكنة تترجم اكواد الارجاع الى رسائل واستثناءات
    /// </summary>
    public static class clsResultMapper
    {
        #region ------------------( التحويل )------------------

        /// <summary>
        /// يرمي استثناء مفهوما اذا كان الكود غير ناجح
        /// </summary>
        /// <param name="code">
        /// كود الارجاع القادم من الاجراء المخزن
        /// </param>
        /// <exception cref="clsBusinessException">
        /// عندما يكون الكود غير الصفر
        /// </exception>
        public static void ThrowIfFailed(int code)
        {
            // الكود صفر يعني النجاح فلا يوجد ما يرمى
            if (code == 0) return;

            var result = (enDbResult)code;
            throw new clsBusinessException(result, GetMessage(result));
        }

        /// <summary>
        /// يعيد الرسالة العربية الخاصة بكود نتيجة
        /// </summary>
        /// <param name="result">
        /// كود النتيجة
        /// </param>
        /// <returns>
        /// الرسالة الجاهزة للعرض
        /// </returns>
        public static string GetMessage(enDbResult result)
        {
            // اختيار الرسالة المناسبة لكل كود
            switch (result)
            {
                case enDbResult.InvalidAmount: return "المبلغ غير صالح";
                case enDbResult.InvalidWeight: return "الوزن غير صالح";
                case enDbResult.UnsupportedCarat: return "العيار غير مدعوم";
                case enDbResult.UnsupportedCurrency: return "العملة غير مدعومة";
                case enDbResult.InsufficientCash: return "الرصيد غير كاف لتنفيذ العملية";
                case enDbResult.InsufficientGold: return "وزن الذهب غير كاف لتنفيذ العملية";
                case enDbResult.AccountNotFound: return "الحساب غير موجود أو ملغي";
                case enDbResult.TransactionNotFound: return "المعاملة غير موجودة";
                case enDbResult.AlreadyCancelled: return "المعاملة ملغاة مسبقا";
                case enDbResult.LinkedToTransfer: return "هذه المعاملة ناتجة عن تحويل ولا يمكن تعديلها ويمكنك إلغاؤها فقط";
                case enDbResult.InvalidOperation: return "نوع العملية غير صالح";
                case enDbResult.EmptyName: return "الرجاء إدخال الاسم";
                case enDbResult.AlreadyActive: return "هذا العنصر فعال مسبقا";
                default: return "حدث خطأ غير معروف";
            }
        }

        #endregion
    }

    #endregion
}
