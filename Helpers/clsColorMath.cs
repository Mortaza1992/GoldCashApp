// ============================================================
// الملف حسابات الالوان
// الدور دوال رياضية بحتة لمعالجة الالوان دون اي اعتماد على الواجهة
//   التحويل بين الفضاءات اللونية
//   RGB
//   HSL
//   HSV
//   OKLab
//   مزج لونين بشكل متجانس بصريا
//   تعديل السطوع وحرارة اللون والتباين
//   صبغ الالوان المحايدة بدرجة لون الثيم
//   اختيار لون النص المناسب فوق لون الخلفية
// لماذا
// OKLab
// لان المزج فيه يعطي انتقالات ناعمة بدون المنطقة الرمادية الباهتة
// التي تظهر عند المزج المباشر في
// sRGB
// وهذا اساس تحسين جودة التدرج اللوني
// ============================================================
using System;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة حسابات الالوان )=============================

    /// <summary>
    /// فئة ساكنة تحتوي دوال معالجة الالوان
    /// </summary>
    public static class clsColorMath
    {
        #region ------------------( التحويل بين الخطي و sRGB )------------------

        /// <summary>
        /// يحول قناة
        /// sRGB
        /// الى قيمة خطية
        /// </summary>
        /// <param name="value">
        /// القناة من صفر الى مئتين وخمسة وخمسين
        /// </param>
        /// <returns>
        /// القيمة الخطية من صفر الى واحد
        /// </returns>
        private static double __ToLinear(double value)
        {
            double c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        /// <summary>
        /// يحول قيمة خطية الى قناة
        /// sRGB
        /// </summary>
        /// <param name="value">
        /// القيمة الخطية
        /// </param>
        /// <returns>
        /// القناة من صفر الى مئتين وخمسة وخمسين
        /// </returns>
        private static double __FromLinear(double value)
        {
            double c = value <= 0.0031308 ? value * 12.92 : 1.055 * Math.Pow(value, 1.0 / 2.4) - 0.055;
            return c * 255.0;
        }

        /// <summary>
        /// يحصر قيمة بين صفر وواحد
        /// </summary>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <returns>
        /// القيمة بعد الحصر
        /// </returns>
        private static double __Unit(double value)
        {
            return value < 0 ? 0 : (value > 1 ? 1 : value);
        }

        /// <summary>
        /// يحول قيمة حقيقية الى بايت بعد التقريب والحصر
        /// </summary>
        /// <param name="value">
        /// القيمة من صفر الى مئتين وخمسة وخمسين
        /// </param>
        /// <returns>
        /// البايت
        /// </returns>
        private static byte __ToByte(double value)
        {
            return (byte)Math.Clamp((int)Math.Round(value), 0, 255);
        }

        #endregion

        #region ------------------( فضاء OKLab )------------------

        /// <summary>
        /// يحول لونا الى فضاء
        /// OKLab
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <param name="L">
        /// الاضاءة من صفر الى واحد
        /// </param>
        /// <param name="a">
        /// المحور الاخضر الاحمر
        /// </param>
        /// <param name="b">
        /// المحور الازرق الاصفر
        /// </param>
        public static void ToOklab(Color color, out double L, out double a, out double b)
        {
            double r = __ToLinear(color.R);
            double g = __ToLinear(color.G);
            double bl = __ToLinear(color.B);

            // مرحلة التحويل الى فضاء المخاريط
            double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * bl);
            double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * bl);
            double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * bl);

            L = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
            a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
            b = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        }

        /// <summary>
        /// يحاول تحويل قيم
        /// OKLab
        /// الى قنوات خطية داخل نطاق
        /// sRGB
        /// </summary>
        /// <param name="L">
        /// الاضاءة
        /// </param>
        /// <param name="a">
        /// المحور الاخضر الاحمر
        /// </param>
        /// <param name="b">
        /// المحور الازرق الاصفر
        /// </param>
        /// <param name="r">
        /// القناة الحمراء الخطية
        /// </param>
        /// <param name="g">
        /// القناة الخضراء الخطية
        /// </param>
        /// <param name="bl">
        /// القناة الزرقاء الخطية
        /// </param>
        /// <returns>
        /// صحيح اذا كانت كل القنوات داخل النطاق
        /// </returns>
        private static bool __OklabToLinear(double L, double a, double b, out double r, out double g, out double bl)
        {
            double l_ = L + 0.3963377774 * a + 0.2158037573 * b;
            double m_ = L - 0.1055613458 * a - 0.0638541728 * b;
            double s_ = L - 0.0894841775 * a - 1.2914855480 * b;

            double l = l_ * l_ * l_;
            double m = m_ * m_ * m_;
            double s = s_ * s_ * s_;

            r = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
            g = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
            bl = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;

            const double eps = 0.0005;
            return r >= -eps && r <= 1 + eps && g >= -eps && g <= 1 + eps && bl >= -eps && bl <= 1 + eps;
        }

        /// <summary>
        /// يحول قيم
        /// OKLab
        /// الى لون مع تقليص التشبع تلقائيا اذا خرج اللون عن نطاق الشاشة
        /// </summary>
        /// <param name="L">
        /// الاضاءة
        /// </param>
        /// <param name="a">
        /// المحور الاخضر الاحمر
        /// </param>
        /// <param name="b">
        /// المحور الازرق الاصفر
        /// </param>
        /// <param name="alpha">
        /// الشفافية
        /// </param>
        /// <returns>
        /// اللون
        /// </returns>
        public static Color FromOklab(double L, double a, double b, byte alpha = 255)
        {
            L = __Unit(L);

            // مرحلة الحالة العادية اللون داخل النطاق
            if (!__OklabToLinear(L, a, b, out double r, out double g, out double bl))
            {
                // مرحلة تقليص التشبع بالتنصيف مع ثبات الاضاءة ودرجة اللون
                double lo = 0, hi = 1;
                for (int i = 0; i < 16; i++)
                {
                    double mid = (lo + hi) / 2;
                    if (__OklabToLinear(L, a * mid, b * mid, out _, out _, out _)) lo = mid; else hi = mid;
                }

                __OklabToLinear(L, a * lo, b * lo, out r, out g, out bl);
            }

            return Color.FromArgb(alpha,
                __ToByte(__FromLinear(__Unit(r))),
                __ToByte(__FromLinear(__Unit(g))),
                __ToByte(__FromLinear(__Unit(bl))));
        }

        /// <summary>
        /// يمزج لونين في فضاء
        /// OKLab
        /// </summary>
        /// <param name="from">
        /// اللون الاول
        /// </param>
        /// <param name="to">
        /// اللون الثاني
        /// </param>
        /// <param name="t">
        /// نسبة المزج من صفر الى واحد
        /// </param>
        /// <returns>
        /// اللون الممزوج
        /// </returns>
        public static Color Mix(Color from, Color to, double t)
        {
            t = __Unit(t);

            // حالتان حديتان لا تحتاجان حسابا
            if (t <= 0) return from;
            if (t >= 1) return to;

            ToOklab(from, out double l1, out double a1, out double b1);
            ToOklab(to, out double l2, out double a2, out double b2);

            byte alpha = __ToByte(from.A + (to.A - from.A) * t);
            return FromOklab(l1 + (l2 - l1) * t, a1 + (a2 - a1) * t, b1 + (b2 - b1) * t, alpha);
        }

        #endregion

        #region ------------------( فضاءا HSL و HSV )------------------

        /// <summary>
        /// يحول لونا الى
        /// HSL
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <param name="h">
        /// درجة اللون من صفر الى ثلاثمئة وستين
        /// </param>
        /// <param name="s">
        /// التشبع من صفر الى واحد
        /// </param>
        /// <param name="l">
        /// الاضاءة من صفر الى واحد
        /// </param>
        public static void ToHsl(Color color, out double h, out double s, out double l)
        {
            double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;

            l = (max + min) / 2;
            h = __Hue(r, g, b, max, d);

            // لون رمادي بلا تشبع
            s = d < 1e-9 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        }

        /// <summary>
        /// يحول
        /// HSL
        /// الى لون
        /// </summary>
        /// <param name="h">
        /// درجة اللون
        /// </param>
        /// <param name="s">
        /// التشبع
        /// </param>
        /// <param name="l">
        /// الاضاءة
        /// </param>
        /// <param name="alpha">
        /// الشفافية
        /// </param>
        /// <returns>
        /// اللون
        /// </returns>
        public static Color FromHsl(double h, double s, double l, byte alpha = 255)
        {
            s = __Unit(s);
            l = __Unit(l);
            double c = (1 - Math.Abs(2 * l - 1)) * s;
            double m = l - c / 2;
            return __FromHueChroma(h, c, m, alpha);
        }

        /// <summary>
        /// يحول لونا الى
        /// HSV
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <param name="h">
        /// درجة اللون من صفر الى ثلاثمئة وستين
        /// </param>
        /// <param name="s">
        /// التشبع من صفر الى واحد
        /// </param>
        /// <param name="v">
        /// القيمة من صفر الى واحد
        /// </param>
        public static void ToHsv(Color color, out double h, out double s, out double v)
        {
            double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;

            v = max;
            h = __Hue(r, g, b, max, d);
            s = max < 1e-9 ? 0 : d / max;
        }

        /// <summary>
        /// يحول
        /// HSV
        /// الى لون
        /// </summary>
        /// <param name="h">
        /// درجة اللون
        /// </param>
        /// <param name="s">
        /// التشبع
        /// </param>
        /// <param name="v">
        /// القيمة
        /// </param>
        /// <param name="alpha">
        /// الشفافية
        /// </param>
        /// <returns>
        /// اللون
        /// </returns>
        public static Color FromHsv(double h, double s, double v, byte alpha = 255)
        {
            s = __Unit(s);
            v = __Unit(v);
            double c = v * s;
            double m = v - c;
            return __FromHueChroma(h, c, m, alpha);
        }

        /// <summary>
        /// يحسب درجة اللون من قنوات
        /// RGB
        /// </summary>
        /// <param name="r">
        /// الاحمر
        /// </param>
        /// <param name="g">
        /// الاخضر
        /// </param>
        /// <param name="b">
        /// الازرق
        /// </param>
        /// <param name="max">
        /// اكبر قناة
        /// </param>
        /// <param name="d">
        /// الفرق بين اكبر قناة واصغرها
        /// </param>
        /// <returns>
        /// درجة اللون من صفر الى ثلاثمئة وستين
        /// </returns>
        private static double __Hue(double r, double g, double b, double max, double d)
        {
            // لون رمادي لا درجة له
            if (d < 1e-9) return 0;

            double h;
            if (max == r) h = ((g - b) / d) % 6;
            else if (max == g) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;

            h *= 60;
            return h < 0 ? h + 360 : h;
        }

        /// <summary>
        /// يبني لونا من درجة اللون والتشبع الكلي والازاحة
        /// </summary>
        /// <param name="h">
        /// درجة اللون
        /// </param>
        /// <param name="c">
        /// قيمة التشبع الكلي
        /// </param>
        /// <param name="m">
        /// الازاحة المضافة لكل القنوات
        /// </param>
        /// <param name="alpha">
        /// الشفافية
        /// </param>
        /// <returns>
        /// اللون
        /// </returns>
        private static Color __FromHueChroma(double h, double c, double m, byte alpha)
        {
            h %= 360;
            if (h < 0) h += 360;

            double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            double r, g, b;

            // اختيار القطاع اللوني الستة
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }

            return Color.FromArgb(alpha, __ToByte((r + m) * 255), __ToByte((g + m) * 255), __ToByte((b + m) * 255));
        }

        #endregion

        #region ------------------( تعديل الالوان )------------------

        /// <summary>
        /// يعدل سطوع لون وحرارته وتباينه
        /// القيم الثلاث صفر تعيد اللون كما هو
        /// </summary>
        /// <param name="color">
        /// اللون الاصلي
        /// </param>
        /// <param name="brightness">
        /// السطوع من سالب مئة الى موجب مئة
        /// </param>
        /// <param name="temperature">
        /// الحرارة من سالب مئة بارد الى موجب مئة دافئ
        /// </param>
        /// <param name="contrast">
        /// التباين من سالب مئة الى موجب مئة
        /// </param>
        /// <returns>
        /// اللون بعد التعديل
        /// </returns>
        public static Color Adjust(Color color, int brightness, int temperature, int contrast)
        {
            // لا تعديل مطلوب
            if (brightness == 0 && temperature == 0 && contrast == 0) return color;

            ToOklab(color, out double L, out double a, out double b);

            // مرحلة الحرارة ازاحة نحو الاحمر والاصفر للدفء ونحو الازرق للبرودة
            if (temperature != 0)
            {
                double t = Math.Clamp(temperature, -100, 100) / 100.0;
                a += 0.035 * t;
                b += 0.075 * t;
            }

            // مرحلة التباين توسيع الاضاءة والتشبع حول نقطة وسطى
            if (contrast != 0)
            {
                double k = Math.Clamp(contrast, -100, 100) / 100.0;
                L = 0.62 + (L - 0.62) * (1 + k * 0.9);
                double chroma = 1 + 0.6 * k;
                a *= chroma;
                b *= chroma;
            }

            // مرحلة السطوع ازاحة الاضاءة نحو الابيض او الاسود
            if (brightness != 0)
            {
                double k = Math.Clamp(brightness, -100, 100) / 100.0;
                L = k > 0 ? L + (1 - L) * k * 0.75 : L + L * k * 0.75;
            }

            return FromOklab(L, a, b, color.A);
        }

        /// <summary>
        /// يصبغ لونا محايدا بدرجة لون الثيم مع الحفاظ على اضاءته
        /// </summary>
        /// <param name="neutral">
        /// اللون المحايد الاصلي
        /// </param>
        /// <param name="hue">
        /// درجة لون الثيم
        /// </param>
        /// <param name="saturationScale">
        /// معامل ضرب تشبع اللون الاصلي
        /// </param>
        /// <returns>
        /// اللون بعد الصبغ
        /// </returns>
        public static Color Tint(Color neutral, double hue, double saturationScale)
        {
            ToHsl(neutral, out _, out double s, out double l);
            return FromHsl(hue, s * saturationScale, l, neutral.A);
        }

        /// <summary>
        /// يعيد لونا بشفافية جديدة
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <param name="alpha">
        /// الشفافية الجديدة
        /// </param>
        /// <returns>
        /// اللون بالشفافية الجديدة
        /// </returns>
        public static Color WithAlpha(Color color, byte alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        /// <summary>
        /// يحسب السطوع النسبي للون بحسب معيار
        /// WCAG
        /// </summary>
        /// <param name="color">
        /// اللون
        /// </param>
        /// <returns>
        /// السطوع من صفر الى واحد
        /// </returns>
        public static double Luminance(Color color)
        {
            return 0.2126 * __ToLinear(color.R) + 0.7152 * __ToLinear(color.G) + 0.0722 * __ToLinear(color.B);
        }

        /// <summary>
        /// يختار لون نص مقروء فوق لون خلفية
        /// </summary>
        /// <param name="background">
        /// لون الخلفية
        /// </param>
        /// <returns>
        /// ابيض فوق الالوان الغامقة واسود مائل للزرقة فوق الفاتحة جدا
        /// </returns>
        public static Color OnColor(Color background)
        {
            // الحد الفاصل مضبوط بحيث تبقى الازرار الزرقاء والخضراء المعتادة بنص ابيض
            return Luminance(background) > 0.46 ? Color.FromRgb(0x14, 0x1B, 0x34) : Colors.White;
        }

        /// <summary>
        /// دالة تنعيم تجعل بداية الانتقال ونهايته تدريجيتين
        /// </summary>
        /// <param name="t">
        /// القيمة من صفر الى واحد
        /// </param>
        /// <returns>
        /// القيمة بعد التنعيم الجزئي
        /// </returns>
        public static double Ease(double t)
        {
            t = __Unit(t);
            double smooth = t * t * (3 - 2 * t);

            // مزج جزئي مع الخطي حتى لا يصبح الانتقال في الوسط حادا
            return t + 0.65 * (smooth - t);
        }

        #endregion
    }

    #endregion
}
