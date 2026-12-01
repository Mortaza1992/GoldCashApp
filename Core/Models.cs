// ============================================================
// الملف نماذج البيانات
// الدور تعريف نماذج العرض للنظام وهي الكائنات التي تعرض في
// الجداول والقوائم وتحمل بالاضافة الى بيانات القاعدة نصوصا
// جاهزة للعرض وخصائص تحدد ما يسمح به لكل سجل
// مثل امكانية التعديل او الالغاء
// ============================================================
using System;
using GoldCashApp.Helpers;

namespace GoldCashApp.Core
{
    #region =============================( نموذج الشخص )=============================

    /// <summary>
    /// نموذج الحساب الخاص بشخص
    /// </summary>
    public class mPerson
    {
        #region ------------------( بيانات القاعدة )------------------

        /// <summary>
        /// رقم الشخص
        /// </summary>
        public int PersonId { get; set; }

        /// <summary>
        /// الاسم الكامل
        /// </summary>
        public string FullName { get; set; }

        /// <summary>
        /// هل الحساب ملغي
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// تاريخ انشاء الحساب
        /// </summary>
        public DateTime CreatedAt { get; set; }

        #endregion

        #region ------------------( خصائص العرض )------------------

        /// <summary>
        /// نص حالة الحساب للعرض
        /// </summary>
        public string StateDisplay => IsDeleted ? "ملغي" : "فعال";

        /// <summary>
        /// الحرف الاول من الاسم لعرضه داخل الصورة الرمزية
        /// </summary>
        public string Initial =>
            string.IsNullOrWhiteSpace(FullName) ? "؟" : FullName.Trim().Substring(0, 1);

        /// <summary>
        /// تاريخ الانشاء للعرض
        /// </summary>
        public string CreatedDisplay => clsFormat.Date(CreatedAt);

        #endregion
    }

    #endregion

    #region =============================( نموذج المعاملة النقدية )=============================

    /// <summary>
    /// نموذج معاملة في الحساب المالي
    /// </summary>
    public class mCashTransaction
    {
        #region ------------------( بيانات القاعدة )------------------

        /// <summary>
        /// رقم المعاملة
        /// </summary>
        public int CashTransactionId { get; set; }

        /// <summary>
        /// رقم الشخص صاحب المعاملة
        /// </summary>
        public int PersonId { get; set; }

        /// <summary>
        /// المبلغ
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// رمز العملة
        /// </summary>
        public string Currency { get; set; }

        /// <summary>
        /// نوع العملية ايداع او سحب
        /// </summary>
        public string OperationType { get; set; }

        /// <summary>
        /// هل المعاملة ملغاة
        /// </summary>
        public bool IsCancelled { get; set; }

        /// <summary>
        /// تاريخ المعاملة
        /// </summary>
        public DateTime TransactionDate { get; set; }

        /// <summary>
        /// الملاحظة
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// معرف التحويل الذي يربط هذه المعاملة بمعاملة الذهب المقابلة
        /// ويكون فارغا للمعاملات اليدوية
        /// </summary>
        public Guid? TransferGroupId { get; set; }

        #endregion

        #region ------------------( حالة الواجهة )------------------

        /// <summary>
        /// يحدد ان الحساب مقفل للقراءة فقط لانه ملغي
        /// تضبطه الشاشة بعد جلب السجلات
        /// </summary>
        public bool IsAccountLocked { get; set; }

        #endregion

        #region ------------------( خصائص مشتقة )------------------

        /// <summary>
        /// هل العملية ايداع
        /// </summary>
        public bool IsDeposit => OperationType == "Deposit";

        /// <summary>
        /// هل المعاملة ناتجة عن تحويل بين النقدية والذهب
        /// </summary>
        public bool IsTransfer => TransferGroupId.HasValue;

        /// <summary>
        /// هل يسمح بتعديل المعاملة
        /// لا تعدل الملغاة ولا الناتجة عن تحويل ولا معاملات الحساب الملغي
        /// </summary>
        public bool CanEdit => !IsAccountLocked && !IsCancelled && !IsTransfer;

