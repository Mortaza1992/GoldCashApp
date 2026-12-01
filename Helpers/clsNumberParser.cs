// ============================================================
// الملف محلل الارقام
// الدور قراءة المبالغ والاوزان التي يكتبها المستخدم بشكل آمن
// المشكلة التي يعالجها هذا الملف ان القراءة العادية تعتمد على
// ثقافة الجهاز ففي الثقافة التركية يقرأ الرقم عشرة فاصلة خمسة
// المكتوب بالنقطة على انه مئة وخمسة لان النقطة فاصل الالاف
// وهذا خطأ مالي خطير لذلك تتم القراءة هنا بثقافة ثابتة
// مع دعم الارقام العربية الهندية وعلامات الفصل العربية
// ============================================================
using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة محلل الارقام )=============================

    /// <summary>
    /// فئة ساكنة تحول النص المكتوب الى رقم عشري موجب
    /// </summary>
    public static class clsNumberParser
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اكبر مبلغ مسموح به ويناسب عمود المبلغ في قاعدة البيانات
        /// </summary>
        public const decimal MaxAmount = 999999999999.99m;

        /// <summary>
        /// اكبر وزن مسموح به ويناسب عمود الوزن في قاعدة البيانات
        /// </summary>
        public const decimal MaxWeight = 999999999.999m;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// نمط الرقم الصالح بعد التطبيع
        /// ارقام ثم جزء كسري اختياري
        /// </summary>
        private static readonly Regex __ValidNumber =
            new Regex(@"^(\d+(\.\d*)?|\.\d+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        #endregion

        #region ------------------( الواجهة العامة )------------------

        /// <summary>
        /// يحول الارقام العربية الهندية والفارسية الى ارقام لاتينية
        /// ويوحد علامات الفصل العشرية والالاف العربية
        /// </summary>
        /// <param name="text">
        /// النص المدخل
        /// </param>
        /// <returns>
        /// النص بعد التطبيع او نص فارغ اذا كان المدخل فارغا
        /// </returns>
        public static string NormalizeDigits(string text)
        {
            // النص الفارغ يعاد كما هو
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var sb = new StringBuilder(text.Length);

            // المرور على كل حرف وتحويله عند الحاجة
            foreach (char c in text)
            {
                // الارقام العربية الهندية من صفر الى تسعة
                if (c >= '٠' && c <= '٩')
                {
                    sb.Append((char)('0' + (c - '٠')));
                }
                // الارقام الفارسية من صفر الى تسعة
                else if (c >= '۰' && c <= '۹')
                {
                    sb.Append((char)('0' + (c - '۰')));
                }
                // الفاصلة العشرية العربية
                else if (c == '٫')
                {
                    sb.Append('.');
                }
                // فاصل الالاف العربي والفاصلة العربية
                else if (c == '٬' || c == '،')
                {
                    sb.Append(',');
                }
                // اي حرف اخر يبقى كما هو
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// يقرأ مبلغا ماليا موجبا بخانتين عشريتين كحد اقصى
        /// </summary>
        /// <param name="text">
        /// النص المكتوب
        /// </param>
        /// <param name="value">
        /// المبلغ المقروء او صفر عند الفشل
        /// </param>
        /// <returns>
        /// صحيح عند النجاح
        /// </returns>
        public static bool TryParseAmount(string text, out decimal value)
        {
            // المبلغ له خانتان عشريتان
            return __TryParse(text, 2, MaxAmount, out value);
        }

        /// <summary>
        /// يقرأ وزنا موجبا بثلاث خانات عشرية كحد اقصى
        /// </summary>
        /// <param name="text">
        /// النص المكتوب
        /// </param>
        /// <param name="value">
        /// الوزن المقروء او صفر عند الفشل
        /// </param>
        /// <returns>
        /// صحيح عند النجاح
        /// </returns>
        public static bool TryParseWeight(string text, out decimal value)
        {
            // الوزن له ثلاث خانات عشرية
            return __TryParse(text, 3, MaxWeight, out value);
        }

        #endregion

        #region ------------------( القراءة الداخلية )------------------

        /// <summary>
        /// يقرأ الرقم بثقافة ثابتة مع التحقق من الموجب والحد الاعلى والخانات العشرية
        /// </summary>
        /// <param name="text">
        /// النص المكتوب
        /// </param>
        /// <param name="maxDecimals">
        /// اقصى عدد خانات عشرية مسموح
        /// </param>
        /// <param name="max">
        /// اكبر قيمة مسموحة
        /// </param>
        /// <param name="value">
        /// الرقم المقروء او صفر عند الفشل
        /// </param>
        /// <returns>
        /// صحيح عند النجاح
        /// </returns>
        private static bool __TryParse(string text, int maxDecimals, decimal max, out decimal value)
        {
            value = 0m;

            // النص الفارغ او الفراغات فقط مرفوض
            if (string.IsNullOrWhiteSpace(text)) return false;

            // مرحلة التطبيع وحذف الفراغات وعلامات الاتجاه الخفية
            var sb = new StringBuilder();
            foreach (char c in NormalizeDigits(text))
            {
                // تجاهل الفراغات وعلامات الاتجاه
                if (char.IsWhiteSpace(c) || c == '‎' || c == '‏' ||
                    (c >= '‪' && c <= '‮') || c == ' ')
                    continue;

                sb.Append(c);
            }
            string s = sb.ToString();

            // مرحلة تحديد الفاصل العشري من الفاصل الالفي
            int lastDot = s.LastIndexOf('.');
            int lastComma = s.LastIndexOf(',');
            char decimalSep = '\0';
            char thousandsSep = '\0';

            // وجود النقطة والفاصلة معا يعني ان الاخيرة منهما هي العشرية
            if (lastDot >= 0 && lastComma >= 0)
            {
                decimalSep = lastDot > lastComma ? '.' : ',';
                thousandsSep = decimalSep == '.' ? ',' : '.';
            }
            // وجود النقطة فقط
            else if (lastDot >= 0)
            {
                // تكرار النقطة يعني انها فاصل الالاف
                if (s.IndexOf('.') != lastDot) thousandsSep = '.';
                else decimalSep = '.';
            }
            // وجود الفاصلة فقط
            else if (lastComma >= 0)
            {
                // تكرار الفاصلة يعني انها فاصل الالاف
                if (s.IndexOf(',') != lastComma) thousandsSep = ',';
                else decimalSep = ',';
            }

            // التحقق من سلامة تجميع الالاف قبل حذف الفاصل
            if (thousandsSep != '\0')
            {
                // الجزء الصحيح هو ما قبل الفاصل العشري
                string integerPart = decimalSep == '\0' ? s : s.Substring(0, s.LastIndexOf(decimalSep));
                string[] groups = integerPart.Split(thousandsSep);

                // المجموعة الاولى من خانة الى ثلاث خانات
                if (groups[0].Length < 1 || groups[0].Length > 3) return false;

                // باقي المجموعات ثلاث خانات بالضبط
                for (int i = 1; i < groups.Length; i++)
                {
                    // مجموعة بطول مختلف تعني رقما مكتوبا بشكل خاطئ
                    if (groups[i].Length != 3) return false;
                }
            }

            // مرحلة اعادة بناء النص بالنقطة العشرية فقط
            if (thousandsSep != '\0') s = s.Replace(thousandsSep.ToString(), string.Empty);
            if (decimalSep == ',') s = s.Replace(',', '.');

            // رفض اي نص يحتوي على رموز غير الارقام
            if (!__ValidNumber.IsMatch(s)) return false;

            // مرحلة القراءة بالثقافة الثابتة
            if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal parsed))
                return false;

            // الرقم يجب ان يكون موجبا
            if (parsed <= 0m) return false;

            // الرقم يجب ان لا يتجاوز الحد الاعلى
            if (parsed > max) return false;

            // رفض الرقم الذي يحوي خانات عشرية اكثر من المسموح بدل تقريبه بصمت
            if (parsed != Math.Round(parsed, maxDecimals)) return false;

            value = parsed;
            return true;
        }

        #endregion
    }

    #endregion
}
