// ============================================================
// الملف التعدادات العامة
// الدور تعريف جميع التعدادات المستخدمة في النظام
// تشمل العملات والعمليات والفلاتر واتجاهات الانتقال
// واكواد النتائج القادمة من قاعدة البيانات
// ============================================================
namespace GoldCashApp.Core
{
    #region =============================( تعدادات المال والذهب )=============================

    /// <summary>
    /// العملات المدعومة في الحساب المالي
    /// </summary>
    public enum enCurrency
    {
        /// <summary>
        /// الليرة التركية
        /// </summary>
        TL = 0,

        /// <summary>
        /// الدولار الامريكي
        /// </summary>
        USD = 1
    }

    /// <summary>
    /// نوع العملية في الحساب المالي
    /// </summary>
    public enum enCashOperation
    {
        /// <summary>
        /// ايداع مبلغ
        /// </summary>
        Deposit = 0,

        /// <summary>
        /// سحب مبلغ
        /// </summary>
        Withdraw = 1
    }

    /// <summary>
    /// نوع العملية في حساب الذهب
    /// </summary>
    public enum enGoldOperation
    {
        /// <summary>
        /// شراء ذهب
        /// </summary>
        Buy = 0,

        /// <summary>
        /// بيع ذهب
        /// </summary>
        Sell = 1
    }

    #endregion

    #region =============================( تعدادات الفلاتر )=============================

    /// <summary>
    /// فلتر حالة السجل
    /// </summary>
    public enum enRecordState
    {
        /// <summary>
        /// كل السجلات
        /// </summary>
        All = 0,

        /// <summary>
        /// الفعالة فقط
        /// </summary>
        Active = 1,

        /// <summary>
        /// الملغاة فقط
        /// </summary>
        Cancelled = 2
    }

    /// <summary>
    /// فلتر نوع العملية
    /// الاول يعني ايداع او شراء والثاني يعني سحب او بيع
    /// </summary>
    public enum enOpFilter
    {
        /// <summary>
        /// كل العمليات
        /// </summary>
        All = 0,

        /// <summary>
        /// الايداع في المال او الشراء في الذهب
        /// </summary>
        First = 1,

        /// <summary>
        /// السحب في المال او البيع في الذهب
        /// </summary>
        Second = 2
    }

    #endregion

    #region =============================( تعدادات الواجهة )=============================

    /// <summary>
    /// اتجاه دخول وخروج اللوحة اثناء الانتقال
    /// </summary>
    public enum enSlideDirection
    {
        /// <summary>
        /// من اليمين
        /// </summary>
        FromRight = 0,

        /// <summary>
        /// من اليسار
        /// </summary>
        FromLeft = 1,

        /// <summary>
        /// من الاسفل
        /// </summary>
        FromBottom = 2,

        /// <summary>
        /// من الاعلى
        /// </summary>
        FromTop = 3
    }

    /// <summary>
    /// لون البطاقة الاحصائية ويحدد لون مربع الايقونة
    /// </summary>
    public enum enStatKind
    {
        /// <summary>
        /// ازرق للمعلومات العامة
        /// </summary>
        Accent = 0,

        /// <summary>
        /// اخضر للنقدية والارباح
        /// </summary>
        Success = 1,

        /// <summary>
        /// ذهبي للذهب
        /// </summary>
        Gold = 2,

        /// <summary>
        /// احمر للسحوبات والتنبيهات
        /// </summary>
        Danger = 3
    }

    /// <summary>
    /// نوع رسالة الاشعار العائمة
    /// </summary>
    public enum enToastKind
    {
        /// <summary>
        /// نجاح
        /// </summary>
        Success = 0,

        /// <summary>
        /// خطأ
        /// </summary>
        Error = 1,

        /// <summary>
        /// معلومة
        /// </summary>
        Info = 2,

        /// <summary>
        /// تحذير
        /// </summary>
        Warning = 3
    }

