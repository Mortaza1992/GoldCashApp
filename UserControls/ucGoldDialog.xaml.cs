// ============================================================
// الملف نافذة الشراء والبيع للذهب
// الدور نافذة منبثقة واحدة تخدم اربع حالات
//   شراء جديد وبيع جديد وتعديل شراء وتعديل بيع
// الاخطاء المنطقية التي اصلحت عن النسخة القديمة
//   كان الوزن والمبلغ يقرآن بثقافة الجهاز فيقرأ الرقم المكتوب بالنقطة قراءة خاطئة
//   فاصبحا يقرآن بمحلل ثابت
//   كان المتاح للبيع يحسب من مجموع كل العيارات في رقم واحد
//   فاصبح يحسب لكل عيار على حدة
//   كان المتاح للبيع لا يحسب عند التعديل فيمنع تعديل بيع مشروع
//   فاصبح المتاح يشمل وزن البيع القديم المعدل اذا كان العيار نفسه
//   كانت الاخطاء تعرض في نوافذ رسائل مستقلة فاصبحت داخل النافذة
//   لم يكن سعر الغرام ظاهرا فيصعب كشف خطأ في كتابة الارقام
//   فاصبح يعرض سعر الغرام التقريبي اثناء الكتابة
//   اصبح للوزن حقلان احدهما بالغرام والاخر بالمثقال
//   وعند الكتابة في احدهما يملا الاخر تلقائيا والوزن يخزن بالغرام دائما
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
    #region =============================( فئة نافذة الذهب )=============================

    /// <summary>
    /// يوزر كنترول نافذة شراء او بيع او تعديل معاملة ذهب
    /// </summary>
    public partial class ucGoldDialog : UserControl, IDialogView, ICloseableView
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
        private readonly enGoldOperation __Op;

        /// <summary>
        /// ملخص ارصدة الذهب لحساب المتاح
        /// </summary>
        private readonly List<dtoGoldSummary> __Summary;

        /// <summary>
        /// المعاملة الجاري تعديلها او فارغ عند الاضافة
        /// </summary>
        private readonly mGoldTransaction __Editing;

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
        /// ملخص ارصدة الذهب ويستخدم لحساب المتاح عند البيع
        /// </param>
        /// <param name="editing">
        /// المعاملة المراد تعديلها او فارغ للاضافة
        /// </param>
        public ucGoldDialog(int personId, enGoldOperation op, List<dtoGoldSummary> summary, mGoldTransaction editing)
        {
            InitializeComponent();

            __PersonId = personId;
            __Op = op;
            __Summary = summary ?? new List<dtoGoldSummary>();
            __Editing = editing;

            // مساعد الوزن يجب ان ينشأ قبل ملء القيم
            __Weight = new clsWeightPair(txtWeight, txtMithqal);
            __Weight.Changed += (_, __) =>
            {
                __ClearError();
                __UpdateRate();
            };

            __ApplyTexts();
            __FillCarats();
            __FillCurrencies();
            __FillEditingValues();

            Loaded += (_, __) =>
            {
                // لا يوجد رصيد للبيع
                if (__Op == enGoldOperation.Sell && __Editing == null && cmbCarat.Items.Count == 0)
                {
                    btnSave.IsEnabled = false;
                    __ShowError("لا يوجد رصيد ذهب متاح للبيع");
                    return;
                }

                txtWeight.Focus();
                txtWeight.SelectAll();
            };
        }

        #endregion

        #region ------------------( تهيئة الواجهة )------------------

        /// <summary>
        /// يضبط العناوين والالوان بحسب الحالة
        /// </summary>
        private void __ApplyTexts()
        {
            bool buy = __Op == enGoldOperation.Buy;

            // العنوان بحسب الاضافة او التعديل
            txtHeader.Text = __Editing != null
                ? (buy ? "تعديل شراء ذهب" : "تعديل بيع ذهب")
                : (buy ? "شراء ذهب" : "بيع ذهب");

            txtSub.Text = buy ? "إضافة وزن إلى حساب الذهب" : "خصم وزن من حساب الذهب";
            lblAmount.Text = buy ? "المبلغ المدفوع" : "المبلغ المقبوض";

            // لون الايقونة ورمزها
            if (buy)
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
        /// يملا قائمة الاعيرة
        /// </summary>
        private void __FillCarats()
        {
            cmbCarat.Items.Clear();

            // في البيع الجديد تعرض الاعيرة التي لها رصيد فقط
            IEnumerable<int> carats = clsFormat.SupportedCarats;
            if (__Op == enGoldOperation.Sell && __Editing == null)
                carats = __Summary.Where(x => x.Remaining > 0).Select(x => x.Carat).OrderBy(c => c);

            ComboBoxItem preferred = null;
            foreach (int carat in carats)
            {
                var item = new ComboBoxItem { Content = clsFormat.CaratName(carat), Tag = carat };
                cmbCarat.Items.Add(item);

                // العيار الافتراضي اذا كان موجودا
                if (carat == clsFormat.DefaultCarat) preferred = item;
            }

            if (cmbCarat.Items.Count > 0)
                cmbCarat.SelectedItem = preferred ?? cmbCarat.Items[0];
        }

        /// <summary>
        /// يملا قائمة العملات
        /// </summary>
        private void __FillCurrencies()
        {
            cmbCurrency.Items.Clear();

            foreach (enCurrency c in Enum.GetValues(typeof(enCurrency)))
            {
                string code = clsFormat.CurrencyCode(c);
                cmbCurrency.Items.Add(new ComboBoxItem { Content = clsFormat.CurrencyName(code), Tag = code });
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

            __Weight.SetGrams(__Editing.Weight);
            txtAmount.Text = clsFormat.AmountInput(__Editing.CostAmount);
            txtNotes.Text = __Editing.Notes;

            // اختيار عيار المعاملة
            foreach (ComboBoxItem item in cmbCarat.Items)
            {
                if (item.Tag is int carat && carat == __Editing.Carat)
                {
                    cmbCarat.SelectedItem = item;
                    break;
                }
            }

            // اختيار عملة المعاملة
            foreach (ComboBoxItem item in cmbCurrency.Items)
            {
                if ((item.Tag as string) == __Editing.CostCurrency)
                {
                    cmbCurrency.SelectedItem = item;
                    break;
                }
            }
        }

        #endregion

        #region ------------------( المتاح للبيع )------------------

        /// <summary>
        /// يحسب الوزن المتاح للبيع في عيار معين
        /// </summary>
        /// <param name="carat">
        /// العيار
        /// </param>
        /// <returns>
        /// المتاح للبيع
        /// </returns>
        private decimal __GetAvailable(int carat)
        {
            decimal remaining = __Summary.FirstOrDefault(s => s.Carat == carat)?.Remaining ?? 0m;

            // عند تعديل بيع فعال بنفس العيار فوزنه القديم يعود للمتاح لانه سيستبدل
            if (__Editing != null && !__Editing.IsBuy && !__Editing.IsCancelled && __Editing.Carat == carat)
                remaining += __Editing.Weight;

            return remaining;
        }

        /// <summary>
        /// يقرأ العيار المختار حاليا
        /// </summary>
        /// <returns>
        /// العيار او فارغ اذا لم يختر شيء
        /// </returns>
        private int? __GetSelectedCarat()
        {
            return (cmbCarat.SelectedItem as ComboBoxItem)?.Tag as int?;
        }

        /// <summary>
        /// يحدث سطر المتاح عند تغير العيار
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Carat_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            __ClearError();

            // تحديث سطر المتاح وهو لا يظهر الا في البيع
            __RefreshAvailable();
        }

        /// <summary>
        /// يعرض الوزن المتاح للبيع في العيار المختار بوحدة العرض الحالية
        /// </summary>
        private void __RefreshAvailable()
        {
            // لا يظهر المتاح الا في البيع
            if (__Op != enGoldOperation.Sell)
            {
                pnlAvailable.Visibility = Visibility.Collapsed;
                return;
            }

            int? carat = __GetSelectedCarat();
            if (!carat.HasValue)
            {
                pnlAvailable.Visibility = Visibility.Collapsed;
                return;
            }

            decimal available = __GetAvailable(carat.Value);
            txtAvailable.Text = "المتاح للبيع  " + clsFormat.WeightBoth(available);
            btnMax.IsEnabled = available > 0;
            pnlAvailable.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// زر الحد الاقصى يملا الوزن بكل المتاح
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnMax_Click(object sender, RoutedEventArgs e)
        {
            int? carat = __GetSelectedCarat();
            if (!carat.HasValue) return;

            decimal available = __GetAvailable(carat.Value);

            // لا يوجد متاح
            if (available <= 0) return;

            __Weight.SetGrams(available);
            txtWeight.Focus();
            txtWeight.CaretIndex = txtWeight.Text.Length;
        }

        #endregion

        #region ------------------( سعر الوحدة )------------------

        /// <summary>
        /// يحسب ويعرض سعر الوحدة التقريبي غرام او مثقال اذا كان المبلغ والوزن صالحين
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

        /// <summary>
        /// تغير العملة فيمسح الخطأ ويحدث سعر الغرام
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Currency_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            __ClearError();
            __UpdateRate();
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

            // مرحلة قراءة الوزن بمحلل ثابت
            if (!__Weight.TryGetGrams(out decimal weight))
            {
                __ShowError("الرجاء إدخال وزن صحيح أكبر من صفر بثلاث خانات عشرية كحد أقصى", txtWeight);
                return;
            }

            // مرحلة قراءة العيار
            int? caratValue = __GetSelectedCarat();
            if (!caratValue.HasValue)
            {
                __ShowError("الرجاء اختيار العيار", cmbCarat);
                return;
            }
            int carat = caratValue.Value;

            // مرحلة التحقق من المتاح قبل الذهاب الى قاعدة البيانات
            if (__Op == enGoldOperation.Sell)
            {
                decimal available = __GetAvailable(carat);
                if (weight > available)
                {
                    __ShowError("الوزن يتجاوز المتاح للبيع " + clsFormat.WeightBoth(available), txtWeight);
                    return;
                }
            }

            // مرحلة قراءة المبلغ
            if (!clsNumberParser.TryParseAmount(txtAmount.Text, out decimal amount))
            {
                __ShowError("الرجاء إدخال مبلغ صحيح أكبر من صفر بخانتين عشريتين كحد أقصى", txtAmount);
                return;
            }

            // مرحلة قراءة العملة
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;
            if (currency == null)
            {
                __ShowError("الرجاء اختيار العملة", cmbCurrency);
                return;
            }

            string notes = (txtNotes.Text ?? string.Empty).Trim();
            string opType = __Op == enGoldOperation.Buy ? "Buy" : "Sell";

            // مرحلة الحفظ
            __SetBusy(true);

            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                if (__Editing != null)
                    await sGoldService.UpdateAsync(__Editing.GoldTransactionId, weight, carat, amount, currency, opType, notes);
                else
                    await sGoldService.InsertAsync(__PersonId, weight, carat, amount, currency, opType, notes);
            }, msg => __ShowError(msg), "حفظ معاملة ذهب");

            __SetBusy(false);

            // نجاح الحفظ
            if (ok)
            {
                Saved = true;
                sToastService.Success(__Editing != null ? "تم حفظ التعديل"
                                      : (__Op == enGoldOperation.Buy ? "تم تسجيل الشراء" : "تم تسجيل البيع"));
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
            clsInputBehaviors.SetHasError(txtWeight, false);
            clsInputBehaviors.SetHasError(txtMithqal, false);
            clsInputBehaviors.SetHasError(txtAmount, false);
            clsInputBehaviors.SetHasError(cmbCarat, false);
            clsInputBehaviors.SetHasError(cmbCurrency, false);
            bdError.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// يمسح الخطأ عند بدء الكتابة ويحدث سعر الغرام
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
        /// يعطل الحقول اثناء الحفظ
        /// </summary>
        /// <param name="busy">
        /// صحيح عند بدء الحفظ
        /// </param>
        private void __SetBusy(bool busy)
        {
            __IsBusy = busy;
            btnSave.IsEnabled = !busy;
            txtWeight.IsEnabled = !busy;
            txtMithqal.IsEnabled = !busy;
            txtAmount.IsEnabled = !busy;
            cmbCarat.IsEnabled = !busy;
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
