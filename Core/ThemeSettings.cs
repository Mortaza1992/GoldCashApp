// ============================================================
// الملف نموذج اعدادات الثيم
// الدور حمل كل اختيارات المستخدم في لوحة الثيم
//   لون الثيم الاساسي وسطوعه وحرارته وتباينه
//   التدرج اللوني وزاويته ولونا بدايته ونهايته
//   نمط التاثير ظل او توهج او كلاهما او بدون
//   اعدادات الظل والتوهج واتجاههما وعمقهما ولونهما وشفافيتهما
//   نسبة حجم التاثير ونسبة حجم عناصر الواجهة
// الالوان تخزن كنص سداسي مثل
// #RRGGBB
// حتى يسهل حفظها في ملف
// JSON
// دون الحاجة الى محولات خاصة
// ============================================================
using System;
using System.Globalization;
using System.Windows.Media;

namespace GoldCashApp.Core
{
    #region =============================( نموذج اعدادات الثيم )=============================

    /// <summary>
    /// اعدادات الثيم القابلة للتخصيص والحفظ
    /// </summary>
    public sealed class mThemeSettings
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اللون الاساسي الافتراضي
        /// </summary>
        public const string DefaultAccent = "#3F62F0";

        /// <summary>
        /// لون بداية التدرج الافتراضي
        /// </summary>
        public const string DefaultGradientStart = "#5E86FF";

        /// <summary>
        /// لون نهاية التدرج الافتراضي
        /// </summary>
        public const string DefaultGradientEnd = "#3553E8";

        /// <summary>
        /// ادنى نسبة لحجم عناصر الواجهة
        /// </summary>
        public const double MinUiScale = 60;

        /// <summary>
        /// اعلى نسبة لحجم عناصر الواجهة
        /// </summary>
        public const double MaxUiScale = 160;

        /// <summary>
        /// ادنى نسبة لحجم التاثيرات
        /// </summary>
        public const double MinEffectSize = 25;

        /// <summary>
        /// اعلى نسبة لحجم التاثيرات
        /// </summary>
        public const double MaxEffectSize = 250;

        #endregion

        #region ------------------( اللون الاساسي )------------------

        /// <summary>
        /// صحيح اذا كان المستخدم قد اختار لونا اساسيا خاصا به
        /// وخطأ يعني استعمال الوان الثيم الاصلية
        /// </summary>
        public bool UseCustomAccent { get; set; } = false;

        /// <summary>
        /// اللون الاساسي للثيم
        /// </summary>
        public string AccentColor { get; set; } = DefaultAccent;

        /// <summary>
        /// السطوع من سالب مئة الى موجب مئة
        /// </summary>
        public int Brightness { get; set; } = 0;

        /// <summary>
        /// حرارة اللون من سالب مئة بارد الى موجب مئة دافئ
        /// </summary>
        public int Temperature { get; set; } = 0;

        /// <summary>
        /// التباين من سالب مئة الى موجب مئة
        /// </summary>
        public int Contrast { get; set; } = 0;

        #endregion

        #region ------------------( التدرج اللوني )------------------

        /// <summary>
        /// صحيح اذا كان التدرج اللوني مفعلا
        /// </summary>
        public bool GradientEnabled { get; set; } = true;

        /// <summary>
        /// زاوية التدرج بالدرجات من صفر الى ثلاثمئة وتسع وخمسين
        /// صفر يعني الاتجاه الى الاعلى والزاوية تزداد مع عقارب الساعة
        /// القيمة الافتراضية مئتان وخمس وعشرون تطابق اتجاه الثيم الاصلي
        /// من الاعلى يمينا الى الاسفل يسارا
        /// </summary>
        public double GradientAngle { get; set; } = 225;

        /// <summary>
        /// لون بداية التدرج
        /// </summary>
        public string GradientStart { get; set; } = DefaultGradientStart;

        /// <summary>
        /// لون نهاية التدرج
        /// </summary>
        public string GradientEnd { get; set; } = DefaultGradientEnd;

        #endregion

        #region ------------------( الظل والتوهج )------------------

        /// <summary>
        /// نمط التاثير المفعل
        /// </summary>
        public enEffectMode Effect { get; set; } = enEffectMode.Shadow;

        /// <summary>
        /// اتجاه الظل بالدرجات صفر للاعلى ومئة وثمانون للاسفل
        /// </summary>
        public double ShadowAngle { get; set; } = 180;

        /// <summary>
        /// عمق الظل من صفر الى مئة
        /// </summary>
        public double ShadowDepth { get; set; } = 50;

        /// <summary>
        /// قوة الظل بالمئة
        /// </summary>
        public double ShadowOpacity { get; set; } = 70;

        /// <summary>
        /// صحيح اذا كان لون الظل تلقائيا حسب الثيم والعنصر
        /// </summary>
        public bool ShadowColorAuto { get; set; } = true;

        /// <summary>
        /// لون الظل عند اختياره يدويا
        /// </summary>
        public string ShadowColor { get; set; } = "#1B2559";

        /// <summary>
        /// اتجاه التوهج بالدرجات
        /// </summary>
        public double GlowAngle { get; set; } = 180;

        /// <summary>
        /// عمق التوهج من صفر الى مئة
        /// </summary>
        public double GlowDepth { get; set; } = 40;

        /// <summary>
        /// قوة التوهج بالمئة
        /// </summary>
        public double GlowOpacity { get; set; } = 55;

        /// <summary>
        /// صحيح اذا كان لون التوهج تلقائيا حسب لون العنصر
        /// </summary>
        public bool GlowColorAuto { get; set; } = true;

        /// <summary>
        /// لون التوهج عند اختياره يدويا
        /// </summary>
        public string GlowColor { get; set; } = DefaultAccent;

