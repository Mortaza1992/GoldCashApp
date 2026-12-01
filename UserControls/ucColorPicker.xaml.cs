// ============================================================
// الملف منتقي الالوان
// الدور اختيار لون بالسحب على مربع التشبع والسطوع وشريط درجة اللون
// او بكتابة الرمز السداسي مباشرة
// الاحداث
//   يطلق الحدث
//   ColorChanged
//   عند تغيير المستخدم للون فقط
//   اما تغيير اللون من الكود بالدالة
//   SetColor
//   فلا يطلق الحدث حتى لا تحدث حلقة تحديث متبادلة مع لوحة الثيم
// يحتفظ المنتقي بدرجة اللون عند انعدام التشبع او السطوع
// حتى لا تقفز درجة اللون عند المرور بالابيض او الاسود
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GoldCashApp.Core;
using GoldCashApp.Helpers;

namespace GoldCashApp.UserControls
{
    #region =============================( منتقي الالوان )=============================

    /// <summary>
    /// عنصر لاختيار لون بالسحب او بالكتابة
    /// </summary>
    public partial class ucColorPicker : UserControl
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// درجة اللون من صفر الى ثلاثمئة وستين
        /// </summary>
        private double __Hue;

        /// <summary>
        /// التشبع من صفر الى واحد
        /// </summary>
        private double __Saturation = 1;

        /// <summary>
        /// القيمة اي السطوع من صفر الى واحد
        /// </summary>
        private double __Value = 1;

        /// <summary>
        /// صحيح اثناء تحديث الحقل النصي من الكود حتى لا يعامل كادخال من المستخدم
        /// </summary>
        private bool __UpdatingText;

        #endregion

        #region ------------------( الاحداث والخصائص )------------------

        /// <summary>
        /// يحدث عندما يغير المستخدم اللون
        /// </summary>
        public event EventHandler<Color> ColorChanged;

        /// <summary>
        /// اللون الحالي
        /// </summary>
        public Color SelectedColor => clsColorMath.FromHsv(__Hue, __Saturation, __Value);

        #endregion

        #region ------------------( الانشاء )------------------

        /// <summary>
        /// ينشئ المنتقي ويعرض اللون الافتراضي
        /// </summary>
        public ucColorPicker()
        {
            InitializeComponent();
            __Refresh(true);
        }

        #endregion

        #region ------------------( الدوال العامة )------------------

        /// <summary>
        /// يضبط اللون من الكود دون اطلاق الحدث
        /// </summary>
        /// <param name="color">
        /// اللون الجديد
        /// </param>
        public void SetColor(Color color)
        {
            clsColorMath.ToHsv(color, out double h, out double s, out double v);

            // الاحتفاظ بدرجة اللون القديمة عند الرمادي حتى لا تقفز
            if (s > 0.001 && v > 0.001) __Hue = h;

            __Saturation = s;
            __Value = v;
            __Refresh(true);
        }

        #endregion

        #region ------------------( مربع التشبع والسطوع )------------------

