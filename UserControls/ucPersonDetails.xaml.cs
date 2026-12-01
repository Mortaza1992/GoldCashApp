// ============================================================
// الملف شاشة تفاصيل الحساب
// الدور نقطة الدخول الى الحساب النقدي وحساب الذهب لشخص واحد
// وقد كانت النسخة القديمة تعرض بطاقتين فارغتين فقط
// فاصبحت كل بطاقة تعرض ملخص الارصدة الحالية قبل فتحها
// ويتحدث الملخص تلقائيا عند العودة من اي من الحسابين
// للحساب الملغى تفتح الشاشتان للعرض فقط
// وارصدة الذهب تعرض بالمثقال والغرام معا في سطر واحد لكل عيار
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة شاشة التفاصيل )=============================

    /// <summary>
    /// يوزر كنترول يعرض ملخص حساب شخص
    /// </summary>
    public partial class ucPersonDetails : UserControl, ICloseableView
    {
        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث عند طلب العودة للصفحة السابقة
        /// </summary>
        public event CloseRequestedHandler CloseRequested;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// الشخص صاحب الحساب
        /// </summary>
        private readonly mPerson __Person;

        /// <summary>
        /// يمنع طلب الاغلاق اكثر من مرة
        /// </summary>
        private bool __IsClosing;

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ الشاشة
        /// </summary>
        /// <param name="person">
        /// الشخص صاحب الحساب
        /// </param>
        public ucPersonDetails(mPerson person)
        {
            InitializeComponent();
            __Person = person;

            txtName.Text = person.FullName;
            txtInitial.Text = person.Initial;
            txtSince.Text = "منذ " + person.CreatedDisplay;
            badgeCancelled.Visibility = person.IsDeleted ? Visibility.Visible : Visibility.Collapsed;

            Loaded += async (_, __) => await __LoadSummaryAsync();
        }

        #endregion

        #region ------------------( الملخص )------------------

        /// <summary>
        /// يحمل ملخص النقدية والذهب ويعرضه في البطاقتين
        /// </summary>
        /// <returns>
        /// مهمة تكتمل بعد العرض
        /// </returns>
        private async Task __LoadSummaryAsync()
        {
            List<dtoCashSummary> cash = null;
            List<dtoGoldSummary> gold = null;

            // مرحلة القراءة من قاعدة البيانات
            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                cash = await sCashService.GetSummaryAsync(__Person.PersonId);
                gold = await sGoldService.GetSummaryAsync(__Person.PersonId);
            }, msg => sToastService.Error(msg), "تحميل ملخص الحساب");

            // فشل التحميل
            if (!ok) return;

            // ملخص النقدية سطر لكل عملة
            var cashLines = cash.Select(c => new dtoStatLine
            {
                Caption = c.CurrencyDisplay,
                Value = clsFormat.Money(c.Remaining, c.Currency)
            }).ToList();

            // الحساب الجديد بلا حركات
            if (cashLines.Count == 0) cashLines.Add(new dtoStatLine { Caption = "لا توجد معاملات بعد", Value = "—" });

            lstCash.ItemsSource = cashLines;

            // ملخص الذهب سطر لكل عيار بالمثقال والغرام معا
            var goldLines = gold.Select(g => new dtoStatLine
            {
                Caption = g.CaratDisplay,
                Value = clsFormat.WeightBoth(g.Remaining)
            }).ToList();

            // الحساب الجديد بلا حركات
            if (goldLines.Count == 0) goldLines.Add(new dtoStatLine { Caption = "لا توجد معاملات بعد", Value = "—" });

            lstGold.ItemsSource = goldLines;
        }

        #endregion

        #region ------------------( فتح الحسابات )------------------

        /// <summary>
        /// يفتح الحساب النقدي ويحدث الملخص بعد العودة
        /// </summary>
        private void __OpenCash()
        {
            clsNavigator.Open(this, new ucCashAccount(__Person), enSlideDirection.FromLeft,
                              async () => await __LoadSummaryAsync());
        }

        /// <summary>
        /// يفتح حساب الذهب ويحدث الملخص بعد العودة
        /// </summary>
        private void __OpenGold()
        {
            clsNavigator.Open(this, new ucGoldAccount(__Person), enSlideDirection.FromLeft,
                              async () => await __LoadSummaryAsync());
        }

        /// <summary>
        /// نقر على بطاقة النقدية
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void CardCash_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            __OpenCash();
        }

        /// <summary>
        /// نقر على بطاقة الذهب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void CardGold_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            __OpenGold();
        }

        /// <summary>
        /// زر فتح الحساب النقدي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnOpenCash_Click(object sender, RoutedEventArgs e)
        {
            // منع وصول النقرة الى البطاقة فتفتح الشاشة مرتين
            e.Handled = true;
            __OpenCash();
        }

        /// <summary>
        /// زر فتح حساب الذهب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnOpenGold_Click(object sender, RoutedEventArgs e)
        {
            // منع وصول النقرة الى البطاقة فتفتح الشاشة مرتين
            e.Handled = true;
            __OpenGold();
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
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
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
