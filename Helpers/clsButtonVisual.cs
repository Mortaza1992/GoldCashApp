// ============================================================
// الملف خصائص مظهر الازرار
// الدور توفير خاصية مرفقة تحدد فرشاة التمرير فوق الزر
// حتى تستطيع قوالب الازرار الشفافة اخذ لون التمرير من الستايل
// بدلا من تثبيته داخل القالب فيتغير لون التمرير مع كل نوع زر
// ============================================================
using System.Windows;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة مظهر الازرار )=============================

    /// <summary>
    /// فئة ساكنة تعرف الخصائص المرفقة الخاصة بمظهر الازرار
    /// </summary>
    public static class clsButtonVisual
    {
        #region ------------------( فرشاة التمرير )------------------

        /// <summary>
        /// خاصية الفرشاة التي تظهر بتلاش عند مرور الفأرة فوق الزر
        /// </summary>
        public static readonly DependencyProperty HoverBrushProperty =
            DependencyProperty.RegisterAttached(
                "HoverBrush",
                typeof(Brush),
                typeof(clsButtonVisual),
                new PropertyMetadata(null));

        /// <summary>
        /// يقرأ فرشاة التمرير من عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <returns>
        /// الفرشاة او فارغ
        /// </returns>
        public static Brush GetHoverBrush(DependencyObject element)
        {
            // قراءة قيمة الخاصية
            return (Brush)element.GetValue(HoverBrushProperty);
        }

        /// <summary>
        /// يضبط فرشاة التمرير على عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <param name="value">
        /// الفرشاة
        /// </param>
        public static void SetHoverBrush(DependencyObject element, Brush value)
        {
            // كتابة قيمة الخاصية
            element.SetValue(HoverBrushProperty, value);
        }

        #endregion
    }

    #endregion
}
