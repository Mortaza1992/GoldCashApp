// ============================================================
// الملف نافذة الايداع والسحب النقدي
// الدور نافذة منبثقة واحدة تخدم اربع حالات
//   ايداع جديد وسحب جديد وتعديل ايداع وتعديل سحب
// الاخطاء المنطقية التي اصلحت عن النسخة القديمة
//   كان المبلغ يقرأ بثقافة الجهاز فيقرأ الرقم عشرة فاصلة خمسة المكتوب بالنقطة
//   في الثقافة التركية على انه مئة وخمسة واصبح يقرأ بمحلل ثابت
//   كان المتاح للسحب لا يحسب عند التعديل فيمنع تعديل سحب مشروع
//   فاصبح المتاح يشمل مبلغ السحب القديم المعدل
//   كان رقم المعاملة المعدلة يعرض بصيغة تحتوي فاصل الالاف فيرفض عند الحفظ
//   فاصبح يعرض بصيغة صافية قابلة للقراءة
//   كانت الاخطاء تعرض في نوافذ رسائل مستقلة فاصبحت داخل النافذة
// التحقق النهائي من الرصيد يتم في قاعدة البيانات داخل معاملة قفل
// وما يظهر هنا لتسهيل الادخال فقط
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة نافذة النقدية )=============================

    /// <summary>
    /// يوزر كنترول نافذة ايداع او سحب او تعديل معاملة نقدية
    /// </summary>
    public partial class ucCashDialog : UserControl, IDialogView, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب اغلاق النافذة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// رقم الشخص صاحب الحساب
        /// </summary>
        private readonly int __PersonId;

        /// <summary>
        /// نوع العملية
        /// </summary>
        private readonly enCashOperation __Op;

        /// <summary>
        /// ملخص الارصدة لحساب المتاح
        /// </summary>
        private readonly List<dtoCashSummary> __Summary;

        /// <summary>
        /// المعاملة الجاري تعديلها او فارغ عند الاضافة
        /// </summary>
        private readonly mCashTransaction __Editing;

        /// <summary>
        /// صحيح اثناء الحفظ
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
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="op">
        /// نوع العملية
        /// </param>
        /// <param name="summary">
        /// ملخص الارصدة ويستخدم لحساب المتاح عند السحب
        /// </param>
        /// <param name="editing">
        /// المعاملة المراد تعديلها او فارغ للاضافة
        /// </param>
        public ucCashDialog(int personId, enCashOperation op, List<dtoCashSummary> summary, mCashTransaction editing)
        {
            InitializeComponent();

            __PersonId = personId;
            __Op = op;
            __Summary = summary ?? new List<dtoCashSummary>();
            __Editing = editing;

            __ApplyTexts();
            __FillCurrencies();
            __FillEditingValues();

            Loaded += (_, __) =>
            {
                // لا يوجد رصيد للسحب
                if (__Op == enCashOperation.Withdraw && __Editing == null && cmbCurrency.Items.Count == 0)
                {
                    btnSave.IsEnabled = false;
                    __ShowError("لا يوجد رصيد متاح للسحب");
                    return;
                }

                txtAmount.Focus();
                txtAmount.SelectAll();
            };
        }

        #endregion

        #region ------------------( تهيئة الواجهة )------------------

        /// <summary>
        /// يضبط العناوين والالوان بحسب الحالة
        /// </summary>
        private void __ApplyTexts()
        {
            bool deposit = __Op == enCashOperation.Deposit;

            // العنوان بحسب الاضافة او التعديل
            txtHeader.Text = __Editing != null
                ? (deposit ? "تعديل إيداع" : "تعديل سحب")
                : (deposit ? "إيداع نقدي" : "سحب نقدي");

            txtSub.Text = deposit ? "إضافة مبلغ إلى الحساب" : "خصم مبلغ من الحساب";

            // لون الايقونة ورمزها
            if (deposit)
            {
                txtGlyph.Text = "";
            }
            else
            {
                tileIcon.Style = (Style)FindResource("sIconTileDanger");
                btnSave.Style = (Style)FindResource("sButtonDanger");
                txtGlyph.Text = "";
            }

            if (__Editing != null) txtGlyph.Text = "";
        }

        /// <summary>
        /// يملا قائمة العملات
        /// </summary>
        private void __FillCurrencies()
        {
            cmbCurrency.Items.Clear();

            // في السحب الجديد تعرض العملات التي لها رصيد فقط
            if (__Op == enCashOperation.Withdraw && __Editing == null)
            {
                foreach (var s in __Summary.Where(x => x.Remaining > 0))
                    cmbCurrency.Items.Add(new ComboBoxItem { Content = s.CurrencyDisplay, Tag = s.Currency });
            }
            // غير ذلك تعرض كل العملات المدعومة
            else
            {
                foreach (enCurrency c in Enum.GetValues(typeof(enCurrency)))
                {
                    string code = clsFormat.CurrencyCode(c);
                    cmbCurrency.Items.Add(new ComboBoxItem { Content = clsFormat.CurrencyName(code), Tag = code });
                }
            }

            if (cmbCurrency.Items.Count > 0) cmbCurrency.SelectedIndex = 0;
        }

        /// <summary>
        /// يملا الحقول بقيم المعاملة عند التعديل
        /// </summary>
        private void __FillEditingValues()
        {
            // وضع الاضافة
            if (__Editing == null) return;

            txtAmount.Text = clsFormat.AmountInput(__Editing.Amount);
            txtNotes.Text = __Editing.Notes;

            // اختيار عملة المعاملة
            foreach (ComboBoxItem item in cmbCurrency.Items)
            {
                if ((item.Tag as string) == __Editing.Currency)
                {
                    cmbCurrency.SelectedItem = item;
                    break;
                }
            }
        }

        #endregion

        #region ------------------( المتاح للسحب )------------------

        /// <summary>
        /// يحسب المبلغ المتاح للسحب في عملة معينة
        /// </summary>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <returns>
        /// المتاح للسحب
        /// </returns>
        private decimal __GetAvailable(string currency)
        {
            decimal remaining = __Summary.FirstOrDefault(s => s.Currency == currency)?.Remaining ?? 0m;

            // عند تعديل سحب فعال بنفس العملة فمبلغه القديم يعود للمتاح لانه سيستبدل
            if (__Editing != null && !__Editing.IsDeposit && !__Editing.IsCancelled && __Editing.Currency == currency)
                remaining += __Editing.Amount;

            return remaining;
        }

        /// <summary>
        /// يحدث سطر المتاح عند تغير العملة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Currency_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // لا يظهر المتاح الا في السحب
            if (__Op != enCashOperation.Withdraw)
            {
                pnlAvailable.Visibility = Visibility.Collapsed;
                return;
            }

            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null)
            {
                pnlAvailable.Visibility = Visibility.Collapsed;
                return;
            }

            decimal available = __GetAvailable(currency);
            txtAvailable.Text = "المتاح للسحب  " + clsFormat.Money(available, currency);
            btnMax.IsEnabled = available > 0;
            pnlAvailable.Visibility = Visibility.Visible;

            __ClearError();
        }

        /// <summary>
        /// زر الحد الاقصى يملا المبلغ بكل المتاح
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnMax_Click(object sender, RoutedEventArgs e)
        {
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null) return;

            decimal available = __GetAvailable(currency);

            // لا يوجد متاح
            if (available <= 0) return;

            txtAmount.Text = clsFormat.AmountInput(available);
            txtAmount.Focus();
            txtAmount.CaretIndex = txtAmount.Text.Length;
        }

        #endregion

        #region ------------------( الحفظ )------------------

        /// <summary>
        /// زر التاكيد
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
        /// يتحقق من المدخلات ثم يحفظ
        /// </summary>
        private async void __SaveAsync()
        {
            // عملية حفظ جارية بالفعل
            if (__IsBusy || !btnSave.IsEnabled) return;

            // مرحلة قراءة العملة
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null)
            {
                __ShowError("الرجاء اختيار العملة", cmbCurrency);
                return;
            }

            // مرحلة قراءة المبلغ بمحلل ثابت
            if (!clsNumberParser.TryParseAmount(txtAmount.Text, out decimal amount))
            {
                __ShowError("الرجاء إدخال مبلغ صحيح أكبر من صفر بخانتين عشريتين كحد أقصى", txtAmount);
                return;
            }

            // مرحلة التحقق من المتاح قبل الذهاب الى قاعدة البيانات
            if (__Op == enCashOperation.Withdraw)
            {
                decimal available = __GetAvailable(currency);
                if (amount > available)
                {
                    __ShowError("المبلغ يتجاوز المتاح للسحب " + clsFormat.Money(available, currency), txtAmount);
                    return;
                }
            }

            string notes = (txtNotes.Text ?? string.Empty).Trim();
            string opType = __Op == enCashOperation.Deposit ? "Deposit" : "Withdraw";

            // مرحلة الحفظ
            __SetBusy(true);

            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                if (__Editing != null)
                    await sCashService.UpdateAsync(__Editing.CashTransactionId, amount, currency, opType, notes);
                else
                    await sCashService.InsertAsync(__PersonId, amount, currency, opType, notes);
            }, msg => __ShowError(msg), "حفظ معاملة نقدية");

            __SetBusy(false);

            // نجاح الحفظ
            if (ok)
            {
                Saved = true;
                sToastService.Success(__Editing != null ? "تم حفظ التعديل"
                                      : (__Op == enCashOperation.Deposit ? "تم تسجيل الإيداع" : "تم تسجيل السحب"));
                __RequestClose();
            }
        }

        #endregion

        #region ------------------( الاخطاء والحالة )------------------

        /// <summary>
        /// يعرض رسالة خطأ داخل النافذة
        /// </summary>
        /// <param name="message">
        /// الرسالة
        /// </param>
        /// <param name="field">
        /// الحقل المسبب للخطأ ليلون ويأخذ التركيز
        /// </param>
        private void __ShowError(string message, Control field = null)
        {
            txtError.Text = message;

            // تلوين الحقل المسبب
            if (field != null)
            {
                clsInputBehaviors.SetHasError(field, true);
                field.Focus();
            }

            // كشف سطر الخطأ بانميشن ان لم يكن ظاهرا
            if (bdError.Visibility != Visibility.Visible) clsFeedback.Reveal(bdError);

            clsFeedback.Shake(dlgSurface);
        }

        /// <summary>
        /// يمسح حالة الخطأ
        /// </summary>
        private void __ClearError()
        {
            clsInputBehaviors.SetHasError(txtAmount, false);
            clsInputBehaviors.SetHasError(cmbCurrency, false);
            bdError.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// يمسح الخطأ عند بدء الكتابة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Input_Changed(object sender, TextChangedEventArgs e)
        {
            __ClearError();
        }

        /// <summary>
        /// يعطل الحقول اثناء الحفظ
        /// </summary>
        /// <param name="busy">
        /// صحيح عند بدء الحفظ
        /// </param>
        private void __SetBusy(bool busy)
        {
            __IsBusy = busy;
            btnSave.IsEnabled = !busy;
            txtAmount.IsEnabled = !busy;
            cmbCurrency.IsEnabled = !busy;
            txtNotes.IsEnabled = !busy;
            pnlAvailable.IsEnabled = !busy;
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
            // الهروب يغلق القائمة المنسدلة اولا اذا كانت مفتوحة
            if (Keyboard.FocusedElement is ComboBox combo && combo.IsDropDownOpen) return;

            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                __RequestClose();
            }
            // الادخال يحفظ عندما يكون التركيز في مربع نص احادي السطر
            else if (e.Key == Key.Enter && Keyboard.FocusedElement is TextBox { AcceptsReturn: false })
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
            // الاغلاق جار بالفعل او حفظ جار
            if (__IsClosing || __IsBusy) return;

            __IsClosing = true;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
