// ============================================================
// الملف خاصية الايقونة المرفقة
// الدور توفير خاصية مرفقة تحمل رمز ايقونة الخط مثل خط الايقونات
// الخاص بويندوز حتى يمكن وضع ايقونة داخل اي زر بسطر واحد
// وتقوم قوالب الازرار بقراءتها وعرضها بجانب النص
// ============================================================
using System.Windows;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة الايقونة )=============================

    /// <summary>
    /// فئة ساكنة تعرف الخاصية المرفقة الخاصة برمز الايقونة
    /// </summary>
    public static class clsIcon
    {
        #region ------------------( الخصائص المرفقة )------------------

        /// <summary>
        /// خاصية رمز الايقونة وقيمتها الافتراضية فارغة
        /// </summary>
        public static readonly DependencyProperty GlyphProperty =
            DependencyProperty.RegisterAttached(
                "Glyph",
                typeof(string),
                typeof(clsIcon),
                new PropertyMetadata(string.Empty));

        /// <summary>
        /// يقرأ رمز الايقونة من عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر المراد القراءة منه
        /// </param>
        /// <returns>
        /// رمز الايقونة
        /// </returns>
        public static string GetGlyph(DependencyObject element)
        {
            // قراءة قيمة الخاصية من العنصر
            return (string)element.GetValue(GlyphProperty);
        }

        /// <summary>
        /// يضبط رمز الايقونة على عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر المراد الضبط عليه
        /// </param>
        /// <param name="value">
        /// رمز الايقونة
        /// </param>
        public static void SetGlyph(DependencyObject element, string value)
        {
            // كتابة قيمة الخاصية على العنصر
            element.SetValue(GlyphProperty, value);
        }

        #endregion
    }

    #endregion
}
