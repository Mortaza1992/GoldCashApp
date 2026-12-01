// ============================================================
// الملف عنصر الارتفاع
// الدور رسم الظل والتوهج حول شكل مستطيل بزوايا دائرية
// يوضع العنصر في الحاوية نفسها خلف خلفية البطاقة او الزر
// ويمتد رسمه خارج حدوده فيبدو كظل حقيقي
// كل اعدادات الظل والتوهج تقرأ من محرك الثيم
// ولذلك يتغير شكله لحظيا عند تحريك اي شريط في لوحة الثيم
// طريقة الرسم
// طبقات شفافة متراكبة تحل شفافيتها رياضيا لتطابق منحنى غاوسيا
// ولا يستخدم تأثير التمويه الجاهز لانه يعاد حسابه على المعالج الرسومي
// عند كل تمرير للفأرة بينما الطبقات ترسم مرة واحدة
// العنصر يضبط اتجاه تدفقه من اليسار لليمين دائما
// حتى تكون الازاحة الافقية بالاتجاه المرئي الذي اختاره المستخدم
// ============================================================
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;

namespace GoldCashApp.CustomControls
{
    #region =============================( عنصر الارتفاع )=============================

    /// <summary>
    /// عنصر يرسم الظل والتوهج حول مستطيل بزوايا دائرية
    /// </summary>
    public sealed class ccElevation : FrameworkElement
    {
        #region ------------------( الحقول الساكنة )------------------

        /// <summary>
        /// ذاكرة مؤقتة لحل الطبقات حتى لا يعاد الحل عند كل رسم
        /// </summary>
        private static readonly Dictionary<(int Blur, int Peak, int Inward), dtoElevationLayer[]> __Cache = new();

        /// <summary>
        /// اقصى عدد لعناصر الذاكرة المؤقتة قبل تفريغها
        /// </summary>
        private const int __CacheLimit = 600;

        #endregion

        #region ------------------( خصائص التبعية )------------------

