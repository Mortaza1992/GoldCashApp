// ============================================================
// الملف لوحة تخصيص الثيم
// الدور واجهة المستخدم للتحكم بمظهر البرنامج بشكل لحظي
//   تبويب اللون
//     وضع فاتح او داكن ومنتقي لون الثيم واشرطة السطوع والحرارة والتباين
//   تبويب التدرج
//     مفتاح تفعيل ودائرة اتجاه ولون بداية ولون نهاية
//   تبويب الظل والتوهج
//     ازرار اختيار دائرية لنوع التاثير ثم اعدادات كل تاثير
//     الاتجاه والعمق والشفافية واللون ونسبة الحجم
//   تبويب الحجم
//     نسبة تكبير او تصغير كل عناصر الواجهة
// كل تغيير يرسل الى محرك الثيم فيطبقه فورا
// اللوحة توضع داخل حاوية رسم
// Canvas
// وتسحب بشريطها العلوي ويبقى جزء منها ظاهرا دائما
// وتبقى الاحداث الناتجة عن ضبط القيم من الكود معطلة بعلم التحميل
// حتى لا تتحول قراءة الاعدادات الى كتابة لها
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GoldCashApp.Core;
using GoldCashApp.Services;

namespace GoldCashApp.UserControls
{
    #region =============================( لوحة تخصيص الثيم )=============================

    /// <summary>
    /// لوحة عائمة قابلة للسحب للتحكم بالثيم
    /// </summary>
    public partial class ucThemePanel : UserControl
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اقل عرض يبقى ظاهرا من اللوحة داخل حاوية الرسم
        /// </summary>
        private const double __MinVisible = 90;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// صحيح اثناء ضبط العناصر من الاعدادات فلا تعتبر تغييرات من المستخدم
        /// وهو صحيح من البداية حتى اكتمال البناء
        /// </summary>
        private bool __Loading = true;

        /// <summary>
        /// صحيح اثناء سحب اللوحة
        /// </summary>
        private bool __Dragging;

        /// <summary>
        /// موضع الامساك داخل اللوحة بالنسبة لزاويتها
        /// </summary>
        private Point __Grab;

        #endregion

        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يطلب اغلاق اللوحة
        /// </summary>
        public event EventHandler CloseRequested;

        /// <summary>
        /// يطلب تبديل الوضع الفاتح والداكن لان النافذة الرئيسية هي التي تملك طبقة التبديل الناعم
        /// </summary>
        public event EventHandler DarkToggleRequested;

        #endregion

        #region ------------------( الانشاء )------------------

        /// <summary>
        /// ينشئ اللوحة ويقرأ الاعدادات الحالية
        /// </summary>
        public ucThemePanel()
        {
            InitializeComponent();

            Loaded += (_, __) =>
            {
                clsThemeManager.ThemeChanged -= __OnThemeChanged;
                clsThemeManager.ThemeChanged += __OnThemeChanged;
                __LoadFromSettings();
            };

            Unloaded += (_, __) => clsThemeManager.ThemeChanged -= __OnThemeChanged;
        }

        #endregion

        #region ------------------( الدوال العامة )------------------

        /// <summary>
        /// يحدد اقصى ارتفاع للوحة حتى لا تتجاوز النافذة
        /// وما زاد عنه يظهر بشريط تمرير داخلي
        /// </summary>
        /// <param name="available">
        /// الارتفاع المتاح
        /// </param>
        public void SetAvailableHeight(double available)
        {
            MaxHeight = Math.Max(260, available);
        }

        /// <summary>
        /// يعيد اللوحة الى داخل حاوية الرسم اذا خرجت منها بعد تصغير النافذة
        /// </summary>
        public void ClampToCanvas()
        {
            double left = Canvas.GetLeft(this);
            double top = Canvas.GetTop(this);
            __Place(double.IsNaN(left) ? 0 : left, double.IsNaN(top) ? 0 : top);
        }

        /// <summary>
        /// يعيد قراءة كل الاعدادات وعرضها في العناصر
        /// </summary>
        public void Reload()
        {
            __LoadFromSettings();
        }

        #endregion

        #region ------------------( قراءة الاعدادات )------------------