        /// <summary>
        /// نسبة حجم الظل والتوهج من حجمهما الحالي بالمئة
        /// مئة تعني الحجم الاصلي وما فوقها تكبير وما تحتها تصغير
        /// </summary>
        public double EffectSize { get; set; } = 100;

        #endregion

        #region ------------------( حجم الواجهة )------------------

        /// <summary>
        /// نسبة تكبير او تصغير كل عناصر الواجهة بالمئة
        /// </summary>
        public double UiScale { get; set; } = 100;

        #endregion

        #region ------------------( دوال النموذج )------------------

        /// <summary>
        /// ينشئ نسخة مستقلة من الاعدادات
        /// </summary>
        /// <returns>
        /// نسخة جديدة بنفس القيم
        /// </returns>
        public mThemeSettings Clone()
        {
            return (mThemeSettings)MemberwiseClone();
        }

        /// <summary>
        /// يصحح القيم الخارجة عن الحدود او غير الصالحة بعد قراءتها من الملف
        /// </summary>
        public void Normalize()
        {
            // مرحلة تصحيح الالوان النصية
            AccentColor = __FixColor(AccentColor, DefaultAccent);
            GradientStart = __FixColor(GradientStart, DefaultGradientStart);
            GradientEnd = __FixColor(GradientEnd, DefaultGradientEnd);
            ShadowColor = __FixColor(ShadowColor, "#1B2559");
            GlowColor = __FixColor(GlowColor, DefaultAccent);

            // مرحلة تصحيح الارقام
            Brightness = Math.Clamp(Brightness, -100, 100);
            Temperature = Math.Clamp(Temperature, -100, 100);
            Contrast = Math.Clamp(Contrast, -100, 100);
            GradientAngle = __FixAngle(GradientAngle);
            ShadowAngle = __FixAngle(ShadowAngle);
            GlowAngle = __FixAngle(GlowAngle);
            ShadowDepth = __Clamp(ShadowDepth, 0, 100, 50);
            GlowDepth = __Clamp(GlowDepth, 0, 100, 40);
            ShadowOpacity = __Clamp(ShadowOpacity, 0, 100, 70);
            GlowOpacity = __Clamp(GlowOpacity, 0, 100, 55);
            EffectSize = __Clamp(EffectSize, MinEffectSize, MaxEffectSize, 100);
            UiScale = __Clamp(UiScale, MinUiScale, MaxUiScale, 100);

            // مرحلة تصحيح نمط التاثير
            if (!Enum.IsDefined(typeof(enEffectMode), Effect)) Effect = enEffectMode.Shadow;
        }

        /// <summary>
        /// يحول نص سداسي الى لون
        /// </summary>
        /// <param name="hex">
        /// النص بصيغة
        /// #RRGGBB
        /// </param>
        /// <returns>
        /// اللون او الاسود اذا كان النص غير صالح
        /// </returns>
        public static Color ParseColor(string hex)
        {
            return TryParseColor(hex, out Color color) ? color : Colors.Black;
        }

        /// <summary>
        /// يحاول تحويل نص سداسي الى لون
        /// </summary>
        /// <param name="hex">
        /// النص بصيغة
        /// #RRGGBB
        /// او
        /// #AARRGGBB
        /// </param>
        /// <param name="color">
        /// اللون الناتج
        /// </param>
        /// <returns>
        /// صحيح عند النجاح
        /// </returns>
        public static bool TryParseColor(string hex, out Color color)
        {
            color = Colors.Black;

            // نص فارغ لا يحول
            if (string.IsNullOrWhiteSpace(hex)) return false;

            string text = hex.Trim().TrimStart('#');

            // طول غير مدعوم
            if (text.Length != 6 && text.Length != 8) return false;

            // قراءة الارقام السداسية
            if (!uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value)) return false;

            // ستة ارقام تعني بدون شفافية
            if (text.Length == 6) value |= 0xFF000000;

            color = Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }

        /// <summary>
        /// يحول لونا الى نص سداسي
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <returns>
        /// النص بصيغة
        /// #RRGGBB
        /// </returns>
        public static string ToHex(Color color)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        #endregion

        #region ------------------( دوال خاصة )------------------

        /// <summary>
        /// يعيد النص اذا كان لونا صالحا والا يعيد البديل
        /// </summary>
        /// <param name="value">
        /// النص المقروء
        /// </param>
        /// <param name="fallback">
        /// القيمة البديلة
        /// </param>
        /// <returns>
        /// لون صالح بصيغة سداسية
        /// </returns>
        private static string __FixColor(string value, string fallback)
        {
            return TryParseColor(value, out Color color) ? ToHex(color) : fallback;
        }

        /// <summary>
        /// يحصر الزاوية بين صفر وثلاثمئة وستين
        /// </summary>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        /// <returns>
        /// الزاوية بعد التصحيح
        /// </returns>
        private static double __FixAngle(double angle)
        {
            // قيمة غير رقمية
            if (double.IsNaN(angle) || double.IsInfinity(angle)) return 0;

            double result = angle % 360;
            return result < 0 ? result + 360 : result;
        }

        /// <summary>
        /// يحصر قيمة بين حدين ويعيد البديل اذا كانت غير رقمية
        /// </summary>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <param name="min">
        /// الحد الادنى
        /// </param>
        /// <param name="max">
        /// الحد الاعلى
        /// </param>
        /// <param name="fallback">
        /// القيمة البديلة
        /// </param>
        /// <returns>
        /// القيمة بعد الحصر
        /// </returns>
        private static double __Clamp(double value, double min, double max, double fallback)
        {
            // قيمة غير رقمية
            if (double.IsNaN(value) || double.IsInfinity(value)) return fallback;

            return Math.Clamp(value, min, max);
        }

        #endregion
    }

    #endregion
}
