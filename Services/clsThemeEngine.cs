// ============================================================
// الملف محرك الثيم
// الدور تطبيق اعدادات المستخدم على مظهر البرنامج كله وبشكل لحظي
//   لون الثيم الاساسي مع السطوع والحرارة والتباين
//   التدرج اللوني وزاويته ولونا بدايته ونهايته
//   الظل والتوهج واتجاههما وعمقهما ولونهما وشفافيتهما وحجمهما
//   نسبة حجم عناصر الواجهة
// طريقة العمل
//   قواميس الالوان الاصلية فاتحة وداكنة تبقى كما هي وتعتبر مرجعا
//   ينشئ المحرك قاموسا اضافيا يوضع اخيرا في موارد التطبيق فتغلب مفاتيحه
//   هذا القاموس يملك فرشاة لكل مفتاح لون يتحكم به
//   فرش موارد التطبيق تجمد عند اول استعمال ولا يمكن تعديلها بعد ذلك
//   لذلك لا تعدل الفرش في مكانها بل تبنى فرش جديدة مجمدة
//   وتوضع في قاموس جديد يستبدل بالقديم دفعة واحدة فيحدث ابطال واحد للموارد
//   فتتحدث كل العناصر فورا دون اعادة بناء الواجهة
//   الاعدادات تحفظ في ملف
//   theme.json
//   اما الوضع الفاتح والداكن فيبقى في مدير الثيمات
// عند تبديل الوضع الفاتح والداكن يعيد المحرك حساب الفرش من القاموس الجديد
// تجميع التغييرات
//   تغييرات الاشرطة تتجمع وتطبق مرة واحدة في كل اطار رسم
//   حتى لا تتراكم الاعمال اثناء سحب الشريط
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using GoldCashApp.Core;
using GoldCashApp.Helpers;

namespace GoldCashApp.Services
{
    #region =============================( فئة محرك الثيم )=============================

    /// <summary>
    /// فئة ساكنة تدير اعدادات الثيم وتطبقها لحظيا
    /// </summary>
    public static class clsThemeEngine
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// مفتاح مورد نسبة التكبير
        /// </summary>
        public const string ScaleKey = "ThemeScale";

        /// <summary>
        /// مفتاح مورد هامش القوائم المنبثقة الذي يتسع للظل
        /// </summary>
        public const string PopupMarginKey = "ThemeMarginPopup";

        /// <summary>
        /// مفتاح مورد هامش تلميحات الادوات الذي يتسع للظل
        /// </summary>
        public const string TipMarginKey = "ThemeMarginTip";

        /// <summary>
        /// مفتاح مورد هامش نقطة ارتكاز القائمة المنسدلة
        /// وهو يعوض هامش الظل حتى تبقى بطاقة القائمة محاذية للحقل وقريبة منه
        /// </summary>
        public const string AnchorMarginKey = "ThemeAnchorMargin";

        /// <summary>
        /// المسافة المرئية الثابتة بين الحقل وبطاقة القائمة المنسدلة
        /// </summary>
        private const double __PopupGap = 4;

        /// <summary>
        /// زاوية اتجاه التدرج في الخلفيات الاصلية وهي من الاعلى الى الاسفل
        /// </summary>
        private const double __VerticalAngle = 180;

        /// <summary>
        /// نسبة مزج ألوان التدرج المخصص في خلفية الصفحة في الوضع الفاتح
        /// </summary>
        private const double __BackgroundMixLight = 0.14;

        /// <summary>
        /// نسبة مزج الوان التدرج المخصص في خلفية الصفحة في الوضع الداكن
        /// </summary>
        private const double __BackgroundMixDark = 0.22;

        /// <summary>
        /// مهلة تجميع الحفظ بالملي ثانية
        /// </summary>
        private const int __SaveDelayMs = 500;

        /// <summary>
        /// مفاتيح الالوان المحايدة المفردة التي تصبغ بدرجة لون الثيم
        /// </summary>
        private static readonly string[] __NeutralSolidKeys =
        {
            "BrCardSolid", "BrToolbar", "BrMuted", "BrBorder", "BrBorderStrong", "BrDivider",
            "BrForeground", "BrForegroundSoft", "BrForegroundFaint",
            "BrInput", "BrInputHover", "BrInputFocus", "BrRowAlt", "BrToastBg",
            "BrScrollThumb", "BrScrollThumbHover"
        };

