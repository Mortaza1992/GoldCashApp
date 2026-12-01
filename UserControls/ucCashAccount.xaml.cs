// ============================================================
// الملف شاشة الحساب النقدي
// الدور عرض ارصدة النقدية لشخص ومعاملاته مع البحث والتصفية والاجراءات
// الاخطاء المنطقية التي اصلحت عن النسخة القديمة
//   كانت الملخصات تجمع الليرة مع الدولار في رقم واحد بلا معنى
//   فاصبح الرصيد يحسب لكل عملة على حدة وبطاقات الملخص ازيلت من اعلى الجدول
//   لتقليل ثقل الواجهة والابقاء على الجدول فقط
//   كان زر السحب يظهر او يختفي بحسب مجموع كل العملات
//   فاصبح مفعلا اذا وجد رصيد موجب في اي عملة
//   كانت قائمة العملات في الفلتر تبنى مرة واحدة فقط
//   فلا تظهر عملة جديدة بعد اول ايداع بها
//   كانت كل ضغطة مفتاح في البحث تستعلم من قاعدة البيانات
//   فاصبحت البيانات تحمل مرة وتصفى في الذاكرة
//   كانت ازرار التعديل والالغاء تظهر لمعاملات ملغاة او ناتجة عن تحويل
//   فاصبحت تظهر بحسب صلاحية كل معاملة
//   حسابات الاشخاص الملغاة تعرض للقراءة فقط
//   عمود التاريخ يعرض الوقت بالساعات والدقائق مع التاريخ
//   شريط مجاميع اسفل الجدول يعرض مجموع الايداعات ومجموع السحوبات لكل عملة
//   ويتبع البحث والتصفية الحالية ولا يحسب المعاملات الملغاة
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة شاشة الحساب النقدي )=============================

    /// <summary>
    /// يوزر كنترول يعرض الحساب النقدي لشخص
    /// </summary>
    public partial class ucCashAccount : UserControl, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب العودة للصفحة السابقة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// صاحب الحساب
        /// </summary>
        private readonly mPerson __Person;

        /// <summary>
        /// كل معاملات الحساب المحملة
        /// </summary>
        private List<mCashTransaction> __All = new List<mCashTransaction>();

        /// <summary>
        /// ملخص الارصدة لكل عملة
        /// </summary>
        private List<dtoCashSummary> __Summary = new List<dtoCashSummary>();

        /// <summary>
        /// مؤقت يؤخر البحث
        /// </summary>
        private readonly DispatcherTimer __SearchTimer;

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        /// <summary>
        /// صحيح بعد اول تحميل ناجح
        /// </summary>
        private bool __Loaded;

        /// <summary>
        /// صحيح اثناء اعادة بناء قائمة العملات حتى لا تعتبر تغيرا من المستخدم
        /// </summary>
        private bool __Rebuilding;

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ الشاشة
        /// </summary>
        /// <param name="person">
        /// صاحب الحساب
        /// </param>
        public ucCashAccount(mPerson person)
        {
            InitializeComponent();
            __Person = person;

            // الحساب الملغى للقراءة فقط
            bool locked = person.IsDeleted;
            pnlActions.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
            badgeCancelled.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;

            ToolTipService.SetShowOnDisabled(btnWithdraw, true);
            ToolTipService.SetShowOnDisabled(btnToGold, true);

            __SearchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            __SearchTimer.Tick += (_, __) =>
            {
                __SearchTimer.Stop();
                __ApplyFilter();
            };

            // قائمة العملات تبدأ بخيار الكل
            __RebuildCurrencyFilter();

            txtSubtitle.Text = person.FullName;

            // المجاميع تبدأ بقيم صفرية الى ان تحمل البيانات
            barSummary.SetItems(clsSummaryBuilder.ForCash(new List<mCashTransaction>(), false));

            Loaded += async (_, __) =>
            {
                if (!__Loaded) await __LoadAsync();
            };
            Unloaded += (_, __) => __SearchTimer.Stop();
        }

        #endregion

        #region ------------------( تحميل البيانات )------------------

        /// <summary>
        /// يحمل المعاملات والملخص ثم يحدث كل العناصر
        /// </summary>
        /// <returns>
        /// مهمة تكتمل بعد العرض
        /// </returns>
        private async Task __LoadAsync()
        {
            List<mCashTransaction> transactions = null;
            List<dtoCashSummary> summary = null;

            // مرحلة القراءة
            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                transactions = await sCashService.GetByPersonAsync(__Person.PersonId);
                summary = await sCashService.GetSummaryAsync(__Person.PersonId);
            }, msg => sToastService.Error(msg), "تحميل الحساب النقدي");

            txtLoading.Visibility = Visibility.Collapsed;

            // فشل التحميل
            if (!ok)
            {
                __UpdateEmptyState(0, false);
                return;
            }

            // الحساب الملغى تقفل معاملاته فلا يظهر لها تعديل ولا الغاء
            foreach (var t in transactions) t.IsAccountLocked = __Person.IsDeleted;

            __All = transactions;
            __Summary = summary;
            __Loaded = true;

            __RebuildCurrencyFilter();
            __UpdateActions();
            __ApplyFilter(true);
        }

        /// <summary>
        /// يضبط تفعيل ازرار السحب والتحويل بحسب وجود رصيد موجب
        /// </summary>
        private void __UpdateActions()
        {
            bool hasBalance = __Summary.Any(s => s.Remaining > 0);
            string reason = hasBalance ? null : "لا يوجد رصيد متاح";

            btnWithdraw.IsEnabled = hasBalance;
            btnToGold.IsEnabled = hasBalance;
            btnWithdraw.ToolTip = reason;
            btnToGold.ToolTip = reason;
        }

        #endregion

        #region ------------------( التصفية )------------------

        /// <summary>
        /// يعيد بناء قائمة العملات في الفلتر مع حفظ الاختيار الحالي
        /// </summary>
        private void __RebuildCurrencyFilter()
        {
            // العملة المختارة حاليا
            string selected = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;

            __Rebuilding = true;
            cmbCurrency.Items.Clear();
            cmbCurrency.Items.Add(new ComboBoxItem { Content = "كل العملات", Tag = null });

            // عملة لكل رمز موجود في المعاملات
            foreach (string code in __All.Select(t => t.Currency).Distinct().OrderBy(c => c))
                cmbCurrency.Items.Add(new ComboBoxItem { Content = clsFormat.CurrencyName(code), Tag = code });

            // استعادة الاختيار السابق اذا كان ما يزال موجودا
            ComboBoxItem restore = cmbCurrency.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(i => Equals(i.Tag as string, selected));
            cmbCurrency.SelectedItem = restore ?? cmbCurrency.Items[0];
            __Rebuilding = false;
        }

        /// <summary>
        /// يطبق البحث والتصفية على المعاملات المحملة
        /// </summary>
        /// <param name="animate">
        /// صحيح لتحريك دخول الصفوف
        /// </param>
        private void __ApplyFilter(bool animate = false)
        {
            // لم تحمل البيانات بعد
            if (!__Loaded) return;

            string term = txtSearch.Text ?? string.Empty;
            string currency = (cmbCurrency.SelectedItem as ComboBoxItem)?.Tag as string;

            IEnumerable<mCashTransaction> query = __All;

            // تصفية الحالة
            if (cmbState.SelectedIndex == 1) query = query.Where(t => !t.IsCancelled);
            else if (cmbState.SelectedIndex == 2) query = query.Where(t => t.IsCancelled);

            // تصفية نوع العملية
            if (cmbOp.SelectedIndex == 1) query = query.Where(t => t.IsDeposit);
            else if (cmbOp.SelectedIndex == 2) query = query.Where(t => !t.IsDeposit);

            // تصفية العملة
            if (currency != null) query = query.Where(t => t.Currency == currency);

            // تصفية نص الملاحظة
            if (!string.IsNullOrWhiteSpace(term)) query = query.Where(t => clsTextSearch.Contains(t.Notes, term));

            var result = query.ToList();

            if (animate) clsFeedback.PlayRowEntrance(dg);
            dg.ItemsSource = result;

            // مجاميع الصفوف الظاهرة وتحسب الملغاة فقط عند عرضها وحدها
            barSummary.SetItems(clsSummaryBuilder.ForCash(result, cmbState.SelectedIndex == 2));

            // نص العنوان الفرعي
            txtSubtitle.Text = __Person.FullName + "  •  " + __All.Count + " معاملة";

            bool filtered = !string.IsNullOrWhiteSpace(term) || cmbState.SelectedIndex != 0 ||
                            cmbOp.SelectedIndex != 0 || currency != null;
            __UpdateEmptyState(result.Count, filtered);
        }

        /// <summary>
        /// يعرض رسالة الجدول الفارغ
        /// </summary>
        /// <param name="count">
        /// عدد الصفوف الظاهرة
        /// </param>
        /// <param name="filtered">
        /// صحيح اذا كانت هناك تصفية
        /// </param>
        private void __UpdateEmptyState(int count, bool filtered)
        {
            // يوجد صفوف او لم تحمل البيانات بعد
            if (count > 0 || !__Loaded)
            {
                pnlEmpty.Visibility = Visibility.Collapsed;
                return;
            }

            txtEmptyTitle.Text = filtered ? "لا توجد نتائج مطابقة" : "لا توجد معاملات بعد";
            txtEmptyHint.Text = filtered
                ? "جرّب تغيير كلمة البحث أو الفلاتر"
                : (__Person.IsDeleted ? "هذا الحساب ملغي" : "سجل أول إيداع باستخدام زر إيداع");
            pnlEmpty.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// تغير نص البحث
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            __SearchTimer.Stop();
            __SearchTimer.Start();
        }

        /// <summary>
        /// تغير احد الفلاتر
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // تجاهل التغيرات اثناء البناء
            if (!IsLoaded || __Rebuilding) return;

            __ApplyFilter();
        }

        #endregion

        #region ------------------( الازرار العلوية )------------------

        /// <summary>
        /// يفتح نافذة وينتظر حفظها ثم يعيد التحميل
        /// </summary>
        /// <param name="dialog">
        /// النافذة
        /// </param>
        /// <param name="saved">
        /// دالة تقرأ هل تم الحفظ بعد الاغلاق
        /// </param>
        private void __OpenDialog(UserControl dialog, Func<bool> saved)
        {
            clsNavigator.OpenDialog(this, dialog, async () =>
            {
                if (saved()) await __LoadAsync();
            });
        }

        /// <summary>
        /// زر الايداع
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnDeposit_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucCashDialog(__Person.PersonId, enCashOperation.Deposit, __Summary, null);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        /// <summary>
        /// زر السحب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnWithdraw_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucCashDialog(__Person.PersonId, enCashOperation.Withdraw, __Summary, null);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        /// <summary>
        /// زر التحويل الى ذهب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnToGold_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucTransferToGold(__Person.PersonId, __Summary);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        #endregion

        #region ------------------( ازرار الصفوف )------------------

        /// <summary>
        /// يفتح نافذة تعديل معاملة
        /// </summary>
        /// <param name="transaction">
        /// المعاملة
        /// </param>
        private void __EditTransaction(mCashTransaction transaction)
        {
            // المعاملة لا تقبل التعديل
            if (transaction == null || !transaction.CanEdit) return;

            var operation = transaction.IsDeposit ? enCashOperation.Deposit : enCashOperation.Withdraw;
            var dialog = new ucCashDialog(__Person.PersonId, operation, __Summary, transaction);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        /// <summary>
        /// زر تعديل صف
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnEditRow_Click(object sender, RoutedEventArgs e)
        {
            __EditTransaction((sender as FrameworkElement)?.DataContext as mCashTransaction);
        }

        /// <summary>
        /// نقر مزدوج على صف يفتح التعديل
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // تجاهل النقر المزدوج على الازرار
            if (clsVisualHelper.FindAncestor<Button>(e.OriginalSource as DependencyObject) != null) return;

            var row = clsVisualHelper.FindAncestor<DataGridRow>(e.OriginalSource as DependencyObject);
            __EditTransaction(row?.Item as mCashTransaction);
        }

        /// <summary>
        /// زر الغاء معاملة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private async void BtnCancelRow_Click(object sender, RoutedEventArgs e)
        {
            // لا توجد معاملة مرتبطة بالصف
            if ((sender as FrameworkElement)?.DataContext is not mCashTransaction transaction) return;
            if (!transaction.CanCancel) return;

            // نص التاكيد يوضح اثر الالغاء
            string message = "سيتم إلغاء " + transaction.OperationDisplay + " بمبلغ " +
                             clsFormat.Money(transaction.Amount, transaction.Currency) + ".";
            if (transaction.IsTransfer)
                message += " هذه المعاملة جزء من تحويل لذلك سيلغى طرفا التحويل النقدي والذهبي معا.";
            message += " هل تريد المتابعة؟";

            bool confirmed = await clsNavigator.ConfirmAsync(this, "إلغاء المعاملة", message, "إلغاء المعاملة", true);
            if (!confirmed) return;

            // مرحلة التنفيذ
            bool ok = await clsUiGuard.RunAsync(() => sCashService.CancelAsync(transaction.CashTransactionId),
                                                msg => sToastService.Error(msg), "إلغاء معاملة نقدية");

            // نجاح الالغاء فنحدث البيانات
            if (ok)
            {
                sToastService.Success("تم إلغاء المعاملة");
                await __LoadAsync();
            }
        }

        /// <summary>
        /// زر اعادة تفعيل معاملة ملغاة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private async void BtnRestoreRow_Click(object sender, RoutedEventArgs e)
        {
            // لا توجد معاملة مرتبطة بالصف
            if ((sender as FrameworkElement)?.DataContext is not mCashTransaction transaction) return;
            if (!transaction.CanRestore) return;

            // نص التاكيد يوضح اثر اعادة التفعيل
            string message = "ستعاد " + transaction.OperationDisplay + " بمبلغ " +
                             clsFormat.Money(transaction.Amount, transaction.Currency) + " الى الحساب وتحتسب في الرصيد من جديد.";
            if (transaction.IsTransfer)
                message += " هذه المعاملة جزء من تحويل لذلك سيعاد طرفا التحويل النقدي والذهبي معا.";
            message += " هل تريد المتابعة؟";

            bool confirmed = await clsNavigator.ConfirmAsync(this, "إعادة تفعيل المعاملة", message, "إعادة التفعيل", false);
            if (!confirmed) return;

            // مرحلة التنفيذ والاجراء المخزن يرفض اذا كان الرصيد سيصبح سالبا
            bool ok = await clsUiGuard.RunAsync(() => sCashService.RestoreAsync(transaction.CashTransactionId),
                                                msg => sToastService.Error(msg), "إعادة تفعيل معاملة نقدية");

            // نجاح العملية فنحدث البيانات
            if (ok)
            {
                sToastService.Success("تمت إعادة تفعيل المعاملة");
                await __LoadAsync();
            }
        }

        #endregion

        #region ------------------( الاغلاق )------------------

        /// <summary>
        /// زر العودة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            __RequestClose();
        }

        /// <summary>
        /// مفتاح الهروب يعيد للصفحة السابقة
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

                // اذا كان في مربع البحث نص فالهروب يمسحه اولا
                if (ReferenceEquals(Keyboard.FocusedElement, txtSearch) && txtSearch.Text.Length > 0)
                {
                    txtSearch.Clear();
                    return;
                }

                __RequestClose();
            }
        }

        /// <summary>
        /// يطلب العودة مرة واحدة فقط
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
