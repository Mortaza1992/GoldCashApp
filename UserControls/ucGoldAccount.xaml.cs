// ============================================================
// الملف شاشة حساب الذهب
// الدور عرض ارصدة الذهب لشخص ومعاملاته مع البحث والتصفية والاجراءات
// الاخطاء المنطقية التي اصلحت عن النسخة القديمة
//   كانت الملخصات تجمع العيارات المختلفة في وزن واحد بلا معنى
//   فاصبح الرصيد يحسب لكل عيار على حدة وبطاقات الملخص ازيلت من اعلى الجدول
//   لتقليل ثقل الواجهة والابقاء على الجدول فقط
//   كان زر البيع يظهر او يختفي بحسب مجموع كل العيارات
//   فاصبح مفعلا اذا وجد رصيد موجب في اي عيار
//   كانت قائمة العيارات في الفلتر تبنى مرة واحدة فقط
//   فلا يظهر عيار جديد بعد اول شراء به
//   كانت كل ضغطة مفتاح في البحث تستعلم من قاعدة البيانات
//   فاصبحت البيانات تحمل مرة وتصفى في الذاكرة
//   كانت ازرار التعديل والالغاء تظهر لمعاملات ملغاة او ناتجة عن تحويل
//   فاصبحت تظهر بحسب صلاحية كل معاملة
//   حسابات الاشخاص الملغاة تعرض للقراءة فقط
//   الاوزان تعرض في الجدول بعمودين احدهما بالمثقال والاخر بالغرام
//   عمود التاريخ يعرض الوقت بالساعات والدقائق مع التاريخ
//   شريط مجاميع اسفل الجدول يعرض المشتريات والمبيعات بالمثقال والغرام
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
    #region =============================( فئة شاشة حساب الذهب )=============================

    /// <summary>
    /// يوزر كنترول يعرض حساب الذهب لشخص
    /// </summary>
    public partial class ucGoldAccount : UserControl, ICloseableView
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
        private List<mGoldTransaction> __All = new List<mGoldTransaction>();

        /// <summary>
        /// ملخص الارصدة لكل عيار
        /// </summary>
        private List<dtoGoldSummary> __Summary = new List<dtoGoldSummary>();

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
        /// صحيح اثناء اعادة بناء قائمة العيارات حتى لا تعتبر تغيرا من المستخدم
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
        public ucGoldAccount(mPerson person)
        {
            InitializeComponent();
            __Person = person;

            // الحساب الملغى للقراءة فقط
            bool locked = person.IsDeleted;
            pnlActions.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
            badgeCancelled.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;

            ToolTipService.SetShowOnDisabled(btnSell, true);
            ToolTipService.SetShowOnDisabled(btnToCash, true);

            __SearchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            __SearchTimer.Tick += (_, __) =>
            {
                __SearchTimer.Stop();
                __ApplyFilter();
            };

            // قائمة العيارات تبدأ بخيار الكل
            __RebuildCaratFilter();

            txtSubtitle.Text = person.FullName;

            // المجاميع تبدأ بقيم صفرية الى ان تحمل البيانات
            barSummary.SetItems(clsSummaryBuilder.ForGold(new List<mGoldTransaction>(), false));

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
            List<mGoldTransaction> transactions = null;
            List<dtoGoldSummary> summary = null;

            // مرحلة القراءة
            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                transactions = await sGoldService.GetByPersonAsync(__Person.PersonId);
                summary = await sGoldService.GetSummaryAsync(__Person.PersonId);
            }, msg => sToastService.Error(msg), "تحميل حساب الذهب");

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

            __RebuildCaratFilter();
            __UpdateActions();
            __ApplyFilter(true);
        }

        /// <summary>
        /// يضبط تفعيل ازرار البيع والتحويل بحسب وجود رصيد موجب
        /// </summary>
        private void __UpdateActions()
        {
            bool hasBalance = __Summary.Any(s => s.Remaining > 0);
            string reason = hasBalance ? null : "لا يوجد رصيد ذهب متاح";

            btnSell.IsEnabled = hasBalance;
            btnToCash.IsEnabled = hasBalance;
            btnSell.ToolTip = reason;
            btnToCash.ToolTip = reason;
        }

        #endregion

        #region ------------------( التصفية )------------------

        /// <summary>
        /// يعيد بناء قائمة العيارات في الفلتر مع حفظ الاختيار الحالي
        /// </summary>
        private void __RebuildCaratFilter()
        {
            // العيار المختار حاليا
            int? selected = (cmbCarat.SelectedItem as ComboBoxItem)?.Tag as int?;

            __Rebuilding = true;
            cmbCarat.Items.Clear();
            cmbCarat.Items.Add(new ComboBoxItem { Content = "كل العيارات", Tag = null });

            // عيار لكل قيمة موجودة في المعاملات
            foreach (int carat in __All.Select(t => t.Carat).Distinct().OrderBy(c => c))
                cmbCarat.Items.Add(new ComboBoxItem { Content = clsFormat.CaratName(carat), Tag = carat });

            // استعادة الاختيار السابق اذا كان ما يزال موجودا
            ComboBoxItem restore = cmbCarat.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(i => Equals(i.Tag as int?, selected));
            cmbCarat.SelectedItem = restore ?? cmbCarat.Items[0];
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
            int? carat = (cmbCarat.SelectedItem as ComboBoxItem)?.Tag as int?;

            IEnumerable<mGoldTransaction> query = __All;

            // تصفية الحالة
            if (cmbState.SelectedIndex == 1) query = query.Where(t => !t.IsCancelled);
            else if (cmbState.SelectedIndex == 2) query = query.Where(t => t.IsCancelled);

            // تصفية نوع العملية
            if (cmbOp.SelectedIndex == 1) query = query.Where(t => t.IsBuy);
            else if (cmbOp.SelectedIndex == 2) query = query.Where(t => !t.IsBuy);

            // تصفية العيار
            if (carat.HasValue) query = query.Where(t => t.Carat == carat.Value);

            // تصفية نص الملاحظة
            if (!string.IsNullOrWhiteSpace(term)) query = query.Where(t => clsTextSearch.Contains(t.Notes, term));

            var result = query.ToList();

            if (animate) clsFeedback.PlayRowEntrance(dg);
            dg.ItemsSource = result;

            // مجاميع الصفوف الظاهرة وتحسب الملغاة فقط عند عرضها وحدها
            barSummary.SetItems(clsSummaryBuilder.ForGold(result, cmbState.SelectedIndex == 2));

            // نص العنوان الفرعي
            txtSubtitle.Text = __Person.FullName + "  •  " + __All.Count + " معاملة";

            bool filtered = !string.IsNullOrWhiteSpace(term) || cmbState.SelectedIndex != 0 ||
                            cmbOp.SelectedIndex != 0 || carat.HasValue;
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
                : (__Person.IsDeleted ? "هذا الحساب ملغي" : "سجل أول عملية شراء باستخدام زر شراء");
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
        /// زر الشراء
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnBuy_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucGoldDialog(__Person.PersonId, enGoldOperation.Buy, __Summary, null);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        /// <summary>
        /// زر البيع
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnSell_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucGoldDialog(__Person.PersonId, enGoldOperation.Sell, __Summary, null);
            __OpenDialog(dialog, () => dialog.Saved);
        }

        /// <summary>
        /// زر التحويل الى نقدية
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnToCash_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ucTransferToCash(__Person.PersonId, __Summary);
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
        private void __EditTransaction(mGoldTransaction transaction)
        {
            // المعاملة لا تقبل التعديل
            if (transaction == null || !transaction.CanEdit) return;

            var operation = transaction.IsBuy ? enGoldOperation.Buy : enGoldOperation.Sell;
            var dialog = new ucGoldDialog(__Person.PersonId, operation, __Summary, transaction);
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
            __EditTransaction((sender as FrameworkElement)?.DataContext as mGoldTransaction);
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
            __EditTransaction(row?.Item as mGoldTransaction);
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
            if ((sender as FrameworkElement)?.DataContext is not mGoldTransaction transaction) return;
            if (!transaction.CanCancel) return;

            // نص التاكيد يوضح اثر الالغاء
            string message = "سيتم إلغاء " + transaction.OperationDisplay + " ذهب " + clsFormat.CaratName(transaction.Carat) +
                             " بوزن " + clsFormat.WeightBoth(transaction.Weight) + ".";
            if (transaction.IsTransfer)
                message += " هذه المعاملة جزء من تحويل لذلك سيلغى طرفا التحويل الذهبي والنقدي معا.";
            message += " هل تريد المتابعة؟";

            bool confirmed = await clsNavigator.ConfirmAsync(this, "إلغاء المعاملة", message, "إلغاء المعاملة", true);
            if (!confirmed) return;

            // مرحلة التنفيذ
            bool ok = await clsUiGuard.RunAsync(() => sGoldService.CancelAsync(transaction.GoldTransactionId),
                                                msg => sToastService.Error(msg), "إلغاء معاملة ذهب");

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
            if ((sender as FrameworkElement)?.DataContext is not mGoldTransaction transaction) return;
            if (!transaction.CanRestore) return;

            // نص التاكيد يوضح اثر اعادة التفعيل
            string message = "ستعاد " + transaction.OperationDisplay + " ذهب " + clsFormat.CaratName(transaction.Carat) +
                             " بوزن " + clsFormat.WeightBoth(transaction.Weight) + " الى الحساب وتحتسب في الرصيد من جديد.";
            if (transaction.IsTransfer)
                message += " هذه المعاملة جزء من تحويل لذلك سيعاد طرفا التحويل الذهبي والنقدي معا.";
            message += " هل تريد المتابعة؟";

            bool confirmed = await clsNavigator.ConfirmAsync(this, "إعادة تفعيل المعاملة", message, "إعادة التفعيل", false);
            if (!confirmed) return;

            // مرحلة التنفيذ والاجراء المخزن يرفض اذا كان الوزن سيصبح سالبا
            bool ok = await clsUiGuard.RunAsync(() => sGoldService.RestoreAsync(transaction.GoldTransactionId),
                                                msg => sToastService.Error(msg), "إعادة تفعيل معاملة ذهب");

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
