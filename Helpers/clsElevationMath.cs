// ============================================================
// الملف رياضيات الظل والتوهج
// الدور الحسابات البحتة التي يعتمد عليها رسم الظل والتوهج
//   نموذج التاثير الواحد الذي يصف اللون والقوة والتمويه والازاحة
//   حل طبقات شفافة متراكبة تعطي ظلا غاوسيا ناعما
//   تحويل زاوية الدائرة الى ازاحة افقية ورأسية
// فكرة الحل
// الظل الحقيقي المموه يتبع منحنى غاوسيا عند حافة الشكل
// فيقسم المسافة حول الحافة الى طبقات متراكبة كل واحدة مستطيل دائري اكبر قليلا
// ثم تحسب شفافية كل طبقة بحيث تتطابق الشفافية الكلية بعد التراكب مع المنحنى
// وكلما زادت الطبقات كان الظل اشد نعومة
// هذا الاسلوب يرسم مرة واحدة ولا يعيد الحساب عند التمرير بعكس تأثير التمويه الجاهز
// ============================================================
using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( نموذج تاثير واحد )=============================

    /// <summary>
    /// وصف تاثير واحد من ظل او توهج
    /// </summary>
    public sealed class dtoElevationPass
    {
        /// <summary>
        /// لون التاثير
        /// </summary>
        public Color Color;

        /// <summary>
        /// الشفافية القصوى داخل الشكل من صفر الى واحد
        /// </summary>
        public double Peak;

        /// <summary>
        /// نصف قطر التمويه بالبكسل
        /// </summary>
        public double Blur;

        /// <summary>
        /// مقدار تكبير الشكل قبل التمويه وقد يكون سالبا
        /// </summary>
        public double Spread;

        /// <summary>
        /// الازاحة الافقية
        /// </summary>
        public double OffsetX;

        /// <summary>
        /// الازاحة الرأسية
        /// </summary>
        public double OffsetY;
    }

    /// <summary>
    /// طبقة واحدة من طبقات الظل
    /// </summary>
    public struct dtoElevationLayer
    {
        /// <summary>
        /// مقدار تكبير المستطيل بالبكسل وقد يكون سالبا فيصغر
        /// </summary>
        public double Inflate;

        /// <summary>
        /// شفافية الطبقة
        /// </summary>
        public double Opacity;
    }

    #endregion

    #region =============================( فئة رياضيات الظل )=============================

    /// <summary>
    /// فئة ساكنة تحسب طبقات الظل
    /// </summary>
    public static class clsElevationMath
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اقصى مدى للظل للخارج بوحدات الانحراف المعياري
        /// </summary>
        public const double OutwardSigmas = 2.6;

        /// <summary>
        /// اقصى مدى للظل للداخل بوحدات الانحراف المعياري
        /// </summary>
        public const double InwardSigmas = 2.2;

        /// <summary>
        /// ادنى عدد للطبقات
        /// </summary>
        private const int __MinLayers = 14;

        /// <summary>
        /// اعلى عدد للطبقات
        /// </summary>
        private const int __MaxLayers = 44;

        /// <summary>
        /// عدد الطبقات لكل وحدة من الشفافية القصوى
        /// بهذا القدر لا تتجاوز شفافية الطبقة الواحدة سبعة اجزاء من الف تقريبا
        /// </summary>
        private const double __LayersPerUnitPeak = 140;

        #endregion

        #region ------------------( الدوال الرياضية )------------------

        /// <summary>
        /// دالة الخطأ التكميلية
        /// بتقريب دقته افضل من جزء من عشرة ملايين
        /// </summary>
        /// <param name="x">
        /// القيمة
        /// </param>
        /// <returns>
        /// قيمة الدالة من صفر الى اثنين
        /// </returns>
        public static double Erfc(double x)
        {
            double z = Math.Abs(x);
            double t = 1.0 / (1.0 + 0.5 * z);

            // كثير حدود تشيبيشيف لدالة الخطأ التكميلية
            double poly = -z * z - 1.26551223 + t * (1.00002368 + t * (0.37409196 + t * (0.09678418 +
                          t * (-0.18628806 + t * (0.27886807 + t * (-1.13520398 + t * (1.48851587 +
                          t * (-0.82215223 + t * 0.17087277))))))));
            double result = t * Math.Exp(poly);

            // الدالة تقبل القيم السالبة بالانعكاس
            return x >= 0 ? result : 2.0 - result;
        }

        /// <summary>
        /// يحول زاوية الدائرة الى ازاحة افقية ورأسية
        /// </summary>
        /// <param name="angle">
        /// الزاوية صفر للاعلى ومئة وثمانون للاسفل وتزداد مع عقارب الساعة
        /// </param>
        /// <param name="distance">
        /// طول الازاحة
        /// </param>
        /// <param name="dx">
        /// الازاحة الافقية موجبة نحو اليمين المرئي
        /// </param>
        /// <param name="dy">
        /// الازاحة الرأسية موجبة نحو الاسفل
        /// </param>
        public static void DirectionOffset(double angle, double distance, out double dx, out double dy)
        {
            double rad = angle * Math.PI / 180.0;
            dx = Math.Sin(rad) * distance;
            dy = -Math.Cos(rad) * distance;
        }

        /// <summary>
        /// يحسب اقصى مدى مرئي للتاثير خارج حدود الشكل
        /// </summary>
        /// <param name="pass">
        /// التاثير
        /// </param>
        /// <param name="left">
        /// المدى نحو اليسار المرئي
        /// </param>
        /// <param name="top">
        /// المدى نحو الاعلى
        /// </param>
        /// <param name="right">
        /// المدى نحو اليمين المرئي
        /// </param>
        /// <param name="bottom">
        /// المدى نحو الاسفل
        /// </param>
        public static void Extent(dtoElevationPass pass, out double left, out double top, out double right, out double bottom)
        {
            // المدى المرئي يساوي اثنين وخمس الانحراف المعياري
            double reach = Math.Max(0, pass.Blur / 2 * 2.2 + Math.Max(0, pass.Spread));

            left = Math.Max(0, reach - pass.OffsetX);
            right = Math.Max(0, reach + pass.OffsetX);
            top = Math.Max(0, reach - pass.OffsetY);
            bottom = Math.Max(0, reach + pass.OffsetY);
        }

        #endregion

        #region ------------------( حل الطبقات )------------------

        /// <summary>
        /// يحل طبقات شفافة متراكبة تقارب ظلا غاوسيا
        /// الطبقات مرتبة من الاكبر الى الاصغر
        /// طريقة الحل ان كل طبقة تضيف نفس القدر من الشفافية الكلية
        /// فتوضع حافات الطبقات عند مواضع يبلغ فيها منحنى الظل مضاعفات هذا القدر
        /// فتتكثف الطبقات حيث ينحدر المنحنى بشدة وتتباعد في الاطراف الهادئة
        /// وبهذا لا تزيد قفزة اللون بين طبقتين عن درجة او درجتين مهما كان حجم الظل
        /// </summary>
        /// <param name="blur">
        /// نصف قطر التمويه والانحراف المعياري هو نصفه
        /// </param>
        /// <param name="peak">
        /// الشفافية القصوى داخل الشكل
        /// </param>
        /// <param name="maxInward">
        /// اقصى عمق مسموح للداخل ويساوي نصف اصغر ضلع للمستطيل
        /// </param>
        /// <returns>
        /// الطبقات من الاكبر الى الاصغر
        /// </returns>
        public static dtoElevationLayer[] SolveLayers(double blur, double peak, double maxInward)
        {
            peak = Math.Clamp(peak, 0, 1);

            // لا شفافية لا طبقات
            if (peak <= 0.0005) return Array.Empty<dtoElevationLayer>();

            double sigma = blur / 2.0;

            // تمويه شبه معدوم يرسم بطبقة واحدة حادة
            if (sigma < 0.4) return new[] { new dtoElevationLayer { Inflate = 0, Opacity = peak } };

            int count = Math.Clamp((int)Math.Round(peak * __LayersPerUnitPeak), __MinLayers, __MaxLayers);
            double sqrt2Sigma = Math.Sqrt(2.0) * sigma;
            double inwardLimit = Math.Max(0, maxInward);

            var layers = new dtoElevationLayer[count];
            double previousTotal = 0;

            for (int i = 1; i <= count; i++)
            {
                // حافة الطبقة حيث يبلغ المنحنى القدر المطلوب في منتصف الشريط
                double fraction = (i - 0.5) / count;
                double edge = InverseHalfErfc(fraction) * sqrt2Sigma;
                edge = Math.Max(edge, -inwardLimit);

                // الشفافية الكلية بعد هذه الطبقة
                double total = peak * i / count;

                // التراكب المتعدد يعطي شفافية كلية واحد ناقص حاصل ضرب المتممات
                double opacity = 1.0 - (1.0 - total) / (1.0 - previousTotal);

                layers[i - 1] = new dtoElevationLayer { Inflate = edge, Opacity = Math.Max(0, opacity) };
                previousTotal = total;
            }

            return layers;
        }

        /// <summary>
        /// يحل المعادلة
        /// نصف الدالة التكميلية للخطأ يساوي نسبة معطاة
        /// بالتنصيف لان الدالة متناقصة
        /// </summary>
        /// <param name="fraction">
        /// النسبة من صفر الى واحد
        /// </param>
        /// <returns>
        /// قيمة المتغير
        /// </returns>
        public static double InverseHalfErfc(double fraction)
        {
            double lo = -6, hi = 6;

            // الدالة متناقصة فاذا كانت القيمة عند المنتصف اكبر من المطلوب نتحرك لليمين
            for (int i = 0; i < 48; i++)
            {
                double mid = (lo + hi) / 2;
                if (0.5 * Erfc(mid) > fraction) lo = mid; else hi = mid;
            }

            return (lo + hi) / 2;
        }

        /// <summary>
        /// يحسب الشفافية الكلية بعد تراكب الطبقات عند مسافة معينة من حافة الشكل
        /// يستعمل للتحقق من دقة الحل
        /// </summary>
        /// <param name="layers">
        /// الطبقات من الاكبر الى الاصغر
        /// </param>
        /// <param name="distance">
        /// المسافة من الحافة وموجبة للخارج
        /// </param>
        /// <returns>
        /// الشفافية الكلية
        /// </returns>
        public static double CompositeAt(IList<dtoElevationLayer> layers, double distance)
        {
            double remaining = 1.0;

            // الطبقة تؤثر اذا كانت تغطي النقطة اي حافتها اكبر او تساوي المسافة
            foreach (dtoElevationLayer layer in layers)
                if (layer.Inflate >= distance) remaining *= 1.0 - layer.Opacity;

            return 1.0 - remaining;
        }

        #endregion
    }

    #endregion
}