        /// <summary>
        /// يضبط كل العناصر من الاعدادات الحالية دون اطلاق تغييرات
        /// </summary>
        private void __LoadFromSettings()
        {
            __Loading = true;

            mThemeSettings s = clsThemeEngine.Settings;

            // مرحلة تبويب اللون
            tglDark.IsChecked = clsThemeManager.IsDark;
            pickMain.SetColor(s.UseCustomAccent ? mThemeSettings.ParseColor(s.AccentColor) : clsThemeEngine.StockAccentColor);
            sldBrightness.Value = s.Brightness;
            sldTemperature.Value = s.Temperature;
            sldContrast.Value = s.Contrast;

            // مرحلة تبويب التدرج
            tglGradient.IsChecked = s.GradientEnabled;
            dialGradient.Angle = s.GradientAngle;
            __LoadGradientColors();

            // مرحلة تبويب الظل والتوهج
            rdoNone.IsChecked = s.Effect == enEffectMode.None;
            rdoGlow.IsChecked = s.Effect == enEffectMode.Glow;
            rdoShadow.IsChecked = s.Effect == enEffectMode.Shadow;
            rdoBoth.IsChecked = s.Effect == enEffectMode.Both;

            dialShadow.Angle = s.ShadowAngle;
            sldShadowDepth.Value = s.ShadowDepth;
            sldShadowOpacity.Value = s.ShadowOpacity;
            tglShadowAuto.IsChecked = s.ShadowColorAuto;
            pickShadow.SetColor(mThemeSettings.ParseColor(s.ShadowColor));

            dialGlow.Angle = s.GlowAngle;
            sldGlowDepth.Value = s.GlowDepth;
            sldGlowOpacity.Value = s.GlowOpacity;
            tglGlowAuto.IsChecked = s.GlowColorAuto;
            pickGlow.SetColor(mThemeSettings.ParseColor(s.GlowColor));

            sldEffectSize.Value = s.EffectSize;

            // مرحلة تبويب الحجم
            sldUiScale.Value = s.UiScale;

            __UpdateLabels();
            __UpdateVisibility();

            __Loading = false;
        }

        /// <summary>
        /// يحدث مربعي لوني البداية والنهاية ومنتقي التدرج
        /// </summary>
        private void __LoadGradientColors()
        {
            mThemeSettings s = clsThemeEngine.Settings;
            Color start = mThemeSettings.ParseColor(s.GradientStart);
            Color end = mThemeSettings.ParseColor(s.GradientEnd);

            swatchStart.Background = new SolidColorBrush(start);
            swatchEnd.Background = new SolidColorBrush(end);

            // المنتقي يعرض اللون الذي يحرره المستخدم الان
            pickGradient.SetColor(chipEnd.IsChecked == true ? end : start);
        }

        /// <summary>
        /// يحدث نصوص القيم بجانب الاشرطة
        /// </summary>
        private void __UpdateLabels()
        {
            valBrightness.Text = __Signed(sldBrightness.Value);
            valTemperature.Text = __Signed(sldTemperature.Value);
            valContrast.Text = __Signed(sldContrast.Value);
            valShadowDepth.Text = Math.Round(sldShadowDepth.Value).ToString("0");
            valShadowOpacity.Text = Math.Round(sldShadowOpacity.Value).ToString("0") + "%";
            valGlowDepth.Text = Math.Round(sldGlowDepth.Value).ToString("0");
            valGlowOpacity.Text = Math.Round(sldGlowOpacity.Value).ToString("0") + "%";
            valEffectSize.Text = Math.Round(sldEffectSize.Value).ToString("0") + "%";
            valUiScale.Text = Math.Round(sldUiScale.Value).ToString("0") + "%";
        }

        /// <summary>
        /// يحول رقما الى نص بعلامة موجبة او سالبة
        /// </summary>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <returns>
        /// النص
        /// </returns>
        private static string __Signed(double value)
        {
            int number = (int)Math.Round(value);
            return number > 0 ? "+" + number : number.ToString();
        }

        /// <summary>
        /// يظهر ويخفي المجموعات بحسب الاعدادات
        /// المجموعة تظهر فقط عند تفعيل ما تتحكم به
        /// </summary>
        private void __UpdateVisibility()
        {
            mThemeSettings s = clsThemeEngine.Settings;

            pnlGradient.Visibility = s.GradientEnabled ? Visibility.Visible : Visibility.Collapsed;

            bool shadow = s.Effect == enEffectMode.Shadow || s.Effect == enEffectMode.Both;
            bool glow = s.Effect == enEffectMode.Glow || s.Effect == enEffectMode.Both;

            pnlShadow.Visibility = shadow ? Visibility.Visible : Visibility.Collapsed;
            pnlGlow.Visibility = glow ? Visibility.Visible : Visibility.Collapsed;
            pnlEffectSize.Visibility = shadow || glow ? Visibility.Visible : Visibility.Collapsed;

            // منتقي اللون اليدوي يظهر عند ايقاف اللون التلقائي
            pickShadow.Visibility = s.ShadowColorAuto ? Visibility.Collapsed : Visibility.Visible;
            pickGlow.Visibility = s.GlowColorAuto ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// عند تبديل الوضع الفاتح والداكن يتبعه مفتاح الوضع الداكن
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnThemeChanged(object sender, EventArgs e)
        {
            tglDark.IsChecked = clsThemeManager.IsDark;
        }

        #endregion

        #region ------------------( الشريط العلوي والتبويبات )------------------

        /// <summary>
        /// بدء سحب اللوحة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // السحب يحتاج حاوية رسم
            if (!(Parent is Canvas canvas)) return;

            double left = Canvas.GetLeft(this);
            double top = Canvas.GetTop(this);
            Point pointer = e.GetPosition(canvas);

            __Grab = new Point(pointer.X - (double.IsNaN(left) ? 0 : left), pointer.Y - (double.IsNaN(top) ? 0 : top));
            __Dragging = true;
            dragHeader.CaptureMouse();
            e.Handled = true;
        }

