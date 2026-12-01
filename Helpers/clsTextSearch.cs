// ============================================================
// الملف البحث النصي
// الدور مقارنة النصوص العربية بشكل متسامح عند البحث
// المشكلة التي يعالجها ان الاسم المكتوب بالهمزة لا يطابق نفسه
// بدون همزة وان الحركات والتطويل تمنع المطابقة
// فيوحد هذا الملف اشكال الحروف المتشابهة قبل المقارنة
//   الهمزات على الالف تعامل كالف عادية
//   الياء والالف المقصورة حرف واحد
//   التاء المربوطة والهاء حرف واحد
//   الحركات والتطويل تحذف
// ويتجاهل الفرق بين الاحرف الكبيرة والصغيرة في اللاتينية
// ============================================================
using System.Text;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة البحث النصي )=============================

    /// <summary>
    /// فئة ساكنة توحد النصوص العربية وتبحث فيها
    /// </summary>
    public static class clsTextSearch
    {
        #region ------------------( التوحيد )------------------

        /// <summary>
        /// يوحد اشكال الحروف المتشابهة ويحذف الحركات
        /// </summary>
        /// <param name="text">
        /// النص الاصلي
        /// </param>
        /// <returns>
        /// النص الموحد وبحروف صغيرة
        /// </returns>
        public static string Normalize(string text)
        {
            // النص الفارغ
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var sb = new StringBuilder(text.Length);

            // مرور على الحروف وتوحيد كل حرف
            foreach (char c in clsNumberParser.NormalizeDigits(text))
            {
                // حذف الحركات من الفتحة الى السكون والتطويل
                if ((c >= 'ً' && c <= 'ٟ') || c == 'ـ' || c == 'ٰ') continue;

                switch (c)
                {
                    // كل اشكال الالف
                    case 'أ':
                    case 'إ':
                    case 'آ':
                    case 'ٱ':
                        sb.Append('ا');
                        break;
                    // الالف المقصورة والياء الفارسية
                    case 'ى':
                    case 'ی':
                        sb.Append('ي');
                        break;
                    // التاء المربوطة
                    case 'ة':
                        sb.Append('ه');
                        break;
                    // الكاف الفارسية
                    case 'ک':
                        sb.Append('ك');
                        break;
                    default:
                        sb.Append(char.ToLowerInvariant(c));
                        break;
                }
            }

            return sb.ToString();
        }

        #endregion

        #region ------------------( البحث )------------------

        /// <summary>
        /// يتحقق من احتواء نص على كلمة بحث بعد التوحيد
        /// </summary>
        /// <param name="text">
        /// النص الذي يبحث فيه
        /// </param>
        /// <param name="term">
        /// كلمة البحث
        /// </param>
        /// <returns>
        /// صحيح اذا كان النص يحتوي كلمة البحث او كانت كلمة البحث فارغة
        /// </returns>
        public static bool Contains(string text, string term)
        {
            // كلمة البحث الفارغة تطابق كل شيء
            if (string.IsNullOrWhiteSpace(term)) return true;

            return Normalize(text).Contains(Normalize(term).Trim());
        }

        #endregion
    }

    #endregion
}
