// ============================================================
// الملف كائنات نقل البيانات
// الدور تعريف كائنات الملخصات القادمة من قاعدة البيانات
// وكائن سطر البطاقة الاحصائية المستخدم في الواجهة
// ============================================================
using GoldCashApp.Helpers;

namespace GoldCashApp.Core
{
    #region =============================( ملخص النقدية )=============================

    /// <summary>
    /// ملخص الايداعات والسحوبات لعملة واحدة
    /// </summary>
    public class dtoCashSummary
    {
        /// <summary>
        /// رمز العملة
        /// </summary>
        public string Currency { get; set; }

        /// <summary>
        /// مجموع الايداعات الفعالة
        /// </summary>
        public decimal TotalDeposit { get; set; }

        /// <summary>
        /// مجموع السحوبات الفعالة
        /// </summary>
        public decimal TotalWithdraw { get; set; }

        /// <summary>
        /// المتبقي وهو الايداعات ناقص السحوبات
        /// </summary>
        public decimal Remaining => TotalDeposit - TotalWithdraw;

        /// <summary>
        /// اسم العملة للعرض
        /// </summary>
        public string CurrencyDisplay => clsFormat.CurrencyName(Currency);
    }

    #endregion

    #region =============================( ملخص الذهب )=============================

    /// <summary>
    /// ملخص المشتريات والمبيعات لعيار واحد
    /// </summary>
    public class dtoGoldSummary
    {
        /// <summary>
        /// العيار
        /// </summary>
        public int Carat { get; set; }

        /// <summary>
        /// مجموع المشتريات الفعالة بالغرام
        /// </summary>
        public decimal TotalBought { get; set; }

        /// <summary>
        /// مجموع المبيعات الفعالة بالغرام
        /// </summary>
        public decimal TotalSold { get; set; }

        /// <summary>
        /// المتبقي وهو المشتريات ناقص المبيعات
        /// </summary>
        public decimal Remaining => TotalBought - TotalSold;

        /// <summary>
        /// اسم العيار للعرض
        /// </summary>
        public string CaratDisplay => clsFormat.CaratName(Carat);
    }

    #endregion

    #region =============================( سطر البطاقة الاحصائية )=============================

    /// <summary>
    /// سطر واحد يعرض داخل البطاقة الاحصائية
    /// مثل اسم العملة وقيمتها
    /// </summary>
    public class dtoStatLine
    {
        /// <summary>
        /// عنوان السطر
        /// </summary>
        public string Caption { get; set; }

        /// <summary>
        /// قيمة السطر منسقة للعرض
        /// </summary>
        public string Value { get; set; }
    }

    #endregion
}
