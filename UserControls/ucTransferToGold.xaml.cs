// ============================================================
// الملف نافذة تحويل النقدية الى ذهب
// الدور تنفيذ عملية واحدة تسحب مبلغا من النقدية وتضيف وزنا الى الذهب
// وتتم العملية كلها داخل معاملة واحدة في قاعدة البيانات
// فاما ان تنجح بطرفيها او تفشل بالكامل ولا يبقى طرف معلق
// الاخطاء التي اصلحت عن النسخة القديمة
//   قراءة المبلغ والوزن بثقافة الجهاز
//   رسائل الخطأ في نوافذ مستقلة
//   عدم عرض سعر الغرام فيصعب كشف خطأ في كتابة الارقام
// وتعرض النافذة سعر الغرام التقريبي مباشرة اثناء الكتابة
// ويوجد للوزن حقلان احدهما بالغرام والاخر بالمثقال
// وعند الكتابة في احدهما يملا الاخر تلقائيا بما يساويه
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
    #region =============================( فئة نافذة التحويل الى ذهب )=============================

    /// <summary>
    /// يوزر كنترول نافذة تحويل نقدية الى ذهب
    /// </summary>
    public partial class ucTransferToGold : UserControl, IDialogView, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب اغلاق النافذة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// رقم الشخص
        /// </summary>
        private readonly int __PersonId;

        /// <summary>
        /// ملخص ارصدة النقدية
        /// </summary>
        private readonly List<dtoCashSummary> __Summary;

        /// <summary>
        /// صحيح اثناء الحفظ
        /// </summary>
        private bool __IsBusy;

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        /// <summary>
        /// مساعد حقلي الوزن ويتولى التحويل بين الغرام والمثقال
        /// </summary>
        private readonly clsWeightPair __Weight;

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// بطاقة النافذة التي يحركها محرك الانتقال
        /// </summary>
        public FrameworkElement DialogSurface => dlgSurface;

        /// <summary>
        /// صحيح اذا تم التحويل بنجاح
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
        /// <param name="summary">
        /// ملخص ارصدة النقدية
        /// </param>
        public ucTransferToGold(int personId, List<dtoCashSummary> summary)
        {
            InitializeComponent();

            __PersonId = personId;
            __Summary = summary ?? new List<dtoCashSummary>();

            // ربط حقلي الوزن وعند اي تغيير يمسح الخطأ ويحدث سعر الغرام
            __Weight = new clsWeightPair(txtWeight, txtMithqal);
            __Weight.Changed += (_, __) =>
            {
                __ClearError();
                __UpdateRate();
            };

            // مرحلة تعبئة العملات التي لها رصيد
            foreach (var s in __Summary.Where(x => x.Remaining > 0))
                cmbCurrency.Items.Add(new ComboBoxItem { Content = s.CurrencyDisplay, Tag = s.Currency });

            if (cmbCurrency.Items.Count > 0) cmbCurrency.SelectedIndex = 0;

            // مرحلة تعبئة الاعيرة
            foreach (int carat in clsFormat.SupportedCarats)
            {
                var item = new ComboBoxItem { Content = clsFormat.CaratName(carat), Tag = carat };
                cmbCarat.Items.Add(item);
                if (carat == clsFormat.DefaultCarat) cmbCarat.SelectedItem = item;
            }

            Loaded += (_, __) =>
            {
                // لا يوجد رصيد للتحويل
                if (cmbCurrency.Items.Count == 0)
                {
                    btnSave.IsEnabled = false;
                    __ShowError("لا يوجد رصيد نقدي متاح للتحويل");
                    return;
                }

                txtAmount.Focus();
            };
        }

        #endregion

        #region ------------------( المتاح وسعر الوحدة )------------------

        /// <summary>
        /// يعيد المتاح للتحويل في عملة
        /// </summary>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <returns>
        /// الرصيد الموجب او صفر
        /// </returns>
        private decimal __GetAvailable(string currency)
        {
            return __Summary.FirstOrDefault(s => s.Currency == currency)?.Remaining ?? 0m;
        }

        /// <summary>
        /// تغير العملة فيتحدث سطر المتاح
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Currency_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null) return;

            decimal available = __GetAvailable(currency);
            txtAvailable.Text = "المتاح للتحويل  " + clsFormat.Money(available, currency);
            btnMax.IsEnabled = available > 0;

            __ClearError();
            __UpdateRate();
        }

        /// <summary>
        /// زر الحد الاقصى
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
            if (available <= 0) return;

            txtAmount.Text = clsFormat.AmountInput(available);
            txtAmount.Focus();
            txtAmount.CaretIndex = txtAmount.Text.Length;
        }

        /// <summary>
        /// يحسب ويعرض سعر الغرام وسعر المثقال التقريبيين اذا كان المبلغ والوزن صالحين
        /// </summary>
        private void __UpdateRate()
        {
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;

            // لا يمكن الحساب الا اذا كان الرقمان صالحين
            if (currency == null ||
                !clsNumberParser.TryParseAmount(txtAmount.Text, out decimal amount) ||
                !__Weight.TryGetGrams(out decimal weight))
            {
                bdRate.Visibility = Visibility.Collapsed;
                return;
            }

            // سعر الغرام وسعر المثقال معا
            txtRate.Text = "سعر الغرام  " + clsFormat.Money(clsFormat.PricePerGram(amount, weight), currency) +
                           "   •   سعر المثقال  " + clsFormat.Money(clsFormat.PricePerMithqal(amount, weight), currency);
            bdRate.Visibility = Visibility.Visible;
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
        /// يتحقق من المدخلات ثم ينفذ التحويل
        /// </summary>
        private async void __SaveAsync()
        {
            // عملية حفظ جارية بالفعل
            if (__IsBusy || !btnSave.IsEnabled) return;

            // مرحلة العملة
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null)
            {
                __ShowError("الرجاء اختيار العملة", cmbCurrency);
                return;
            }

            // مرحلة المبلغ
            if (!clsNumberParser.TryParseAmount(txtAmount.Text, out decimal amount))
            {
                __ShowError("الرجاء إدخال مبلغ صحيح أكبر من صفر", txtAmount);
                return;
            }

            // المبلغ اكبر من المتاح
            decimal available = __GetAvailable(currency);
            if (amount > available)
            {
                __ShowError("المبلغ يتجاوز المتاح للتحويل " + clsFormat.Money(available, currency), txtAmount);
                return;
            }

            // مرحلة الوزن
            if (!__Weight.TryGetGrams(out decimal weight))
            {
                __ShowError("الرجاء إدخال وزن صحيح أكبر من صفر بثلاث خانات عشرية كحد أقصى", txtWeight);
                return;
            }

            // مرحلة العيار
            if (cmbCarat.SelectedItem is not ComboBoxItem { Tag: int carat })
            {
                __ShowError("الرجاء اختيار العيار", cmbCarat);
                return;
            }

            string notes = (txtNotes.Text ?? string.Empty).Trim();

            // مرحلة التنفيذ
            __SetBusy(true);

            bool ok = await clsUiGuard.RunAsync(
                () => sCashService.TransferToGoldAsync(__PersonId, amount, currency, weight, carat, notes),
                msg => __ShowError(msg), "تحويل نقدية إلى ذهب");

            __SetBusy(false);

            // نجاح التحويل
            if (ok)
            {
                Saved = true;
                sToastService.Success("تم تحويل المبلغ إلى ذهب");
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
        /// الحقل المسبب للخطأ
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

            if (bdError.Visibility != Visibility.Visible) clsFeedback.Reveal(bdError);
            clsFeedback.Shake(dlgSurface);
        }

        /// <summary>
        /// يمسح حالة الخطأ
        /// </summary>
        private void __ClearError()
        {
            clsInputBehaviors.SetHasError(txtAmount, false);
            clsInputBehaviors.SetHasError(txtWeight, false);
            clsInputBehaviors.SetHasError(txtMithqal, false);
            clsInputBehaviors.SetHasError(cmbCurrency, false);
            clsInputBehaviors.SetHasError(cmbCarat, false);
            bdError.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// تغير نص حقل فيمسح الخطأ ويحدث سعر الغرام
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
            __UpdateRate();
        }

        /// <summary>
        /// تغير العيار فيمسح الخطأ
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Input_SelectionChanged(object sender, SelectionChangedEventArgs e)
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
            txtWeight.IsEnabled = !busy;
            txtMithqal.IsEnabled = !busy;
            txtNotes.IsEnabled = !busy;
            cmbCurrency.IsEnabled = !busy;
            cmbCarat.IsEnabled = !busy;
            btnMax.IsEnabled = !busy && __GetAvailable((cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string) > 0;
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
