// ============================================================
// الملف منسق النصوص
// الدور توحيد طريقة عرض الارقام والتواريخ واسماء العملات في كل
// اجزاء البرنامج وعدم الاعتماد على ثقافة الجهاز الحالية
// لان اختلاف الثقافة كان يجعل الرقم يظهر بشكل في الجدول
// وبشكل مختلف في البطاقات
// ============================================================
using System;
using System.Globalization;
using GoldCashApp.Services;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة منسق النصوص )=============================

    /// <summary>
    /// فئة ساكنة تحول القيم الى نصوص جاهزة للعرض بصيغة ثابتة
    /// </summary>
    public static class clsFormat
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// الثقافة الثابتة المستخدمة في كل عمليات التنسيق
        /// </summary>
        private static readonly CultureInfo __Culture = CultureInfo.InvariantCulture;

        #endregion

        #region ------------------( الاعيرة المدعومة )------------------

        /// <summary>
        /// الاعيرة المسموح بها وتطابق قيد الفحص في قاعدة البيانات
        /// </summary>
        public static readonly int[] SupportedCarats = { 18, 21, 22, 24 };

        /// <summary>
        /// العيار الافتراضي المختار عند فتح النوافذ
        /// </summary>
        public const int DefaultCarat = 21;

        #endregion

        #region ------------------( تنسيق الارقام )------------------

        /// <summary>
        /// ينسق مبلغا ماليا بخانتين عشريتين وفاصل الالاف
        /// </summary>
        /// <param name="value">
        /// المبلغ المراد عرضه
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 1,250.00
        /// </returns>
        public static string Amount(decimal value)
        {
            // التنسيق الرقمي القياسي بخانتين عشريتين
            return value.ToString("N2", __Culture);
        }

        /// <summary>
        /// ينسق مبلغا ماليا لوضعه داخل مربع نص للتعديل بدون فاصل الالاف
        /// </summary>
        /// <param name="value">
        /// المبلغ المراد عرضه
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 1250.00
        /// </returns>
        public static string AmountInput(decimal value)
        {
            // ازالة فاصل الالاف حتى لا يتعارض مع قراءة الرقم لاحقا
            return value.ToString("0.00", __Culture);
        }

        /// <summary>
        /// ينسق وزنا بالغرام بثلاث خانات عشرية وفاصل الالاف
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام كما هو مخزن في قاعدة البيانات
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 10.500
        /// </returns>
        public static string Weight(decimal grams)
        {
            // التنسيق الرقمي القياسي بثلاث خانات عشرية
            return grams.ToString("N3", __Culture);
        }

        /// <summary>
        /// ينسق وزنا بالغرام لوضعه داخل مربع نص للتعديل بدون فاصل الالاف
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// نص بدون فاصل الالاف
        /// </returns>
        public static string WeightInput(decimal grams)
        {
            // ازالة فاصل الالاف حتى لا يتعارض مع قراءة الرقم لاحقا
            return grams.ToString("0.000", __Culture);
        }

        /// <summary>
        /// ينسق وزنا بالغرام مع الكلمة غرام
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// نص يتكون من الوزن بثلاث خانات عشرية ثم كلمة غرام
        /// </returns>
        public static string GramsWithUnit(decimal grams)
        {
            return Weight(grams) + " غرام";
        }

        /// <summary>
        /// ينسق وزنا بالغرام ويحوله الى مثقال ثم يضيف الكلمة مثقال
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// نص يتكون من الوزن بالمثقال بثلاث خانات عشرية ثم كلمة مثقال
        /// </returns>
        public static string MithqalWithUnit(decimal grams)
        {
            return Mithqal(grams) + " مثقال";
        }

        /// <summary>
        /// ينسق وزنا بالغرام ويحوله الى مثقال بثلاث خانات عشرية وفاصل الالاف
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// الرقم بالمثقال
        /// </returns>
        public static string Mithqal(decimal grams)
        {
            return ToMithqal(grams).ToString("N3", __Culture);
        }

        /// <summary>
        /// ينسق وزنا بالغرام ويحوله الى مثقال لوضعه داخل مربع نص بدون فاصل الالاف
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// الرقم بالمثقال بدون فاصل الالاف
        /// </returns>
        public static string MithqalInput(decimal grams)
        {
            return ToMithqal(grams).ToString("0.000", __Culture);
        }

        /// <summary>
        /// ينسق وزنا بالوحدتين معا في سطر واحد
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// نص يتكون من الوزن بالمثقال ثم الوزن بالغرام يفصل بينهما فاصل نقطي
        /// </returns>
        public static string WeightBoth(decimal grams)
        {
            return MithqalWithUnit(grams) + "  •  " + GramsWithUnit(grams);
        }

        #endregion

        #region ------------------( تحويل المثقال )------------------

        /// <summary>
        /// يحول وزنا بالغرام الى مثقال
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// الوزن بالمثقال بدون تقريب
        /// </returns>
        public static decimal ToMithqal(decimal grams)
        {
            // المثقال يساوي عددا ثابتا من الغرامات
            return grams / clsSettings.MithqalGrams;
        }

        /// <summary>
        /// يحول وزنا بالمثقال الى غرامات بثلاث خانات عشرية
        /// </summary>
        /// <param name="mithqal">
        /// الوزن بالمثقال
        /// </param>
        /// <returns>
        /// الوزن بالغرام مقربا الى ثلاث خانات لتناسب عمود الوزن في قاعدة البيانات
        /// </returns>
        public static decimal ToGrams(decimal mithqal)
        {
            return Math.Round(mithqal * clsSettings.MithqalGrams, 3, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// يحسب سعر الغرام التقريبي من المبلغ والوزن
        /// </summary>
        /// <param name="amount">
        /// المبلغ الكلي
        /// </param>
        /// <param name="grams">
        /// الوزن بالغرام وهو اكبر من صفر
        /// </param>
        /// <returns>
        /// سعر الغرام مقربا الى خانتين
        /// </returns>
        public static decimal PricePerGram(decimal amount, decimal grams)
        {
            return Math.Round(amount / grams, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// يحسب سعر المثقال التقريبي من المبلغ والوزن
        /// </summary>
        /// <param name="amount">
        /// المبلغ الكلي
        /// </param>
        /// <param name="grams">
        /// الوزن بالغرام وهو اكبر من صفر
        /// </param>
        /// <returns>
        /// سعر المثقال مقربا الى خانتين
        /// </returns>
        public static decimal PricePerMithqal(decimal amount, decimal grams)
        {
            return Math.Round(amount / grams * clsSettings.MithqalGrams, 2, MidpointRounding.AwayFromZero);
        }

        #endregion

        #region ------------------( العملات والعيارات )------------------

        /// <summary>
        /// يعيد الاسم العربي للعملة
        /// </summary>
        /// <param name="code">
        /// رمز العملة المخزن في قاعدة البيانات
        /// </param>
        /// <returns>
        /// اسم العملة بالعربية
        /// </returns>
        public static string CurrencyName(string code)
        {
            // تحويل رمز الليرة الى اسمها
            if (code == "TL") return "ليرة تركية";

            // تحويل رمز الدولار الى اسمه
            if (code == "USD") return "دولار";

            // اي رمز اخر يعرض كما هو
            return code ?? string.Empty;
        }

        /// <summary>
        /// يعيد رمز العملة المختصر
        /// </summary>
        /// <param name="code">
        /// رمز العملة المخزن في قاعدة البيانات
        /// </param>
        /// <returns>
        /// الرمز المختصر مثل علامة الليرة او علامة الدولار
        /// </returns>
        public static string CurrencySymbol(string code)
        {
            // رمز الليرة التركية
            if (code == "TL") return "₺";

            // رمز الدولار
            if (code == "USD") return "$";

            // اي رمز اخر يعرض كما هو
            return code ?? string.Empty;
        }

        /// <summary>
        /// ينسق مبلغا مع رمز عملته
        /// </summary>
        /// <param name="value">
        /// المبلغ
        /// </param>
        /// <param name="code">
        /// رمز العملة
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 1,250.00 ₺
        /// </returns>
        public static string Money(decimal value, string code)
        {
            // دمج المبلغ المنسق مع رمز العملة
            return Amount(value) + " " + CurrencySymbol(code);
        }

        /// <summary>
        /// يعيد اسم العيار للعرض
        /// </summary>
        /// <param name="carat">
        /// رقم العيار
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// عيار 21
        /// </returns>
        public static string CaratName(int carat)
        {
            // كلمة عيار يتبعها الرقم
            return "عيار " + carat.ToString(__Culture);
        }

        /// <summary>
        /// يحول تعداد العملة الى الرمز المخزن في قاعدة البيانات
        /// </summary>
        /// <param name="currency">
        /// قيمة التعداد
        /// </param>
        /// <returns>
        /// رمز العملة
        /// </returns>
        public static string CurrencyCode(GoldCashApp.Core.enCurrency currency)
        {
            // التعداد يطابق الرمز المخزن بالاسم نفسه
            return currency.ToString();
        }

        #endregion

        #region ------------------( التواريخ )------------------

        /// <summary>
        /// ينسق تاريخا بدون وقت
        /// </summary>
        /// <param name="value">
        /// التاريخ
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 2026-10-27
        /// </returns>
        public static string Date(DateTime value)
        {
            // سنة ثم شهر ثم يوم
            return value.ToString("yyyy-MM-dd", __Culture);
        }

        /// <summary>
        /// ينسق تاريخا مع الوقت
        /// </summary>
        /// <param name="value">
        /// التاريخ والوقت
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// 2026-10-27 10:52
        /// ويجب عرضه باتجاه من اليسار لليمين حتى يقرأ من اليمين دقائق ثم ساعات ثم يوم ثم شهر ثم سنة
        /// </returns>
        public static string DateTimeText(DateTime value)
        {
            // سنة ثم شهر ثم يوم ثم ساعة ودقيقة
            return value.ToString("yyyy-MM-dd HH:mm", __Culture);
        }

        /// <summary>
        /// ينسق تاريخا بصيغة طويلة بالاسماء العربية للايام والشهور
        /// </summary>
        /// <param name="value">
        /// التاريخ
        /// </param>
        /// <returns>
        /// نص بالشكل التالي
        /// الثلاثاء 27 اكتوبر 2026
        /// وفي حال عدم توفر الثقافة العربية يعاد التاريخ بالصيغة العادية
        /// </returns>
        public static string LongDate(DateTime value)
        {
            try
            {
                // ثقافة مصر تستخدم التقويم الميلادي واسماء الشهور العربية
                var arabic = CultureInfo.GetCultureInfo("ar-EG");
                return value.ToString("dddd d MMMM yyyy", arabic);
            }
            catch (CultureNotFoundException)
            {
                // الثقافة غير متوفرة على الجهاز
                return Date(value);
            }
        }

        #endregion
    }

    #endregion
}