        /// <summary>
        /// متابعة سحب اللوحة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Header_MouseMove(object sender, MouseEventArgs e)
        {
            // لا سحب جار
            if (!__Dragging || !(Parent is Canvas canvas)) return;

            Point pointer = e.GetPosition(canvas);
            __Place(pointer.X - __Grab.X, pointer.Y - __Grab.Y);
        }

        /// <summary>
        /// انتهاء سحب اللوحة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Header_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            __Dragging = false;
            dragHeader.ReleaseMouseCapture();
        }

        /// <summary>
        /// يضع اللوحة في موضع مع ابقاء جزء منها ظاهرا داخل الحاوية
        /// </summary>
        /// <param name="left">
        /// الموضع الافقي المطلوب
        /// </param>
        /// <param name="top">
        /// الموضع الرأسي المطلوب
        /// </param>
        private void __Place(double left, double top)
        {
            // لا حاوية
            if (!(Parent is Canvas canvas)) return;

            double width = ActualWidth > 0 ? ActualWidth : Width;
            double maxLeft = Math.Max(__MinVisible - width, canvas.ActualWidth - __MinVisible);
            double maxTop = Math.Max(0, canvas.ActualHeight - 56);

            Canvas.SetLeft(this, Math.Clamp(left, __MinVisible - width, maxLeft));
            Canvas.SetTop(this, Math.Clamp(top, 0, maxTop));
        }

        /// <summary>
        /// تبديل التبويب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            // العناصر لم تبن بعد
            if (tabScale == null) return;

            int index = int.Parse((string)((RadioButton)sender).Tag);

            tabColor.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            tabGradient.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            tabEffects.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
            tabScale.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
            scrollContent.ScrollToTop();
        }

        /// <summary>
        /// استعادة كل اعدادات الثيم
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnResetAll_Click(object sender, RoutedEventArgs e)
        {
            clsThemeEngine.ResetAll();
            __LoadFromSettings();
        }

        /// <summary>
        /// اغلاق اللوحة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region ------------------( تبويب اللون )------------------

        /// <summary>
        /// طلب تبديل الوضع الداكن
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TglDark_Click(object sender, RoutedEventArgs e)
        {
            DarkToggleRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// تغيير لون الثيم من المنتقي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="color">
        /// اللون الجديد
        /// </param>
        private void PickMain_ColorChanged(object sender, Color color)
        {
            clsThemeEngine.SetMainColor(color);

            // اختيار لون جديد يشتق لوني البداية والنهاية فيحدثان في تبويب التدرج
            __LoadGradientColors();
        }

        /// <summary>
        /// استعادة لون الثيم الاصلي مع اصفار التعديلات
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnResetColor_Click(object sender, RoutedEventArgs e)
        {
            clsThemeEngine.Update(s =>
            {
                s.UseCustomAccent = false;
                s.AccentColor = mThemeSettings.DefaultAccent;
                s.GradientStart = mThemeSettings.DefaultGradientStart;
                s.GradientEnd = mThemeSettings.DefaultGradientEnd;
                s.Brightness = 0;
                s.Temperature = 0;
                s.Contrast = 0;
            });

            __LoadFromSettings();
        }

        #endregion

        #region ------------------( تبويب التدرج )------------------

        /// <summary>
        /// تفعيل او ايقاف التدرج
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TglGradient_Click(object sender, RoutedEventArgs e)
        {
            bool enabled = tglGradient.IsChecked == true;
            clsThemeEngine.Update(s => s.GradientEnabled = enabled);
            __UpdateVisibility();
        }

        /// <summary>
        /// تغيير اتجاه التدرج
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="angle">
        /// الزاوية الجديدة
        /// </param>
        private void DialGradient_AngleChanged(object sender, double angle)
        {
            clsThemeEngine.Update(s => s.GradientAngle = angle);
        }

        /// <summary>
        /// تبديل اللون الذي يحرره المنتقي بين البداية والنهاية
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void GradientTarget_Checked(object sender, RoutedEventArgs e)
        {
            // العناصر لم تبن بعد او التحميل جار
            if (__Loading || pickGradient == null) return;

            __LoadGradientColors();
        }

        /// <summary>
        /// تغيير لون بداية التدرج او نهايته من المنتقي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="color">
        /// اللون الجديد
        /// </param>
        private void PickGradient_ColorChanged(object sender, Color color)
        {
            string hex = mThemeSettings.ToHex(color);
            bool editingEnd = chipEnd.IsChecked == true;

            clsThemeEngine.Update(s =>
            {
                if (editingEnd) s.GradientEnd = hex; else s.GradientStart = hex;
            });

            // تحديث المربع الصغير فقط دون اعادة ضبط المنتقي وهو قيد السحب
            (editingEnd ? swatchEnd : swatchStart).Background = new SolidColorBrush(color);
        }

        #endregion

        #region ------------------( تبويب الظل والتوهج )------------------

        /// <summary>
        /// اختيار نوع التاثير
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Effect_Checked(object sender, RoutedEventArgs e)
        {
            // التحميل جار او العناصر لم تبن بعد
            if (__Loading) return;

            var mode = (enEffectMode)int.Parse((string)((RadioButton)sender).Tag);
            clsThemeEngine.Update(s => s.Effect = mode);
            __UpdateVisibility();
        }

        /// <summary>
        /// تغيير اتجاه الظل
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        private void DialShadow_AngleChanged(object sender, double angle)
        {
            clsThemeEngine.Update(s => s.ShadowAngle = angle);
        }

        /// <summary>
        /// تغيير اتجاه التوهج
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        private void DialGlow_AngleChanged(object sender, double angle)
        {
            clsThemeEngine.Update(s => s.GlowAngle = angle);
        }

        /// <summary>
        /// تفعيل او ايقاف اللون التلقائي للظل
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TglShadowAuto_Click(object sender, RoutedEventArgs e)
        {
            bool auto = tglShadowAuto.IsChecked == true;
            clsThemeEngine.Update(s => s.ShadowColorAuto = auto);
            __UpdateVisibility();
        }

        /// <summary>
        /// تفعيل او ايقاف اللون التلقائي للتوهج
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void TglGlowAuto_Click(object sender, RoutedEventArgs e)
        {
            bool auto = tglGlowAuto.IsChecked == true;
            clsThemeEngine.Update(s => s.GlowColorAuto = auto);
            __UpdateVisibility();
        }

        /// <summary>
        /// اختيار لون الظل اليدوي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="color">
        /// اللون
        /// </param>
        private void PickShadow_ColorChanged(object sender, Color color)
        {
            string hex = mThemeSettings.ToHex(color);
            clsThemeEngine.Update(s => s.ShadowColor = hex);
        }

        /// <summary>
        /// اختيار لون التوهج اليدوي
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="color">
        /// اللون
        /// </param>
        private void PickGlow_ColorChanged(object sender, Color color)
        {
            string hex = mThemeSettings.ToHex(color);
            clsThemeEngine.Update(s => s.GlowColor = hex);
        }

        #endregion

        #region ------------------( الاشرطة وتبويب الحجم )------------------

        /// <summary>
        /// تغيير قيمة اي شريط وارسالها لمحرك الثيم
        /// </summary>
        /// <param name="sender">
        /// الشريط
        /// </param>
        /// <param name="e">
        /// بيانات التغيير
        /// </param>
        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // التحميل جار او العناصر لم تبن بعد
            if (__Loading) return;

            var slider = (Slider)sender;
            double value = Math.Round(slider.Value);

            // اختيار الاعداد الذي يخص هذا الشريط
            switch (slider.Name)
            {
                case nameof(sldBrightness): clsThemeEngine.Update(s => s.Brightness = (int)value); break;
                case nameof(sldTemperature): clsThemeEngine.Update(s => s.Temperature = (int)value); break;
                case nameof(sldContrast): clsThemeEngine.Update(s => s.Contrast = (int)value); break;
                case nameof(sldShadowDepth): clsThemeEngine.Update(s => s.ShadowDepth = value); break;
                case nameof(sldShadowOpacity): clsThemeEngine.Update(s => s.ShadowOpacity = value); break;
                case nameof(sldGlowDepth): clsThemeEngine.Update(s => s.GlowDepth = value); break;
                case nameof(sldGlowOpacity): clsThemeEngine.Update(s => s.GlowOpacity = value); break;
                case nameof(sldEffectSize): clsThemeEngine.Update(s => s.EffectSize = value); break;
                case nameof(sldUiScale): clsThemeEngine.Update(s => s.UiScale = value); break;
            }

            __UpdateLabels();
        }

        /// <summary>
        /// ازرار النسب الجاهزة لحجم الواجهة
        /// </summary>
        /// <param name="sender">
        /// الزر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnScalePreset_Click(object sender, RoutedEventArgs e)
        {
            double value = double.Parse((string)((Button)sender).Tag, System.Globalization.CultureInfo.InvariantCulture);
            sldUiScale.Value = value;
        }

        #endregion
    }

    #endregion
}
