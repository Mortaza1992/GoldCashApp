// ============================================================
// الملف مساعد الشجرة المرئية
// الدور توفير دوال مشتركة للتنقل داخل شجرة العناصر
// مثل ايجاد حاوية اللوحات الرئيسية التي تعرض فيها الشاشات
// كانت هذه الدالة مكررة في خمسة يوزر كونترولز فتم نقلها الى هنا
// ============================================================
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة مساعد الشجرة المرئية )=============================

    /// <summary>
    /// فئة ساكنة تحتوي دوال البحث في الشجرة المرئية وادارة التركيز
    /// </summary>
    public static class clsVisualHelper
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اسم الحاوية الرئيسية التي تعرض فيها الشاشات في النافذة الرئيسية
        /// </summary>
        public const string HostName = "pnlHost";

        #endregion

        #region ------------------( البحث في الشجرة )------------------

        /// <summary>
        /// يبحث صعودا عن الحاوية الرئيسية للشاشات
        /// </summary>
        /// <param name="start">
        /// العنصر الذي يبدأ منه البحث
        /// </param>
        /// <returns>
        /// الحاوية او فارغ اذا لم توجد
        /// </returns>
        public static Panel FindHost(DependencyObject start)
        {
            DependencyObject current = start;

            // الصعود في الشجرة حتى نجد الحاوية المسماة
            while (current != null)
            {
                // الحاوية هي لوحة تحمل الاسم المحدد
                if (current is Panel panel && panel.Name == HostName) return panel;

                current = GetParent(current);
            }

            return null;
        }

        /// <summary>
        /// يبحث صعودا عن اول اب من نوع معين
        /// </summary>
        /// <typeparam name="T">
        /// نوع الاب المطلوب
        /// </typeparam>
        /// <param name="start">
        /// العنصر الذي يبدأ منه البحث
        /// </param>
        /// <returns>
        /// الاب او فارغ اذا لم يوجد
        /// </returns>
        public static T FindAncestor<T>(DependencyObject start) where T : DependencyObject
        {
            DependencyObject current = start;

            // الصعود في الشجرة حتى نجد النوع المطلوب
            while (current != null)
            {
                // تطابق النوع المطلوب
                if (current is T match) return match;

                current = GetParent(current);
            }

            return null;
        }

        /// <summary>
        /// يعيد اب العنصر في الشجرة المرئية او المنطقية
        /// </summary>
        /// <param name="child">
        /// العنصر
        /// </param>
        /// <returns>
        /// الاب او فارغ
        /// </returns>
        public static DependencyObject GetParent(DependencyObject child)
        {
            // العناصر غير المرئية مثل المحتوى النصي لا تدعم الشجرة المرئية
            if (child is not Visual && child is not System.Windows.Media.Media3D.Visual3D)
                return LogicalTreeHelper.GetParent(child);

            // الاب في الشجرة المرئية اولا
            DependencyObject visualParent = VisualTreeHelper.GetParent(child);

            // اذا لم يوجد اب مرئي نستخدم الشجرة المنطقية
            return visualParent ?? LogicalTreeHelper.GetParent(child);
        }

        #endregion

        #region ------------------( ادارة التركيز )------------------

        /// <summary>
        /// ينقل التركيز الى اول عنصر قابل للتركيز داخل عنصر
        /// </summary>
        /// <param name="root">
        /// العنصر الذي يراد التركيز داخله
        /// </param>
        public static void FocusFirst(UIElement root)
        {
            // لا يوجد عنصر لنقل التركيز اليه
            if (root == null) return;

            // محاولة نقل التركيز الى اول عنصر داخلي
            root.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        #endregion
    }

    #endregion
}
