// ============================================================
// الملف نافذة التاكيد
// الدور نافذة منبثقة تسأل المستخدم قبل تنفيذ فعل مهم
// مثل الغاء حساب او الغاء معاملة
// وهي بديل عن نافذة الرسائل التقليدية لتبقى بنفس هوية البرنامج
// ولا توقف خيط الواجهة بل تعيد النتيجة عبر المنقل
// clsNavigator.ConfirmAsync
// في الفعل الخطير يوضع التركيز على زر الالغاء افتراضيا
// حتى لا يؤكد المستخدم بالخطأ بضغطة مفتاح الادخال
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;
using GoldCashApp.Helpers;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة نافذة التاكيد )=============================

    /// <summary>
    /// يوزر كنترول نافذة تاكيد بزرين
    /// </summary>
    public partial class ucConfirmDialog : UserControl, IDialogView, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب اغلاق النافذة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        /// <summary>
        /// الفعل خطير ويلون بالاحمر
        /// </summary>
        private readonly bool __Danger;

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// بطاقة النافذة التي يحركها محرك الانتقال
        /// </summary>
        public FrameworkElement DialogSurface => dlgSurface;

        /// <summary>
        /// صحيح اذا اكد المستخدم الفعل
        /// </summary>
        public bool Confirmed { get; private set; }

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ نافذة التاكيد
        /// </summary>
        /// <param name="title">
        /// العنوان
        /// </param>
        /// <param name="message">
        /// نص السؤال
        /// </param>
        /// <param name="confirmText">
        /// نص زر التاكيد
        /// </param>
        /// <param name="danger">
        /// صحيح اذا كان الفعل خطيرا
        /// </param>
        public ucConfirmDialog(string title, string message, string confirmText, bool danger)
        {
            InitializeComponent();

            __Danger = danger;
            txtTitle.Text = title;
            txtMessage.Text = message;
            btnConfirm.Content = confirmText;

            // ضبط الالوان والرمز حسب خطورة الفعل
            if (danger)
            {
                btnConfirm.Style = (Style)FindResource("sButtonDanger");
                tileIcon.Style = (Style)FindResource("sIconTileDanger");
                txtGlyph.Text = "";
            }
            else
            {
                txtGlyph.Text = "";
            }

            // في الفعل الخطير يبدأ التركيز على زر الالغاء
            Loaded += (_, __) =>
            {
                if (__Danger) btnCancel.Focus();
                else btnConfirm.Focus();
            };
        }

        #endregion

        #region ------------------( الاحداث الداخلية )------------------

        /// <summary>
        /// زر التاكيد
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = true;
            __RequestClose();
        }

        /// <summary>
        /// زر الالغاء
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            __RequestClose();
        }

        /// <summary>
        /// النقر خارج البطاقة يعني الالغاء
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Overlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // النقر كان على الطبقة المعتمة نفسها وليس على عنصر داخل البطاقة
            if (ReferenceEquals(e.OriginalSource, layoutRoot))
            {
                Confirmed = false;
                __RequestClose();
            }
        }

        /// <summary>
        /// مفتاح الهروب يلغي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Root_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // الهروب يغلق النافذة بدون تاكيد
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Confirmed = false;
                __RequestClose();
            }
        }

        #endregion

        #region ------------------( دوال مساعدة )------------------

        /// <summary>
        /// يطلب اغلاق النافذة مرة واحدة فقط
        /// </summary>
        private void __RequestClose()
        {
            // الاغلاق جار بالفعل
            if (__IsClosing) return;

            __IsClosing = true;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