        /// <summary>
        /// نوع العنصر ويحدد حجم التاثير النسبي
        /// </summary>
        public static readonly DependencyProperty KindProperty =
            DependencyProperty.Register(nameof(Kind), typeof(enElevationKind), typeof(ccElevation),
                new FrameworkPropertyMetadata(enElevationKind.Card, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// نصف قطر زوايا الشكل
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(nameof(CornerRadius), typeof(double), typeof(ccElevation),
                new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// درجة الارتفاع المؤقت عند التمرير من صفر الى واحد
        /// </summary>
        public static readonly DependencyProperty LiftProperty =
            DependencyProperty.Register(nameof(Lift), typeof(double), typeof(ccElevation),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// فرشاة العنصر الذي يرسم له التاثير ويؤخذ منها لون التوهج التلقائي
        /// </summary>
        public static readonly DependencyProperty TintProperty =
            DependencyProperty.Register(nameof(Tint), typeof(Brush), typeof(ccElevation),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        #endregion

        #region ------------------( الخصائص )------------------

        /// <summary>
        /// نوع العنصر
        /// </summary>
        public enElevationKind Kind
        {
            get => (enElevationKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        /// <summary>
        /// نصف قطر زوايا الشكل
        /// </summary>
        public double CornerRadius
        {
            get => (double)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        /// <summary>
        /// درجة الارتفاع المؤقت
        /// </summary>
        public double Lift
        {
            get => (double)GetValue(LiftProperty);
            set => SetValue(LiftProperty, value);
        }

        /// <summary>
        /// فرشاة العنصر المصدر للون التلقائي
        /// </summary>
        public Brush Tint
        {
            get => (Brush)GetValue(TintProperty);
            set => SetValue(TintProperty, value);
        }

        #endregion

        #region ------------------( الانشاء )------------------

        /// <summary>
        /// ينشئ العنصر ويضبط خصائصه الثابتة
        /// </summary>
        public ccElevation()
        {
            // العنصر للرسم فقط ولا يستقبل الفأرة ولا التركيز
            IsHitTestVisible = false;
            Focusable = false;

            // اتجاه التدفق من اليسار لليمين لتكون الازاحة بالاتجاه المرئي
            FlowDirection = FlowDirection.LeftToRight;

            Loaded += __OnLoaded;
            Unloaded += __OnUnloaded;
        }

        #endregion

        #region ------------------( الاحداث )------------------

        /// <summary>
        /// عند ظهور العنصر يشترك في تغييرات الثيم
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnLoaded(object sender, RoutedEventArgs e)
        {
            // الاشتراك يحذف اولا حتى لا يتكرر عند اعادة التحميل
            clsThemeEngine.Changed -= __OnThemeChanged;
            clsThemeEngine.Changed += __OnThemeChanged;
            InvalidateVisual();
        }

        /// <summary>
        /// عند زوال العنصر يلغي اشتراكه حتى لا يبقى في الذاكرة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnUnloaded(object sender, RoutedEventArgs e)
        {
            clsThemeEngine.Changed -= __OnThemeChanged;
        }

        /// <summary>
        /// عند تغير اعدادات الثيم يعاد الرسم
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnThemeChanged(object sender, EventArgs e)
        {
            InvalidateVisual();
        }

        #endregion

        #region ------------------( الرسم )------------------

        /// <summary>
        /// يرسم التاثيرات المفعلة بترتيب التوهج ثم الظل
        /// </summary>
        /// <param name="drawingContext">
        /// سياق الرسم
        /// </param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            double width = ActualWidth;
            double height = ActualHeight;

            // لا مساحة للرسم
            if (width < 1 || height < 1) return;

            dtoElevationPass[] passes = clsThemeEngine.GetPasses(Kind, __TintColor(), Lift);

            // رسم كل تاثير على حدة
            foreach (dtoElevationPass pass in passes)
                __DrawPass(drawingContext, pass, width, height);
        }

        /// <summary>
        /// يرسم تاثيرا واحدا بطبقاته
        /// </summary>
        /// <param name="dc">
        /// سياق الرسم
        /// </param>
        /// <param name="pass">
        /// وصف التاثير
        /// </param>
        /// <param name="width">
        /// عرض الشكل
        /// </param>
        /// <param name="height">
        /// ارتفاع الشكل
        /// </param>
        private void __DrawPass(DrawingContext dc, dtoElevationPass pass, double width, double height)
        {
            // مرحلة الشكل الاساسي بعد الازاحة والتكبير
            double spread = pass.Spread;
            double x = pass.OffsetX - spread;
            double y = pass.OffsetY - spread;
            double w = width + 2 * spread;
            double h = height + 2 * spread;

            // الشكل اختفى بسبب التصغير الزائد
            if (w <= 1 || h <= 1) return;

            double baseRadius = Math.Max(0, CornerRadius + spread);
            double maxInward = Math.Min(w, h) / 2 - 0.5;
            dtoElevationLayer[] layers = __GetLayers(pass.Blur, pass.Peak, maxInward);

            // مرحلة رسم الطبقات من الاكبر الى الاصغر
            foreach (dtoElevationLayer layer in layers)
            {
                double inflate = layer.Inflate;
                double lw = w + 2 * inflate;
                double lh = h + 2 * inflate;

                // الطبقة المصغرة انعدمت
                if (lw <= 0.5 || lh <= 0.5 || layer.Opacity <= 0) continue;

                double radius = Math.Min(Math.Max(0, baseRadius + inflate), Math.Min(lw, lh) / 2);
                var brush = new SolidColorBrush(pass.Color) { Opacity = layer.Opacity };
                brush.Freeze();

                dc.DrawRoundedRectangle(brush, null, new Rect(x - inflate, y - inflate, lw, lh), radius, radius);
            }
        }

        /// <summary>
        /// يجلب طبقات الظل من الذاكرة المؤقتة او يحلها
        /// </summary>
        /// <param name="blur">
        /// نصف قطر التمويه
        /// </param>
        /// <param name="peak">
        /// الشفافية القصوى
        /// </param>
        /// <param name="maxInward">
        /// اقصى عمق للداخل
        /// </param>
        /// <returns>
        /// الطبقات
        /// </returns>
        private static dtoElevationLayer[] __GetLayers(double blur, double peak, double maxInward)
        {
            // المفتاح بقيم مقربة حتى تتشارك القيم المتقاربة النتيجة نفسها
            var key = ((int)Math.Round(blur * 4), (int)Math.Round(peak * 2000), (int)Math.Round(maxInward));

            // وجد حل سابق
            if (__Cache.TryGetValue(key, out dtoElevationLayer[] cached)) return cached;

            // الذاكرة امتلأت فتفرغ
            if (__Cache.Count > __CacheLimit) __Cache.Clear();

            dtoElevationLayer[] layers = clsElevationMath.SolveLayers(blur, peak, maxInward);
            __Cache[key] = layers;
            return layers;
        }

        /// <summary>
        /// يستخرج لونا ممثلا من فرشاة العنصر
        /// </summary>
        /// <returns>
        /// لون الفرشاة او فارغ اذا لم تحدد فرشاة
        /// </returns>
        private Color? __TintColor()
        {
            Brush brush = Tint;

            // فرشاة مصمتة
            if (brush is SolidColorBrush solid) return solid.Color;

            // فرشاة متدرجة يؤخذ اللون الاقرب الى المنتصف
            if (brush is GradientBrush gradient && gradient.GradientStops.Count > 0)
            {
                GradientStop best = gradient.GradientStops[0];
                foreach (GradientStop stop in gradient.GradientStops)
                    if (Math.Abs(stop.Offset - 0.5) < Math.Abs(best.Offset - 0.5)) best = stop;

                return best.Color;
            }

            return null;
        }

        #endregion
    }

    #endregion
}
