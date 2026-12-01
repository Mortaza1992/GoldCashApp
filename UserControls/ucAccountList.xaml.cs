// ============================================================
// الملف شاشة قائمة الحسابات
// الدور عرض كل الاشخاص مع البحث والتصفية وفتح التفاصيل والتعديل والالغاء
// التحسينات على النسخة القديمة
//   البيانات تحمل مرة واحدة والبحث والتصفية يتمان في الذاكرة
//   وكانت كل ضغطة مفتاح في البحث تسبب استعلاما كاملا من قاعدة البيانات
//   تأخير قصير قبل البحث حتى لا يعاد بناء الجدول مع كل حرف
//   بحث عربي متسامح مع الهمزات والتاء المربوطة والحركات
//   اخفاء ازرار التعديل والالغاء للحسابات الملغاة
//   نافذة تاكيد مفصلة بدلا من نافذة الرسائل التقليدية
//   حالة فارغة وحالة تحميل واضحتان
//   فتح التفاصيل بالنقر المزدوج على الصف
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
    #region =============================( فئة شاشة الحسابات )=============================

    /// <summary>
    /// يوزر كنترول يعرض قائمة الحسابات
    /// </summary>
    public partial class ucAccountList : UserControl, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب العودة للصفحة السابقة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// كل الحسابات المحملة من قاعدة البيانات
        /// </summary>
        private List<mPerson> __All = new List<mPerson>();

        /// <summary>
        /// مؤقت يؤخر البحث حتى يتوقف المستخدم عن الكتابة
        /// </summary>
        private readonly DispatcherTimer __SearchTimer;

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        /// <summary>
        /// صحيح بعد اول تحميل للبيانات
        /// </summary>
        private bool __Loaded;

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ الشاشة
        /// </summary>
        public ucAccountList()
        {
            InitializeComponent();

            __SearchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            __SearchTimer.Tick += (_, __) =>
            {
                __SearchTimer.Stop();
                __ApplyFilter();
            };

            Loaded += async (_, __) =>
            {
                // التحميل يتم مرة واحدة عند اول ظهور
                if (!__Loaded) await __LoadAsync();
            };

            Unloaded += (_, __) => __SearchTimer.Stop();
        }

        #endregion

        #region ------------------( تحميل البيانات )------------------

        /// <summary>
        /// يحمل كل الحسابات ثم يطبق الفلتر
        /// </summary>
        /// <returns>
        /// مهمة تكتمل بعد عرض القائمة
        /// </returns>
        private async Task __LoadAsync()
        {
            var list = await clsUiGuard.RunAsync(() => sPersonService.GetAllAsync(), null,
                                                 msg => sToastService.Error(msg), "تحميل الحسابات");

            // فشل التحميل فتبقى القائمة السابقة
            if (list == null)
            {
                txtLoading.Visibility = Visibility.Collapsed;
                __ApplyFilter();
                return;
            }

            __All = list;
            __Loaded = true;
            txtLoading.Visibility = Visibility.Collapsed;
            __ApplyFilter();
        }

        /// <summary>
        /// يطبق البحث والتصفية على البيانات المحملة
        /// </summary>
        private void __ApplyFilter()
        {
            string term = txtSearch.Text ?? string.Empty;
            int state = cmbState.SelectedIndex;

            IEnumerable<mPerson> query = __All;

            // تصفية الحالة
            if (state == 1) query = query.Where(p => !p.IsDeleted);
            else if (state == 2) query = query.Where(p => p.IsDeleted);

            // تصفية النص
            if (!string.IsNullOrWhiteSpace(term))
                query = query.Where(p => clsTextSearch.Contains(p.FullName, term));

            var result = query.ToList();
            dgPersons.ItemsSource = result;

            // نص العنوان الفرعي
            int active = __All.Count(p => !p.IsDeleted);
            txtSubtitle.Text = __All.Count == 0
                ? "لا توجد حسابات"
                : __All.Count + " حساب  •  " + active + " فعال";

            // الحالة الفارغة
            __UpdateEmptyState(result.Count, !string.IsNullOrWhiteSpace(term) || state != 0);
        }

        /// <summary>
        /// يعرض او يخفي رسالة القائمة الفارغة
        /// </summary>
        /// <param name="count">
        /// عدد النتائج الظاهرة
        /// </param>
        /// <param name="filtered">
        /// صحيح اذا كانت هناك تصفية مفعلة
        /// </param>
        private void __UpdateEmptyState(int count, bool filtered)
        {
            // هناك نتائج فلا حاجة للرسالة
            if (count > 0 || !__Loaded)
            {
                pnlEmpty.Visibility = Visibility.Collapsed;
                return;
            }

            txtEmptyTitle.Text = filtered ? "لا توجد نتائج مطابقة" : "لا توجد حسابات بعد";
            txtEmptyHint.Text = filtered
                ? "جرّب تغيير كلمة البحث أو الفلتر"
                : "اضغط على إضافة حساب لإنشاء أول حساب";
            pnlEmpty.Visibility = Visibility.Visible;
        }

        #endregion

        #region ------------------( البحث والتصفية )------------------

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
            // اعادة بدء المؤقت مع كل حرف
            __SearchTimer.Stop();
            __SearchTimer.Start();
        }

        /// <summary>
        /// تغير فلتر الحالة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // تجاهل الحدث الذي يحدث اثناء بناء الشاشة
            if (!IsLoaded) return;

            __ApplyFilter();
        }

        #endregion

        #region ------------------( ازرار الصفوف )------------------

        /// <summary>
        /// زر اضافة حساب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            __OpenEditor(null);
        }

        /// <summary>
        /// زر تعديل حساب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is mPerson person) __OpenEditor(person);
        }

        /// <summary>
        /// زر عرض التفاصيل
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnDetails_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is mPerson person) __OpenDetails(person);
        }

        /// <summary>
        /// زر الغاء حساب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private async void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // لا يوجد حساب مرتبط بالصف
            if ((sender as FrameworkElement)?.DataContext is not mPerson person) return;

            // مرحلة التاكيد
            bool confirmed = await clsNavigator.ConfirmAsync(this,
                "إلغاء الحساب",
                "سيتم إلغاء حساب " + person.FullName + " ولن يمكن إضافة معاملات جديدة إليه أو تعديل معاملاته " +
                "ولن تحتسب أرصدته في الصفحة الرئيسية هل تريد المتابعة",
                "إلغاء الحساب", true);

            if (!confirmed) return;

            // مرحلة التنفيذ
            bool ok = await clsUiGuard.RunAsync(() => sPersonService.SoftDeleteAsync(person.PersonId),
                                                msg => sToastService.Error(msg), "إلغاء حساب");

            // نجاح العملية فنحدث القائمة
            if (ok)
            {
                sToastService.Success("تم إلغاء الحساب");
                await __LoadAsync();
            }
        }

        /// <summary>
        /// زر اعادة تفعيل حساب ملغي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private async void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            // لا يوجد حساب مرتبط بالصف
            if ((sender as FrameworkElement)?.DataContext is not mPerson person) return;

            // مرحلة التاكيد
            bool confirmed = await clsNavigator.ConfirmAsync(this,
                "إعادة تفعيل الحساب",
                "سيعاد تفعيل حساب " + person.FullName + " ويمكن بعدها إضافة معاملات جديدة إليه وتعديل معاملاته " +
                "وتحتسب أرصدته من جديد في الصفحة الرئيسية هل تريد المتابعة",
                "إعادة التفعيل", false);

            if (!confirmed) return;

            // مرحلة التنفيذ
            bool ok = await clsUiGuard.RunAsync(() => sPersonService.RestoreAsync(person.PersonId),
                                                msg => sToastService.Error(msg), "إعادة تفعيل حساب");

            // نجاح العملية فنحدث القائمة
            if (ok)
            {
                sToastService.Success("تمت إعادة تفعيل الحساب");
                await __LoadAsync();
            }
        }

        /// <summary>
        /// نقر مزدوج على صف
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

            // الصف الذي تم النقر عليه
            var row = clsVisualHelper.FindAncestor<DataGridRow>(e.OriginalSource as DependencyObject);
            if (row?.Item is mPerson person) __OpenDetails(person);
        }

        #endregion

        #region ------------------( التنقل )------------------

        /// <summary>
        /// يفتح نافذة اضافة او تعديل حساب
        /// </summary>
        /// <param name="person">
        /// الحساب المراد تعديله او فارغ للاضافة
        /// </param>
        private void __OpenEditor(mPerson person)
        {
            var dialog = new ucAddEditPerson(person);

            // اعادة تحميل القائمة بعد الاغلاق اذا تم الحفظ
            clsNavigator.OpenDialog(this, dialog, async () =>
            {
                if (dialog.Saved) await __LoadAsync();
            });
        }

        /// <summary>
        /// يفتح شاشة تفاصيل حساب
        /// </summary>
        /// <param name="person">
        /// الحساب
        /// </param>
        private void __OpenDetails(mPerson person)
        {
            clsNavigator.Open(this, new ucPersonDetails(person), enSlideDirection.FromLeft);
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

                // اذا كان في مربع البحث نص فالهروب يمسحه اولا قبل الخروج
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