        /// <summary>
        /// مفاتيح التدرجات المحايدة التي تصبغ بدرجة لون الثيم
        /// </summary>
        private static readonly string[] __NeutralGradientKeys =
        {
            "BrBackground", "BrSurface", "BrCard", "BrCardBorder", "BrHeaderRow"
        };

        /// <summary>
        /// مفاتيح تدرجات الالوان الدلالية ومعها لون الحالة المصمتة عند ايقاف التدرج
        /// </summary>
        private static readonly (string Gradient, string Solid)[] __SemanticGradients =
        {
            ("BrSuccess", "BrSuccessSolid"), ("BrDanger", "BrDangerSolid"),
            ("BrGold", "BrGoldSolid"), ("BrBrand", null)
        };

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// القاموس الاضافي الحالي المضاف الى موارد التطبيق وهو فارغ قبل اول تطبيق
        /// </summary>
        private static ResourceDictionary __Overrides;

        /// <summary>
        /// القيم المطلوبة حاليا لكل مفتاح وتبنى منها القواميس الجديدة
        /// </summary>
        private static readonly Dictionary<string, object> __Current = new Dictionary<string, object>();

        /// <summary>
        /// صحيح اذا تغيرت قيمة منذ اخر تبديل للقاموس
        /// </summary>
        private static bool __Dirty;

        /// <summary>
        /// الاعدادات الحالية
        /// </summary>
        private static mThemeSettings __Settings = new mThemeSettings();

        /// <summary>
        /// صحيح بعد اكتمال التهيئة
        /// </summary>
        private static bool __Ready;

        /// <summary>
        /// صحيح اذا كان هناك تطبيق مجدول لم ينفذ بعد
        /// </summary>
        private static bool __ApplyPending;

        /// <summary>
        /// بصمة المدخلات اللونية في اخر تطبيق وتستعمل لتجنب اعادة بناء الفرش بلا داع
        /// </summary>
        private static string __LastColorKey = string.Empty;

        /// <summary>
        /// لون الظل الاصلي من القاموس الحالي
        /// </summary>
        private static Color __StockShadow = Color.FromRgb(0x1B, 0x25, 0x59);

        /// <summary>
        /// اللون الاساسي الفعلي بعد التعديلات
        /// </summary>
        private static Color __AccentNow = Color.FromRgb(0x3F, 0x62, 0xF0);

        /// <summary>
        /// اللون الاساسي الاصلي للثيم الحالي قبل اي تخصيص
        /// </summary>
        private static Color __StockAccent = Color.FromRgb(0x3F, 0x62, 0xF0);

        /// <summary>
        /// مؤقت تجميع الحفظ
        /// </summary>
        private static DispatcherTimer __SaveTimer;

        #endregion

        #region ------------------( الخصائص والاحداث )------------------

        /// <summary>
        /// الاعدادات الحالية للقراءة فقط
        /// وتعدل عن طريق الدالة
        /// Update
        /// </summary>
        public static mThemeSettings Settings => __Settings;

        /// <summary>
        /// اللون الاساسي الفعلي للثيم بعد السطوع والحرارة والتباين
        /// </summary>
        public static Color AccentColor => __AccentNow;

        /// <summary>
        /// اللون الاساسي الاصلي للثيم الحالي قبل اي تخصيص
        /// </summary>
        public static Color StockAccentColor => __StockAccent;

        /// <summary>
        /// صحيح اذا كان الوضع الداكن مفعلا
        /// </summary>
        public static bool IsDark => clsThemeManager.IsDark;

        /// <summary>
        /// يحدث بعد كل تطبيق للاعدادات اي بعد تحديث الفرش والموارد
        /// </summary>
        public static event EventHandler Changed;

        #endregion

        #region ------------------( التهيئة والتحديث )------------------