        /// <summary>
        /// بدء السحب على مربع التشبع والسطوع
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxSv_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            boxSv.CaptureMouse();
            __UpdateFromSv(e.GetPosition(boxSv));
            e.Handled = true;
        }

        /// <summary>
        /// متابعة السحب على مربع التشبع والسطوع
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxSv_MouseMove(object sender, MouseEventArgs e)
        {
            // لا سحب جار
            if (!boxSv.IsMouseCaptured) return;

            __UpdateFromSv(e.GetPosition(boxSv));
        }

        /// <summary>
        /// انتهاء السحب على مربع التشبع والسطوع
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxSv_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            boxSv.ReleaseMouseCapture();
        }

        /// <summary>
        /// يحسب التشبع والسطوع من موضع الفأرة
        /// </summary>
        /// <param name="position">
        /// موضع الفأرة داخل المربع
        /// </param>
        private void __UpdateFromSv(Point position)
        {
            double width = Math.Max(1, boxSv.ActualWidth - 2);
            double height = Math.Max(1, boxSv.ActualHeight - 2);

            // المحور الافقي هو التشبع والرأسي هو السطوع من الاعلى للاسفل
            __Saturation = Math.Clamp((position.X - 1) / width, 0, 1);
            __Value = 1 - Math.Clamp((position.Y - 1) / height, 0, 1);

            __Refresh(true);
            __Raise();
        }

        #endregion

        #region ------------------( شريط درجة اللون )------------------

        /// <summary>
        /// بدء السحب على شريط درجة اللون
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxHue_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            boxHue.CaptureMouse();
            __UpdateFromHue(e.GetPosition(boxHue));
            e.Handled = true;
        }

        /// <summary>
        /// متابعة السحب على شريط درجة اللون
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxHue_MouseMove(object sender, MouseEventArgs e)
        {
            // لا سحب جار
            if (!boxHue.IsMouseCaptured) return;

            __UpdateFromHue(e.GetPosition(boxHue));
        }

        /// <summary>
        /// انتهاء السحب على شريط درجة اللون
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void BoxHue_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            boxHue.ReleaseMouseCapture();
        }

        /// <summary>
        /// يحسب درجة اللون من موضع الفأرة
        /// </summary>
        /// <param name="position">
        /// موضع الفأرة داخل الشريط
        /// </param>
        private void __UpdateFromHue(Point position)
        {
            double width = Math.Max(1, boxHue.ActualWidth - 2);
            __Hue = Math.Clamp((position.X - 1) / width, 0, 1) * 359.999;

            // لون رمادي تماما لا يظهر فيه تغيير الدرجة فيرفع تشبعه قليلا ليظهر اثر السحب
            if (__Saturation < 0.02) __Saturation = 0.6;
            if (__Value < 0.02) __Value = 0.6;

            __Refresh(true);
            __Raise();
        }

        #endregion

        #region ------------------( الحقل السداسي )------------------

        /// <summary>
        /// عند كتابة رمز لون صالح يطبق فورا
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات التغيير
        /// </param>
        private void TxtHex_TextChanged(object sender, TextChangedEventArgs e)
        {
            // التحديث من الكود لا يعتبر ادخالا
            if (__UpdatingText) return;

            string text = txtHex.Text.Trim();

            // الرمز السداسي يقبل بدون العلامة
            if (!text.StartsWith("#")) text = "#" + text;

            // رمز ناقص او غير صالح يبقى كما هو دون تطبيق
            if (text.Length != 7 || !mThemeSettings.TryParseColor(text, out Color color)) return;

            clsColorMath.ToHsv(color, out double h, out double s, out double v);
            if (s > 0.001 && v > 0.001) __Hue = h;
            __Saturation = s;
            __Value = v;

            __Refresh(false);
            __Raise();
        }

        /// <summary>
        /// عند فقدان التركيز يعاد الحقل الى الرمز الصحيح للون الحالي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TxtHex_LostFocus(object sender, RoutedEventArgs e)
        {
            __Refresh(true);
        }

        /// <summary>
        /// مفتاح الادخال يثبت الرمز المكتوب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات المفتاح
        /// </param>
        private void TxtHex_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // مفتاح الادخال ينقل التركيز فيعاد كتابة الرمز
            if (e.Key == Key.Enter)
            {
                Keyboard.ClearFocus();
                e.Handled = true;
            }
        }

        #endregion

        #region ------------------( تحديث العرض )------------------

        /// <summary>
        /// يحدث كل العناصر المرئية بحسب اللون الحالي
        /// </summary>
        /// <param name="updateText">
        /// صحيح لتحديث الحقل النصي ايضا وخطأ للابقاء على ما كتبه المستخدم
        /// </param>
        private void __Refresh(bool updateText)
        {
            Color color = SelectedColor;

            // خلفية المربع بدرجة اللون الكاملة
            bgHue.Background = new SolidColorBrush(clsColorMath.FromHsv(__Hue, 1, 1));
            swatch.Background = new SolidColorBrush(color);

            // مواضع المقابض
            __PlaceThumbs();

            // تحديث الحقل النصي
            if (updateText)
            {
                __UpdatingText = true;
                txtHex.Text = mThemeSettings.ToHex(color);
                __UpdatingText = false;
            }
        }

        /// <summary>
        /// يضع مقبضي المربع والشريط في مواضعهما
        /// </summary>
        private void __PlaceThumbs()
        {
            double sw = Math.Max(0, boxSv.ActualWidth - 2);
            double sh = Math.Max(0, boxSv.ActualHeight - 2);
            double x = __Saturation * sw;
            double y = (1 - __Value) * sh;

            Canvas.SetLeft(thumbSv, x - thumbSv.Width / 2);
            Canvas.SetTop(thumbSv, y - thumbSv.Height / 2);
            Canvas.SetLeft(thumbSvOuter, x - thumbSvOuter.Width / 2);
            Canvas.SetTop(thumbSvOuter, y - thumbSvOuter.Height / 2);

            double hw = Math.Max(0, boxHue.ActualWidth - 2);
            double hx = __Hue / 359.999 * hw;

            Canvas.SetLeft(thumbHue, hx - thumbHue.Width / 2);
            Canvas.SetLeft(thumbHueOuter, hx - thumbHueOuter.Width / 2);
            thumbHue.Fill = new SolidColorBrush(clsColorMath.FromHsv(__Hue, 1, 1));
        }

        /// <summary>
        /// عند تغير حجم المربعين تعاد المقابض الى مواضعها
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات التغيير
        /// </param>
        private void Box_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            __PlaceThumbs();
        }

        /// <summary>
        /// يطلق حدث تغيير اللون
        /// </summary>
        private void __Raise()
        {
            ColorChanged?.Invoke(this, SelectedColor);
        }

        #endregion
    }

    #endregion
}
