// ============================================================
// الملف نافذة اضافة وتعديل حساب
// الدور نافذة منبثقة لادخال اسم شخص جديد او تعديل اسم موجود
// التحسينات على النسخة القديمة
//   رسالة الخطأ تظهر داخل النافذة مع هزة للحقل بدلا من نافذة رسائل
//   منع الحفظ المزدوج عند الضغط على الزر مرتين
//   اغلاق بمفتاح الهروب وحفظ بمفتاح الادخال
//   النقر خارج النافذة يغلقها
//   اسم فارغ او كله فراغات يرفض قبل الوصول لقاعدة البيانات
//   اسم لم يتغير عند التعديل يغلق النافذة بدون استدعاء قاعدة البيانات
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة نافذة الحساب )=============================

    /// <summary>
    /// يوزر كنترول نافذة منبثقة لاضافة او تعديل حساب
    /// </summary>
    public partial class ucAddEditPerson : UserControl, IDialogView, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب اغلاق النافذة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// الحساب الجاري تعديله او فارغ عند الاضافة
        /// </summary>
        private readonly mPerson __Editing;

        /// <summary>
        /// صحيح اثناء الحفظ لمنع الضغط المزدوج
        /// </summary>
        private bool __IsBusy;

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// بطاقة النافذة التي يحركها محرك الانتقال
        /// </summary>
        public FrameworkElement DialogSurface => dlgSurface;

        /// <summary>
        /// صحيح اذا تم الحفظ بنجاح
        /// </summary>
        public bool Saved { get; private set; }

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ النافذة
        /// </summary>
        /// <param name="person">
        /// الحساب المراد تعديله او فارغ للاضافة
        /// </param>
        public ucAddEditPerson(mPerson person)
        {
            InitializeComponent();
            __Editing = person;

            // ضبط النصوص حسب الوضع
            if (person == null)
            {
                txtHeader.Text = "إضافة حساب";
                txtSub.Text = "أنشئ حسابا جديدا لشخص";
            }
            else
            {
                txtHeader.Text = "تعديل حساب";
                txtSub.Text = "تغيير اسم صاحب الحساب";
                txtGlyph.Text = "";
                txtName.Text = person.FullName;
                txtName.SelectAll();
            }

            Loaded += (_, __) => txtName.Focus();
        }

        #endregion

        #region ------------------( الحفظ )------------------

        /// <summary>
        /// زر الحفظ
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            __SaveAsync();
        }

        /// <summary>
        /// ينفذ الحفظ دون انتظار نتيجته
        /// </summary>
        private async void __SaveAsync()
        {
            // عملية حفظ جارية بالفعل
            if (__IsBusy) return;

            string name = (txtName.Text ?? string.Empty).Trim();

            // مرحلة التحقق من الاسم
            if (name.Length == 0)
            {
                __ShowError("الرجاء إدخال اسم الشخص");
                return;
            }

            // الاسم لم يتغير عند التعديل
            if (__Editing != null && string.Equals(name, __Editing.FullName, StringComparison.Ordinal))
            {
                __RequestClose();
                return;
            }

            // مرحلة الحفظ
            __SetBusy(true);

            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                if (__Editing == null) await sPersonService.InsertAsync(name);
                else await sPersonService.UpdateAsync(__Editing.PersonId, name);
            }, __ShowError, "حفظ حساب");

            __SetBusy(false);

            // نجاح الحفظ
            if (ok)
            {
                Saved = true;
                sToastService.Success(__Editing == null ? "تمت إضافة الحساب" : "تم تعديل الحساب");
                __RequestClose();
            }
        }

        #endregion

        #region ------------------( الواجهة )------------------

        /// <summary>
        /// يعرض رسالة خطأ داخل النافذة ويهز الحقل
        /// </summary>
        /// <param name="message">
        /// الرسالة
        /// </param>
        private void __ShowError(string message)
        {
            txtError.Text = message;
            clsInputBehaviors.SetHasError(txtName, true);

            // كشف سطر الخطأ بانميشن ان لم يكن ظاهرا
            if (bdError.Visibility != Visibility.Visible) clsFeedback.Reveal(bdError);

            clsFeedback.Shake(dlgSurface);
            txtName.Focus();
        }

        /// <summary>
        /// يمسح حالة الخطأ عند بدء الكتابة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Input_Changed(object sender, TextChangedEventArgs e)
        {
            clsInputBehaviors.SetHasError(txtName, false);
            bdError.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// يعطل الازرار اثناء الحفظ
        /// </summary>
        /// <param name="busy">
        /// صحيح عند بدء الحفظ
        /// </param>
        private void __SetBusy(bool busy)
        {
            __IsBusy = busy;
            btnSave.IsEnabled = !busy;
            txtName.IsEnabled = !busy;
        }

        #endregion

        #region ------------------( الاغلاق والاختصارات )------------------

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
            __RequestClose();
        }

        /// <summary>
        /// النقر على الطبقة المعتمة يغلق النافذة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Overlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // النقر كان على الطبقة نفسها وليس على البطاقة
            if (ReferenceEquals(e.OriginalSource, layoutRoot)) __RequestClose();
        }

        /// <summary>
        /// الهروب يغلق والادخال يحفظ
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Root_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // اغلاق النافذة
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                __RequestClose();
            }
            // حفظ الاسم ويتجاهل الادخال اذا كان التركيز على زر لان الزر ينفذ فعله بنفسه
            else if (e.Key == Key.Enter && Keyboard.FocusedElement is not Button)
            {
                e.Handled = true;
                __SaveAsync();
            }
        }

        /// <summary>
        /// يطلب الاغلاق مرة واحدة فقط
        /// </summary>
        private void __RequestClose()
        {
            // الاغلاق جار بالفعل او عملية حفظ جارية
            if (__IsClosing || __IsBusy) return;

            __IsClosing = true;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