        /// <summary>
        /// يقرأ الاعدادات المحفوظة وينشئ الفرش ويضيف القاموس الى موارد التطبيق
        /// يستدعى مرة واحدة بعد تهيئة مدير الثيمات وقبل انشاء النافذة الرئيسية
        /// </summary>
        public static void Initialize()
        {
            // التهيئة تتم مرة واحدة
            if (__Ready) return;

            var app = Application.Current;
            if (app == null) return;

            __Settings = __Load();
            __Ready = true;

            // اعادة الحساب عند تبديل الوضع الفاتح والداكن
            clsThemeManager.ThemeChanged += (_, __) => __Apply(true);

            // بناء كل الفرش وضم القاموس الى موارد التطبيق مرة واحدة قبل انشاء النافذة
            __Apply(true);
        }

        /// <summary>
        /// يعدل الاعدادات الحالية ثم يجدول تطبيقها
        /// </summary>
        /// <param name="change">
        /// الاجراء الذي يغير القيم
        /// </param>
        public static void Update(Action<mThemeSettings> change)
        {
            // لم تتم التهيئة بعد
            if (!__Ready || change == null) return;

            change(__Settings);
            __Settings.Normalize();
            __ScheduleApply();
        }

        /// <summary>
        /// يعيد كل الاعدادات الى الافتراضي
        /// </summary>
        public static void ResetAll()
        {
            // لم تتم التهيئة بعد
            if (!__Ready) return;

            __Settings = new mThemeSettings();
            __ScheduleApply();
        }

        /// <summary>
        /// يضبط اللون الاساسي ويشتق منه لوني بداية التدرج ونهايته
        /// </summary>
        /// <param name="color">
        /// اللون الاساسي الجديد
        /// </param>
        public static void SetMainColor(Color color)
        {
            Update(s =>
            {
                s.UseCustomAccent = true;
                s.AccentColor = mThemeSettings.ToHex(color);

                // البداية افتح قليلا والنهاية اغمق قليلا من اللون الاساسي
                clsColorMath.ToOklab(color, out double L, out double a, out double b);
                s.GradientStart = mThemeSettings.ToHex(clsColorMath.FromOklab(L + 0.07, a, b));
                s.GradientEnd = mThemeSettings.ToHex(clsColorMath.FromOklab(L - 0.05, a, b));
            });
        }