        /// <summary>
        /// هل يسمح بالغاء المعاملة
        /// </summary>
        public bool CanCancel => !IsAccountLocked && !IsCancelled;

        /// <summary>
        /// هل يسمح باعادة تفعيل المعاملة
        /// تعاد المعاملات الملغاة فقط وبشرط ان يكون الحساب فعالا
        /// </summary>
        public bool CanRestore => !IsAccountLocked && IsCancelled;

        /// <summary>
        /// المبلغ بإشارته الموجبة للايداع والسالبة للسحب
        /// </summary>
        public decimal SignedAmount => IsDeposit ? Amount : -Amount;

        #endregion

        #region ------------------( خصائص العرض )------------------

        /// <summary>
        /// نص العملية للعرض
        /// </summary>
        public string OperationDisplay => IsDeposit ? "إيداع" : "سحب";

        /// <summary>
        /// اسم العملة للعرض
        /// </summary>
        public string CurrencyDisplay => clsFormat.CurrencyName(Currency);

        /// <summary>
        /// نص الحالة للعرض
        /// </summary>
        public string StateDisplay => IsCancelled ? "ملغي" : "فعال";

        /// <summary>
        /// المبلغ منسقا للعرض
        /// </summary>
        public string AmountDisplay => clsFormat.Amount(Amount);

        /// <summary>
        /// المبلغ مسبوقا بعلامة الجمع للايداع وعلامة الطرح للسحب
        /// </summary>
        public string SignedAmountDisplay => (IsDeposit ? "+" : "\u2212") + clsFormat.Amount(Amount);

        /// <summary>
        /// رمز العملة للعرض
        /// </summary>
        public string CurrencySymbol => clsFormat.CurrencySymbol(Currency);

        /// <summary>
        /// التاريخ منسقا للعرض
        /// </summary>
        public string DateDisplay => clsFormat.Date(TransactionDate);

        /// <summary>
        /// التاريخ والوقت بالساعات والدقائق منسقين للعرض
        /// </summary>
        public string DateTimeDisplay => clsFormat.DateTimeText(TransactionDate);

        #endregion
    }

    #endregion

    #region =============================( نموذج معاملة الذهب )=============================

    /// <summary>
    /// نموذج معاملة في حساب الذهب
    /// </summary>
    public class mGoldTransaction
    {
        #region ------------------( بيانات القاعدة )------------------

        /// <summary>
        /// رقم المعاملة
        /// </summary>
        public int GoldTransactionId { get; set; }

        /// <summary>
        /// رقم الشخص صاحب المعاملة
        /// </summary>
        public int PersonId { get; set; }

        /// <summary>
        /// الوزن بالغرام
        /// </summary>
        public decimal Weight { get; set; }

        /// <summary>
        /// العيار
        /// </summary>
        public int Carat { get; set; }

        /// <summary>
        /// المبلغ المدفوع او المقبوض
        /// </summary>
        public decimal CostAmount { get; set; }

        /// <summary>
        /// رمز عملة المبلغ
        /// </summary>
        public string CostCurrency { get; set; }

        /// <summary>
        /// نوع العملية شراء او بيع
        /// </summary>
        public string OperationType { get; set; }

        /// <summary>
        /// هل المعاملة ملغاة
        /// </summary>
        public bool IsCancelled { get; set; }

        /// <summary>
        /// تاريخ المعاملة
        /// </summary>
        public DateTime TransactionDate { get; set; }

        /// <summary>
        /// الملاحظة
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// معرف التحويل الذي يربط هذه المعاملة بمعاملة النقدية المقابلة
        /// ويكون فارغا للمعاملات اليدوية
        /// </summary>
        public Guid? TransferGroupId { get; set; }

        #endregion

        #region ------------------( حالة الواجهة )------------------

        /// <summary>
        /// يحدد ان الحساب مقفل للقراءة فقط لانه ملغي
        /// </summary>
        public bool IsAccountLocked { get; set; }

        #endregion

        #region ------------------( خصائص مشتقة )------------------

        /// <summary>
        /// هل العملية شراء
        /// </summary>
        public bool IsBuy => OperationType == "Buy";