    /// <summary>
    /// نمط ادخال الارقام في مربع النص
    /// </summary>
    public enum enNumericMode
    {
        /// <summary>
        /// بدون تقييد
        /// </summary>
        None = 0,

        /// <summary>
        /// مبلغ مالي بخانتين عشريتين
        /// </summary>
        Amount = 1,

        /// <summary>
        /// وزن بثلاث خانات عشرية
        /// </summary>
        Weight = 2
    }

    /// <summary>
    /// نمط التاثيرات المرئية المطبقة على العناصر
    /// </summary>
    public enum enEffectMode
    {
        /// <summary>
        /// بدون ظل وبدون توهج
        /// </summary>
        None = 0,

        /// <summary>
        /// توهج فقط
        /// </summary>
        Glow = 1,

        /// <summary>
        /// ظل فقط
        /// </summary>
        Shadow = 2,

        /// <summary>
        /// ظل وتوهج معا
        /// </summary>
        Both = 3
    }

    /// <summary>
    /// نوع العنصر الذي يرسم له الظل او التوهج وهو يحدد حجم التاثير النسبي
    /// </summary>
    public enum enElevationKind
    {
        /// <summary>
        /// بطاقة عادية
        /// </summary>
        Card = 0,

        /// <summary>
        /// نافذة منبثقة كبيرة
        /// </summary>
        Dialog = 1,

        /// <summary>
        /// قائمة منسدلة
        /// </summary>
        Popup = 2,

        /// <summary>
        /// تلميح اداة صغير
        /// </summary>
        Tip = 3,

        /// <summary>
        /// شريط ثابت مثل الشريط العلوي
        /// </summary>
        Bar = 4,

        /// <summary>
        /// عنصر تحكم صغير مثل الزر
        /// </summary>
        Control = 5,

        /// <summary>
        /// لوحة عائمة قابلة للتحريك
        /// </summary>
        Panel = 6
    }

    #endregion

    #region =============================( نتائج قاعدة البيانات )=============================

    /// <summary>
    /// اكواد الارجاع الموحدة للاجراءات المخزنة
    /// يجب ان تطابق القيم المكتوبة في ملف الاجراءات
    /// </summary>
    public enum enDbResult
    {
        /// <summary>
        /// نجاح
        /// </summary>
        Success = 0,

        /// <summary>
        /// مبلغ غير صالح
        /// </summary>
        InvalidAmount = 1,

        /// <summary>
        /// وزن غير صالح
        /// </summary>
        InvalidWeight = 2,

        /// <summary>
        /// عيار غير مدعوم
        /// </summary>
        UnsupportedCarat = 3,

        /// <summary>
        /// عملة غير مدعومة
        /// </summary>
        UnsupportedCurrency = 4,

        /// <summary>
        /// رصيد نقدي غير كاف
        /// </summary>
        InsufficientCash = 5,

        /// <summary>
        /// وزن ذهب غير كاف
        /// </summary>
        InsufficientGold = 6,

        /// <summary>
        /// الحساب غير موجود او ملغي
        /// </summary>
        AccountNotFound = 7,

        /// <summary>
        /// المعاملة غير موجودة
        /// </summary>
        TransactionNotFound = 8,

        /// <summary>
        /// المعاملة ملغاة مسبقا
        /// </summary>
        AlreadyCancelled = 9,

        /// <summary>
        /// المعاملة ناتجة عن تحويل ولا تعدل
        /// </summary>
        LinkedToTransfer = 10,

        /// <summary>
        /// نوع العملية غير صالح
        /// </summary>
        InvalidOperation = 11,

        /// <summary>
        /// الاسم فارغ
        /// </summary>
        EmptyName = 12,

        /// <summary>
        /// العنصر فعال مسبقا ولا يحتاج لاعادة تفعيل
        /// </summary>
        AlreadyActive = 13
    }

    #endregion
}