        /// <summary>
        /// يجدول تطبيقا واحدا في اطار الرسم القادم مهما تكررت التغييرات
        /// </summary>
        private static void __ScheduleApply()
        {
            // يوجد تطبيق مجدول يكفي
            if (__ApplyPending) return;

            __ApplyPending = true;
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
            {
                __ApplyPending = false;
                __Apply(false);
            }));
        }

        #endregion

        #region ------------------( تطبيق الاعدادات )------------------

        /// <summary>
        /// يحسب كل القيم من الاعدادات الحالية ويحدث الفرش والموارد ثم يطلق الحدث
        /// </summary>
        /// <param name="force">
        /// صحيح لاعادة بناء الفرش حتى لو لم تتغير المدخلات اللونية
        /// </param>
        private static void __Apply(bool force)
        {
            // لم تتم التهيئة او لا يوجد تطبيق
            if (!__Ready || Application.Current == null) return;

            try
            {
                __ApplyCore(force);
            }
            catch (Exception ex)
            {
                // فشل التطبيق لا يوقف البرنامج ويعاد بناء الفرش في المرة القادمة
                __LastColorKey = string.Empty;
                clsLogger.Write(ex, "تطبيق اعدادات الثيم");
            }
        }

        /// <summary>
        /// ينفذ التطبيق فعليا وقد يرمي استثناء يعالجه المستدعي
        /// </summary>
        /// <param name="force">
        /// صحيح لاعادة بناء الفرش حتى لو لم تتغير المدخلات اللونية
        /// </param>
        private static void __ApplyCore(bool force)
        {
            ResourceDictionary stock = __FindStock();
            if (stock == null) return;

            mThemeSettings s = __Settings;

            // مرحلة قراءة الالوان المرجعية من القاموس الحالي
            __StockShadow = __StockColor(stock, "ClrShadow", __StockShadow);
            Color stockAccent = __StockColor(stock, "ClrAccent", Color.FromRgb(0x3F, 0x62, 0xF0));
            __StockAccent = stockAccent;
            Color accentBase = s.UseCustomAccent ? mThemeSettings.ParseColor(s.AccentColor) : stockAccent;
            __AccentNow = clsColorMath.Adjust(accentBase, s.Brightness, s.Temperature, s.Contrast);

            // مرحلة تحديث الفرش فقط اذا تغيرت المدخلات اللونية
            string colorKey = string.Join("|", IsDark, s.UseCustomAccent, s.AccentColor, s.Brightness, s.Temperature,
                s.Contrast, s.GradientEnabled, s.GradientAngle, s.GradientStart, s.GradientEnd);

            if (force || colorKey != __LastColorKey)
            {
                __LastColorKey = colorKey;
                __RebuildBrushes(stock, s);
            }

            // مرحلة نشر موارد الحجم والهوامش
            __Publish(ScaleKey, s.UiScale / 100.0);
            Thickness popupMargin = GetMargin(enElevationKind.Popup);
            __Publish(PopupMarginKey, popupMargin);
            __Publish(TipMarginKey, GetMargin(enElevationKind.Tip));

            // نقطة الارتكاز تتسع جانبيا بقدر هامش الظل وترتفع بقدر ما يزيد الهامش العلوي عن المسافة المطلوبة
            __Publish(AnchorMarginKey, new Thickness(-popupMargin.Left, 0, -popupMargin.Right, Math.Max(0, popupMargin.Top - __PopupGap)));

            // مرحلة تبديل القاموس مرة واحدة اذا تغير شيء
            __Commit();

            Changed?.Invoke(null, EventArgs.Empty);
            __ScheduleSave();
        }

        /// <summary>
        /// يعيد حساب كل الفرش المتحكم بها ويبني لها فرشا جديدة مجمدة
        /// </summary>
        /// <param name="stock">
        /// القاموس الاصلي الحالي
        /// </param>
        /// <param name="s">
        /// الاعدادات
        /// </param>
        private static void __RebuildBrushes(ResourceDictionary stock, mThemeSettings s)
        {
            bool dark = IsDark;
            bool adjusted = s.Brightness != 0 || s.Temperature != 0 || s.Contrast != 0;
            bool accentTouched = s.UseCustomAccent || adjusted;
            bool gradientCustom = !string.Equals(s.GradientStart, mThemeSettings.DefaultGradientStart, StringComparison.OrdinalIgnoreCase) ||
                                  !string.Equals(s.GradientEnd, mThemeSettings.DefaultGradientEnd, StringComparison.OrdinalIgnoreCase);

            Color accent = __AccentNow;
            Color cardSolid = __StockColor(stock, "BrCardSolid", Colors.White);
            Func<Color, Color> adjust = c => clsColorMath.Adjust(c, s.Brightness, s.Temperature, s.Contrast);

            // مرحلة نقاط تدرج اللون الاساسي
            List<dtoGradientStop> accentStops;
            if (!s.GradientEnabled)
            {
                accentStops = clsGradientFactory.EasedStops(accent, accent);
            }
            else if (gradientCustom)
            {
                accentStops = clsGradientFactory.EasedStops(
                    adjust(mThemeSettings.ParseColor(s.GradientStart)),
                    adjust(mThemeSettings.ParseColor(s.GradientEnd)));
            }
            else
            {
                // الوان الثيم الاصلية مع التعديلات وبجودة اعلى
                var original = __StockStops(stock, "BrAccent", accent);
                for (int i = 0; i < original.Count; i++)
                    original[i] = new dtoGradientStop(original[i].Offset, adjust(original[i].Color));

                accentStops = clsGradientFactory.Resample(original);
            }

            __SetGradient("BrAccent", accentStops, s.GradientAngle);
            Color accentMid = clsColorMath.Mix(accentStops[0].Color, accentStops[accentStops.Count - 1].Color, 0.5);

            // مرحلة مشتقات اللون الاساسي
            if (accentTouched)
            {
                __SetSolid("BrAccentSolid", accent);
                __SetSolid("BrAccentSoft", clsColorMath.Mix(cardSolid, accent, dark ? 0.18 : 0.09));
                __SetSolid("BrAccentRing", clsColorMath.WithAlpha(accent, 0x38));
                __SetSolid("BrOnAccent", clsColorMath.OnColor(accentMid));
                __SetSolid("BrRowHover", clsColorMath.Mix(cardSolid, accent, dark ? 0.12 : 0.06));
                __SetSolid("BrRowSelected", clsColorMath.Mix(cardSolid, accent, dark ? 0.24 : 0.13));
            }
            else
            {
                foreach (string key in new[] { "BrAccentSolid", "BrAccentSoft", "BrAccentRing", "BrOnAccent", "BrRowHover", "BrRowSelected" })
                    __SetSolid(key, __StockColor(stock, key, accent));
            }

            // مرحلة صبغ الالوان المحايدة بدرجة لون الثيم
            Func<Color, Color> tint = c => c;
            if (accentTouched)
            {
                clsColorMath.ToHsl(accent, out double hue, out double sat, out _);
                double scale = Math.Clamp(sat / 0.85, 0.12, 1.25);
                tint = c => clsColorMath.Tint(c, hue, scale);
            }

            foreach (string key in __NeutralSolidKeys)
                __SetSolid(key, tint(__StockColor(stock, key, Colors.Gray)));

            // مرحلة التدرجات المحايدة وهي الخلفيات والبطاقات
            foreach (string key in __NeutralGradientKeys)
            {
                var stops = __StockStops(stock, key, Colors.White);
                for (int i = 0; i < stops.Count; i++)
                    stops[i] = new dtoGradientStop(stops[i].Offset, tint(stops[i].Color));

                Color first = stops[0].Color;
                Color last = stops[stops.Count - 1].Color;

                if (!s.GradientEnabled)
                {
                    // ايقاف التدرج يجعل السطح بلون واحد
                    Color flat = clsColorMath.Mix(first, last, 0.5);
                    __SetGradient(key, clsGradientFactory.EasedStops(flat, flat), __VerticalAngle);
                }
                else if (key == "BrBackground" && gradientCustom)
                {
                    // خلفية الصفحة تتلون بخفة بلوني التدرج المخصص وباتجاهه
                    double mix = dark ? __BackgroundMixDark : __BackgroundMixLight;
                    Color top = clsColorMath.Mix(first, adjust(mThemeSettings.ParseColor(s.GradientStart)), mix);
                    Color bottom = clsColorMath.Mix(last, adjust(mThemeSettings.ParseColor(s.GradientEnd)), mix);
                    __SetGradient(key, clsGradientFactory.EasedStops(top, bottom), s.GradientAngle);
                }
                else
                {
                    __SetGradient(key, clsGradientFactory.Resample(stops), __VerticalAngle);
                }
            }

            // مرحلة تدرجات النجاح والخطر والذهب والشعار
            foreach ((string gradientKey, string solidKey) in __SemanticGradients)
            {
                var stops = __StockStops(stock, gradientKey, Colors.Gray);

                if (!s.GradientEnabled)
                {
                    Color flat = solidKey != null
                        ? __StockColor(stock, solidKey, stops[0].Color)
                        : clsColorMath.Mix(stops[0].Color, stops[stops.Count - 1].Color, 0.5);
                    __SetGradient(gradientKey, clsGradientFactory.EasedStops(flat, flat), s.GradientAngle);
                }
                else
                {
                    __SetGradient(gradientKey, clsGradientFactory.Resample(stops), s.GradientAngle);
                }
            }
        }

        #endregion

        #region ------------------( الظل والتوهج )------------------

        /// <summary>
        /// يحسب التاثيرات المطلوبة لعنصر بحسب الاعدادات الحالية
        /// التوهج يرسم اولا ثم الظل فوقه
        /// </summary>
        /// <param name="kind">
        /// نوع العنصر
        /// </param>
        /// <param name="tint">
        /// لون العنصر نفسه او فارغ
        /// </param>
        /// <param name="lift">
        /// درجة الارتفاع المؤقت من صفر الى واحد
        /// </param>
        /// <returns>
        /// قائمة التاثيرات وقد تكون فارغة
        /// </returns>
        public static dtoElevationPass[] GetPasses(enElevationKind kind, Color? tint, double lift)
        {
            mThemeSettings s = __Settings;
            lift = Math.Clamp(lift, 0, 1);

            bool glow = s.Effect == enEffectMode.Glow || s.Effect == enEffectMode.Both;
            bool shadow = s.Effect == enEffectMode.Shadow || s.Effect == enEffectMode.Both;

            var list = new List<dtoElevationPass>(2);

            // النسبة الكلية لحجم هذا النوع من العناصر
            double k = __KindScale(kind) * (s.EffectSize / 100.0);
            bool control = kind == enElevationKind.Control;

            // مرحلة التوهج
            if (glow && s.GlowDepth > 0 && s.GlowOpacity > 0)
            {
                double depth = s.GlowDepth * k;
                double blur = 0.7 * depth * (1 + 0.55 * lift);
                double distance = 0.10 * depth * (1 + 0.9 * lift);
                __Offset(s.GlowAngle, distance, out double dx, out double dy);

                list.Add(new dtoElevationPass
                {
                    Color = s.GlowColorAuto ? (tint ?? __AccentNow) : mThemeSettings.ParseColor(s.GlowColor),
                    Peak = Math.Clamp(0.8 * s.GlowOpacity / 100.0 * (control ? 1.0 : 0.5) * (1 + 0.3 * lift), 0, 0.95),
                    Blur = blur,
                    Spread = 0.04 * depth,
                    OffsetX = dx,
                    OffsetY = dy
                });
            }

            // مرحلة الظل
            if (shadow && s.ShadowDepth > 0 && s.ShadowOpacity > 0)
            {
                double depth = s.ShadowDepth * k;
                double blur = 0.5 * depth * (1 + 0.55 * lift);
                double distance = 0.20 * depth * (1 + 0.9 * lift);
                __Offset(s.ShadowAngle, distance, out double dx, out double dy);

                // لون الظل التلقائي يتبع الثيم او لون الزر اذا كان العنصر زرا
                Color color = !s.ShadowColorAuto
                    ? mThemeSettings.ParseColor(s.ShadowColor)
                    : (control && tint.HasValue ? tint.Value : __StockShadow);

                list.Add(new dtoElevationPass
                {
                    Color = color,
                    Peak = Math.Clamp(0.36 * s.ShadowOpacity / 100.0 * (IsDark ? 1.75 : 1.0) * (1 + 0.3 * lift), 0, 0.95),
                    Blur = blur,
                    Spread = -0.06 * depth,
                    OffsetX = dx,
                    OffsetY = dy
                });
            }

            return list.ToArray();
        }

        /// <summary>
        /// يحسب الهامش الذي يتسع للتاثيرات حول عنصر
        /// يستعمل في النوافذ المنبثقة التي يقص الظل عند حدودها
        /// </summary>
        /// <param name="kind">
        /// نوع العنصر
        /// </param>
        /// <returns>
        /// الهامش اليمين واليسار متساويان والاعلى والاسفل بحسب الاتجاه
        /// </returns>
        public static Thickness GetMargin(enElevationKind kind)
        {
            double left = 0, top = 0, right = 0, bottom = 0;

            // اخذ اكبر مدى من كل التاثيرات
            foreach (dtoElevationPass pass in GetPasses(kind, null, 0))
            {
                clsElevationMath.Extent(pass, out double l, out double t, out double r, out double b);
                left = Math.Max(left, l);
                top = Math.Max(top, t);
                right = Math.Max(right, r);
                bottom = Math.Max(bottom, b);
            }

            // الجانبان متساويان لان الهامش ينعكس في الواجهات من اليمين لليسار
            double side = Math.Max(4, Math.Max(left, right));
            return new Thickness(side, Math.Max(4, top), side, Math.Max(4, bottom));
        }

        /// <summary>
        /// يعيد معامل حجم التاثير لنوع العنصر
        /// </summary>
        /// <param name="kind">
        /// نوع العنصر
        /// </param>
        /// <returns>
        /// المعامل
        /// </returns>
        private static double __KindScale(enElevationKind kind)
        {
            switch (kind)
            {
                case enElevationKind.Dialog: return 1.6;
                case enElevationKind.Popup: return 1.25;
                case enElevationKind.Tip: return 0.55;
                case enElevationKind.Bar: return 0.6;
                case enElevationKind.Control: return 0.45;
                case enElevationKind.Panel: return 1.5;
                default: return 1.0;
            }
        }

        /// <summary>
        /// يحول زاوية وطول الى ازاحة
        /// </summary>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        /// <param name="distance">
        /// الطول
        /// </param>
        /// <param name="dx">
        /// الازاحة الافقية
        /// </param>
        /// <param name="dy">
        /// الازاحة الرأسية
        /// </param>
        private static void __Offset(double angle, double distance, out double dx, out double dy)
        {
            clsElevationMath.DirectionOffset(angle, distance, out dx, out dy);
        }

        #endregion

        #region ------------------( ادوات الفرش والموارد )------------------

        /// <summary>
        /// يبحث عن قاموس الالوان الاصلي الحالي في موارد التطبيق
        /// </summary>
        /// <returns>
        /// القاموس او فارغ اذا لم يوجد
        /// </returns>
        private static ResourceDictionary __FindStock()
        {
            return Application.Current.Resources.MergedDictionaries.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.Contains("Colors.Light") || d.Source.OriginalString.Contains("Colors.Dark")));
        }

        /// <summary>
        /// يقرأ لونا مفردا من القاموس الاصلي سواء كان لونا او فرشاة مصمتة
        /// </summary>
        /// <param name="stock">
        /// القاموس
        /// </param>
        /// <param name="key">
        /// المفتاح
        /// </param>
        /// <param name="fallback">
        /// اللون البديل
        /// </param>
        /// <returns>
        /// اللون
        /// </returns>
        private static Color __StockColor(ResourceDictionary stock, string key, Color fallback)
        {
            object value = stock[key];

            if (value is SolidColorBrush brush) return brush.Color;
            if (value is Color color) return color;
            return fallback;
        }

        /// <summary>
        /// يقرأ نقاط تدرج من القاموس الاصلي
        /// </summary>
        /// <param name="stock">
        /// القاموس
        /// </param>
        /// <param name="key">
        /// المفتاح
        /// </param>
        /// <param name="fallback">
        /// اللون البديل اذا لم يوجد المفتاح
        /// </param>
        /// <returns>
        /// نقطتان على الاقل
        /// </returns>
        private static List<dtoGradientStop> __StockStops(ResourceDictionary stock, string key, Color fallback)
        {
            object value = stock[key];

            // تدرج حقيقي
            if (value is GradientBrush gradient && gradient.GradientStops.Count >= 2)
                return clsGradientFactory.ReadStops(gradient);

            // فرشاة مصمتة او مفتاح مفقود تتحول الى نقطتين متطابقتين
            Color color = value is SolidColorBrush solid ? solid.Color : fallback;
            return new List<dtoGradientStop> { new dtoGradientStop(0, color), new dtoGradientStop(1, color) };
        }

        /// <summary>
        /// يبني فرشاة مصمتة مجمدة جديدة للمفتاح اذا تغير اللون
        /// ولا تعدل الفرشاة القديمة لانها مجمدة اصلا
        /// </summary>
        /// <param name="key">
        /// المفتاح
        /// </param>
        /// <param name="color">
        /// اللون الجديد
        /// </param>
        private static void __SetSolid(string key, Color color)
        {
            // الفرشاة الحالية بنفس اللون تبقى كما هي
            if (__Current.TryGetValue(key, out object existing) && existing is SolidColorBrush old && old.Color == color) return;

            var brush = new SolidColorBrush(color);
            brush.Freeze();

            __Current[key] = brush;
            __Dirty = true;
        }

        /// <summary>
        /// يبني فرشاة تدرج مجمدة جديدة للمفتاح
        /// ولا تعدل الفرشاة القديمة لانها مجمدة اصلا
        /// </summary>
        /// <param name="key">
        /// المفتاح
        /// </param>
        /// <param name="stops">
        /// النقاط
        /// </param>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        private static void __SetGradient(string key, IList<dtoGradientStop> stops, double angle)
        {
            // كل الواجهة من اليمين لليسار فتنعكس الاحداثية الافقية
            LinearGradientBrush brush = clsGradientFactory.Create(stops, angle, true);
            brush.Freeze();

            __Current[key] = brush;
            __Dirty = true;
        }

        /// <summary>
        /// ينشر قيمة في القيم الحالية اذا تغيرت
        /// </summary>
        /// <param name="key">
        /// المفتاح
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        private static void __Publish(string key, object value)
        {
            // نفس القيمة لا حاجة لتبديلها
            if (__Current.TryGetValue(key, out object existing) && Equals(existing, value)) return;

            __Current[key] = value;
            __Dirty = true;
        }

        /// <summary>
        /// يبني قاموسا جديدا من كل القيم الحالية ويبدله بالقديم دفعة واحدة
        /// التبديل الواحد يحدث ابطالا واحدا للموارد مهما كثرت المفاتيح المتغيرة
        /// </summary>
        private static void __Commit()
        {
            // لا تغيير يستحق التبديل
            if (!__Dirty) return;

            var fresh = new ResourceDictionary();
            foreach (KeyValuePair<string, object> pair in __Current)
                fresh[pair.Key] = pair.Value;

            var merged = Application.Current.Resources.MergedDictionaries;
            int index = __Overrides == null ? -1 : merged.IndexOf(__Overrides);

            // في اول مرة يضاف اخرا حتى تغلب مفاتيحه وبعدها يستبدل في موضعه
            if (index >= 0) merged[index] = fresh;
            else merged.Add(fresh);

            __Overrides = fresh;
            __Dirty = false;
        }

        #endregion

        #region ------------------( الحفظ والقراءة )------------------

        /// <summary>
        /// يعيد مسار ملف اعدادات الثيم
        /// </summary>
        /// <returns>
        /// المسار الكامل
        /// </returns>
        private static string __Path()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GoldCashApp");

            return Path.Combine(folder, "theme.json");
        }

        /// <summary>
        /// يقرأ الاعدادات المحفوظة
        /// </summary>
        /// <returns>
        /// الاعدادات او الافتراضية اذا لم توجد او تعذرت قراءتها
        /// </returns>
        private static mThemeSettings __Load()
        {
            try
            {
                string path = __Path();

                // لا يوجد ملف محفوظ
                if (!File.Exists(path)) return new mThemeSettings();

                var loaded = JsonSerializer.Deserialize<mThemeSettings>(File.ReadAllText(path)) ?? new mThemeSettings();
                loaded.Normalize();
                return loaded;
            }
            catch (Exception ex)
            {
                // ملف تالف لا يوقف التطبيق
                clsLogger.Write(ex, "قراءة اعدادات الثيم");
                return new mThemeSettings();
            }
        }

        /// <summary>
        /// يجدول الحفظ بعد توقف التغييرات
        /// </summary>
        private static void __ScheduleSave()
        {
            // انشاء المؤقت عند اول استعمال
            if (__SaveTimer == null)
            {
                __SaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(__SaveDelayMs) };
                __SaveTimer.Tick += (_, __) =>
                {
                    __SaveTimer.Stop();
                    __Save();
                };
            }

            // كل تغيير جديد يعيد العد
            __SaveTimer.Stop();
            __SaveTimer.Start();
        }

        /// <summary>
        /// يحفظ فورا اي تغيير ما زال ينتظر مهلة الحفظ
        /// يستدعى عند اغلاق البرنامج حتى لا يضيع اخر تغيير
        /// </summary>
        public static void Flush()
        {
            // لا تغييرات معلقة
            if (__SaveTimer == null || !__SaveTimer.IsEnabled) return;

            __SaveTimer.Stop();
            __Save();
        }

        /// <summary>
        /// يكتب الاعدادات في الملف
        /// </summary>
        private static void __Save()
        {
            try
            {
                string path = __Path();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonSerializer.Serialize(__Settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex)
            {
                // فشل الحفظ لا يوقف التطبيق
                clsLogger.Write(ex, "حفظ اعدادات الثيم");
            }
        }

        #endregion
    }

    #endregion
}
