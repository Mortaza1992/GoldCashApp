// ============================================================
// الملف مدير اعدادات الذهب
// الدور تحديد عدد غرامات المثقال الواحد المستخدم في كل التحويلات
// بين الغرام والمثقال داخل البرنامج
// الوزن يخزن في قاعدة البيانات بالغرام دائما
// ويعرض في الشاشات بالوحدتين معا الغرام والمثقال
// عدد غرامات المثقال يقرأ من ملف الاعدادات
// appsettings.json
// تحت المفتاح
// Gold
// ثم المفتاح
// MithqalGrams
// والقيمة الافتراضية اربعة غرامات وربع
// ============================================================
using System;
using System.IO;
using System.Text.Json;

namespace GoldCashApp.Services
{
    #region =============================( فئة الاعدادات )=============================

    /// <summary>
    /// فئة ساكنة تحمل اعدادات الذهب
    /// </summary>
    public static class clsSettings
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// عدد غرامات المثقال الافتراضي
        /// </summary>
        public const decimal DefaultMithqalGrams = 4.25m;

        /// <summary>
        /// ادنى قيمة مقبولة لعدد غرامات المثقال من ملف الاعدادات
        /// </summary>
        private const decimal __MinMithqalGrams = 1m;

        /// <summary>
        /// اعلى قيمة مقبولة لعدد غرامات المثقال من ملف الاعدادات
        /// </summary>
        private const decimal __MaxMithqalGrams = 10m;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// عدد غرامات المثقال الحالي
        /// </summary>
        private static decimal __MithqalGrams = DefaultMithqalGrams;

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// عدد غرامات المثقال الواحد
        /// </summary>
        public static decimal MithqalGrams
        {
            get { return __MithqalGrams; }
        }

        #endregion

        #region ------------------( التهيئة )------------------

        /// <summary>
        /// يقرأ الاعدادات من ملف الاعدادات
        /// يستدعى مرة واحدة عند بدء التطبيق قبل بناء النافذة الرئيسية
        /// </summary>
        public static void Initialize()
        {
            __MithqalGrams = __LoadMithqalGrams();
        }

        /// <summary>
        /// يقرأ عدد غرامات المثقال من ملف الاعدادات
        /// </summary>
        /// <returns>
        /// القيمة المقروءة اذا كانت صالحة والا القيمة الافتراضية
        /// </returns>
        private static decimal __LoadMithqalGrams()
        {
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

                // الملف غير موجود فتستخدم القيمة الافتراضية
                if (!File.Exists(path)) return DefaultMithqalGrams;

                var options = new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };

                using var doc = JsonDocument.Parse(File.ReadAllText(path), options);

                // البحث عن القسم والمفتاح
                if (!doc.RootElement.TryGetProperty("Gold", out JsonElement gold) ||
                    !gold.TryGetProperty("MithqalGrams", out JsonElement value) ||
                    value.ValueKind != JsonValueKind.Number ||
                    !value.TryGetDecimal(out decimal grams))
                    return DefaultMithqalGrams;

                // القيمة خارج المدى المنطقي تعتبر خطأ في الكتابة
                if (grams < __MinMithqalGrams || grams > __MaxMithqalGrams) return DefaultMithqalGrams;

                return grams;
            }
            catch (Exception ex)
            {
                // فشل القراءة لا يوقف التطبيق
                clsLogger.Write(ex, "قراءة عدد غرامات المثقال");
                return DefaultMithqalGrams;
            }
        }

        #endregion
    }

    #endregion
}