        /// <summary>
        /// هل المعاملة ناتجة عن تحويل بين الذهب والنقدية
        /// </summary>
        public bool IsTransfer => TransferGroupId.HasValue;

        /// <summary>
        /// هل يسمح بتعديل المعاملة
        /// </summary>
        public bool CanEdit => !IsAccountLocked && !IsCancelled && !IsTransfer;

        /// <summary>
        /// هل يسمح بالغاء المعاملة
        /// </summary>
        public bool CanCancel => !IsAccountLocked && !IsCancelled;

        /// <summary>
        /// هل يسمح باعادة تفعيل المعاملة
        /// تعاد المعاملات الملغاة فقط وبشرط ان يكون الحساب فعالا
        /// </summary>
        public bool CanRestore => !IsAccountLocked && IsCancelled;

        /// <summary>
        /// الوزن بإشارته الموجبة للشراء والسالبة للبيع
        /// </summary>
        public decimal SignedWeight => IsBuy ? Weight : -Weight;

        #endregion

        #region ------------------( خصائص العرض )------------------

        /// <summary>
        /// نص العملية للعرض
        /// </summary>
        public string OperationDisplay => IsBuy ? "شراء" : "بيع";

        /// <summary>
        /// اسم العملة للعرض
        /// </summary>
        public string CurrencyDisplay => clsFormat.CurrencyName(CostCurrency);

        /// <summary>
        /// نص الحالة للعرض
        /// </summary>
        public string StateDisplay => IsCancelled ? "ملغي" : "فعال";

        /// <summary>
        /// الوزن بالغرام منسقا للعرض
        /// </summary>
        public string WeightDisplay => clsFormat.Weight(Weight);

        /// <summary>
        /// الوزن بالمثقال منسقا للعرض
        /// </summary>
        public string MithqalDisplay => clsFormat.Mithqal(Weight);

        /// <summary>
        /// المبلغ منسقا للعرض
        /// </summary>
        public string CostDisplay => clsFormat.Amount(CostAmount);

        /// <summary>
        /// الوزن بالغرام مسبوقا بعلامة الجمع للشراء وعلامة الطرح للبيع
        /// </summary>
        public string SignedWeightDisplay => (IsBuy ? "+" : "\u2212") + clsFormat.Weight(Weight);

        /// <summary>
        /// الوزن بالمثقال مسبوقا بعلامة الجمع للشراء وعلامة الطرح للبيع
        /// </summary>
        public string SignedMithqalDisplay => (IsBuy ? "+" : "\u2212") + clsFormat.Mithqal(Weight);

        /// <summary>
        /// القيمة مع رمز العملة للعرض
        /// </summary>
        public string CostWithSymbol => clsFormat.Money(CostAmount, CostCurrency);

        /// <summary>
        /// التاريخ منسقا للعرض
        /// </summary>
        public string DateDisplay => clsFormat.Date(TransactionDate);

        /// <summary>
        /// التاريخ والوقت بالساعات والدقائق منسقين للعرض
        /// </summary>
        public string DateTimeDisplay => clsFormat.DateTimeText(TransactionDate);

        #endregion
    }

    #endregion
    #region =============================( نموذج خانة المجاميع )=============================

    /// <summary>
    /// خانة واحدة في شريط المجاميع اسفل الجداول
    /// </summary>
    public class mSummaryItem
    {
        #region ------------------( الخصائص )------------------

        /// <summary>
        /// العنوان الصغير
        /// </summary>
        public string Caption { get; set; }

        /// <summary>
        /// القيمة المعروضة وقد تحتوي عدة اسطر
        /// </summary>
        public string Value { get; set; }

        /// <summary>
        /// نوع الخانة ويحدد لون القيمة
        /// </summary>
        public enStatKind Kind { get; set; }

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ خانة
        /// </summary>
        /// <param name="caption">
        /// العنوان
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <param name="kind">
        /// النوع
        /// </param>
        public mSummaryItem(string caption, string value, enStatKind kind)
        {
            Caption = caption;
            Value = value;
            Kind = kind;
        }

        #endregion
    }

    #endregion
}
