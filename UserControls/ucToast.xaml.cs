// ============================================================
// الملف اشعار عائم
// الدور بطاقة صغيرة تعرض رسالة قصيرة مع ايقونة ملونة حسب نوعها
// لا يعرف الاشعار شيئا عن توقيت ظهوره او اختفائه
// فكل ذلك تتولاه خدمة الاشعارات
// sToastService
// ويكتفي هو بطلب الاغلاق عند النقر عليه او على زر الاغلاق
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة الاشعار )=============================

    /// <summary>
    /// يوزر كنترول يمثل اشعارا واحدا
    /// </summary>
    public partial class ucToast : UserControl
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عندما يطلب المستخدم اغلاق الاشعار
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// صحيح اذا كان الاشعار في مرحلة الاغلاق
        /// </summary>
        public bool IsClosing { get; set; }

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ اشعارا جديدا
        /// </summary>
        /// <param name="message">
        /// نص الرسالة
        /// </param>
        /// <param name="kind">
        /// نوع الاشعار
        /// </param>
        public ucToast(string message, enToastKind kind)
        {
            InitializeComponent();
            txtMessage.Text = message;
            __ApplyKind(kind);
        }

        #endregion

        #region ------------------( الشكل )------------------

        /// <summary>
        /// يضبط لون الايقونة ورمزها حسب نوع الاشعار
        /// يستخدم مرجعا ديناميكيا حتى يتبع الثيم عند تبديله
        /// </summary>
        /// <param name="kind">
        /// نوع الاشعار
        /// </param>
        private void __ApplyKind(enToastKind kind)
        {
            string brush;
            string glyph;

            // اختيار اللون والرمز لكل نوع
            switch (kind)
            {
                case enToastKind.Success:
                    brush = "BrSuccess";
                    glyph = "";
                    break;
                case enToastKind.Error:
                    brush = "BrDanger";
                    glyph = "";
                    break;
                case enToastKind.Warning:
                    brush = "BrWarningSolid";
                    glyph = "";
                    break;
                default:
                    brush = "BrAccent";
                    glyph = "";
                    break;
            }

            tileIcon.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, brush);
            txtGlyph.Text = glyph;
        }

        #endregion

        #region ------------------( الاحداث الداخلية )------------------

        /// <summary>
        /// النقر على الاشعار يغلقه
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Root_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// زر الاغلاق
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            // منع وصول النقرة الى الاشعار نفسه لتجنب الاغلاق مرتين
            e.Handled = true;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
