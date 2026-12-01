// ============================================================
// الملف شريط المجاميع
// الدور شريط يوضع اسفل كل جدول بيانات ويعرض مجاميع الصفوف الظاهرة
// مثل مجموع الايداعات والسحوبات او مجموع المشتريات والمبيعات
// كل خانة فيها عنوان صغير وقيمة بارزة ملونة
// وقيمة الخانة قد تكون عدة اسطر مثل مجموع بكل عملة
// او مثقال وغرام فيتسع الشريط لها تلقائيا ولا يقطع اي نص
// ويبنى الشريط برمجيا من قائمة خانات ليخدم الجدولين معا
// ============================================================
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using GoldCashApp.Core;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة شريط المجاميع )=============================

    /// <summary>
    /// يوزر كنترول يعرض مجاميع جدول
    /// </summary>
    public partial class ucSummaryBar : UserControl
    {
        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ الشريط فارغا
        /// </summary>
        public ucSummaryBar()
        {
            InitializeComponent();
        }

        #endregion

        #region ------------------( العرض )------------------

        /// <summary>
        /// يضع خانات الشريط ويستبدل ما كان معروضا
        /// </summary>
        /// <param name="items">
        /// الخانات بالترتيب من اليمين الى اليسار
        /// </param>
        public void SetItems(IReadOnlyList<mSummaryItem> items)
        {
            pnlItems.Children.Clear();

            // لا توجد خانات فيخفى الشريط كله
            if (items == null || items.Count == 0)
            {
                Visibility = Visibility.Collapsed;
                return;
            }

            Visibility = Visibility.Visible;

            // مرحلة بناء خانة لكل عنصر
            for (int i = 0; i < items.Count; i++)
            {
                bool last = i == items.Count - 1;
                pnlItems.Children.Add(__BuildCell(items[i], last));
            }
        }

        /// <summary>
        /// يبني خانة واحدة
        /// </summary>
        /// <param name="item">
        /// بيانات الخانة
        /// </param>
        /// <param name="last">
        /// صحيح اذا كانت اخر خانة فلا يرسم لها فاصل
        /// </param>
        /// <returns>
        /// عنصر الخانة
        /// </returns>
        private UIElement __BuildCell(mSummaryItem item, bool last)
        {
            // العنوان الصغير
            var caption = new TextBlock
            {
                Text = item.Caption,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
            caption.SetResourceReference(TextBlock.ForegroundProperty, "BrForegroundSoft");

            // القيمة البارزة وقد تحتوي عدة اسطر
            var value = new TextBlock
            {
                Text = item.Value,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                LineHeight = 22,
                Margin = new Thickness(0, 4, 0, 0)
            };
            value.SetResourceReference(TextBlock.FontFamilyProperty, "FontNumbers");
            value.SetResourceReference(TextBlock.ForegroundProperty, __ColorKey(item.Kind));

            var stack = new StackPanel();
            stack.Children.Add(caption);
            stack.Children.Add(value);

            // الفاصل بين الخانات ويرسم على حافة الخانة المقابلة للخانة التالية
            // والاتجاه من اليمين الى اليسار تنعكس فيه الحواف فتستخدم الحافة اليمنى في الترميز
            var cell = new Border
            {
                Padding = new Thickness(16, 0, 16, 0),
                BorderThickness = new Thickness(0, 0, last ? 0 : 1, 0),
                Child = stack
            };
            cell.SetResourceReference(Border.BorderBrushProperty, "BrDivider");

            return cell;
        }

        /// <summary>
        /// يحدد مفتاح لون القيمة بحسب نوع الخانة
        /// </summary>
        /// <param name="kind">
        /// نوع الخانة
        /// </param>
        /// <returns>
        /// مفتاح الفرشاة في الثيم
        /// </returns>
        private static string __ColorKey(enStatKind kind)
        {
            switch (kind)
            {
                case enStatKind.Success: return "BrSuccessSolid";
                case enStatKind.Danger: return "BrDangerSolid";
                case enStatKind.Gold: return "BrGoldSolid";
                default: return "BrForeground";
            }
        }

        #endregion
    }

    #endregion
}
