// ============================================================
// الملف مصنع التدرجات اللونية
// الدور بناء تدرجات لونية عالية الجودة
//   اعادة تقسيم التدرج العادي الى نقاط كثيرة تمزج في فضاء
//   OKLab
//   بدل مزج
//   sRGB
//   المباشر
//   تنعيم بداية التدرج ونهايته حتى لا يظهر خط فاصل حاد
//   تحويل زاوية الدائرة الى نقطتي بداية ونهاية داخل مستطيل العنصر
//   تحديث تدرج موجود في مكانه دون انشاء كائن جديد
// الزاوية صفر تعني الاتجاه الى الاعلى وتزداد مع عقارب الساعة
// وفي الواجهات من اليمين لليسار تنعكس الاحداثية الافقية للفرشاة
// فيقلب المصنع الاحداثية الافقية عند الطلب حتى يطابق الاتجاه المرئي
// ============================================================
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( نقطة لونية )=============================

    /// <summary>
    /// نقطة لونية في تدرج
    /// </summary>
    public struct dtoGradientStop
    {
        /// <summary>
        /// موضع النقطة من صفر الى واحد
        /// </summary>
        public double Offset;

        /// <summary>
        /// لون النقطة
        /// </summary>
        public Color Color;

        /// <summary>
        /// ينشئ نقطة لونية
        /// </summary>
        /// <param name="offset">
        /// الموضع
        /// </param>
        /// <param name="color">
        /// اللون
        /// </param>
        public dtoGradientStop(double offset, Color color)
        {
            Offset = offset;
            Color = color;
        }
    }

    #endregion

    #region =============================( فئة مصنع التدرجات )=============================

    /// <summary>
    /// فئة ساكنة تبني وتحدث التدرجات اللونية
    /// </summary>
    public static class clsGradientFactory
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// عدد نقاط التدرج بين لونين
        /// </summary>
        public const int DefaultSteps = 9;

        /// <summary>
        /// عدد الاقسام بين كل نقطتين في التدرجات متعددة النقاط
        /// </summary>
        private const int __SubSteps = 4;

        #endregion

        #region ------------------( النقاط والزاوية )------------------

        /// <summary>
        /// يحول زاوية الدائرة الى نقطتي بداية ونهاية نسبيتين الى مستطيل العنصر
        /// </summary>
        /// <param name="angle">
        /// الزاوية بالدرجات صفر للاعلى ومئة وثمانون للاسفل
        /// </param>
        /// <param name="mirrorX">
        /// صحيح اذا كان العنصر في واجهة من اليمين لليسار
        /// </param>
        /// <param name="sx">
        /// افقي البداية
        /// </param>
        /// <param name="sy">
        /// رأسي البداية
        /// </param>
        /// <param name="ex">
        /// افقي النهاية
        /// </param>
        /// <param name="ey">
        /// رأسي النهاية
        /// </param>
        public static void AnglePoints(double angle, bool mirrorX,
                                       out double sx, out double sy, out double ex, out double ey)
        {
            double rad = angle * Math.PI / 180.0;
            double dx = Math.Sin(rad);
            double dy = -Math.Cos(rad);

            // طول مسقط المربع على الاتجاه حتى تلمس نقطتا الطرفين الزاويتين الابعد
            double length = Math.Abs(dx) + Math.Abs(dy);

            sx = 0.5 - dx * length / 2;
            sy = 0.5 - dy * length / 2;
            ex = 0.5 + dx * length / 2;
            ey = 0.5 + dy * length / 2;

            // قلب المحور الافقي لتعويض انعكاس الفرشاة في الواجهات العربية
            if (mirrorX)
            {
                sx = 1 - sx;
                ex = 1 - ex;
            }
        }

        /// <summary>
        /// يبني نقاط تدرج منعم بين لونين
        /// </summary>
        /// <param name="from">
        /// لون البداية
        /// </param>
        /// <param name="to">
        /// لون النهاية
        /// </param>
        /// <param name="steps">
        /// عدد النقاط
        /// </param>
        /// <returns>
        /// قائمة النقاط مرتبة
        /// </returns>
        public static List<dtoGradientStop> EasedStops(Color from, Color to, int steps = DefaultSteps)
        {
            steps = Math.Max(2, steps);
            var list = new List<dtoGradientStop>(steps);

            // لونان متطابقان لا يحتاجان الا نقطتين
            if (from == to)
            {
                list.Add(new dtoGradientStop(0, from));
                list.Add(new dtoGradientStop(1, to));
                return list;
            }

            for (int i = 0; i < steps; i++)
            {
                double t = i / (double)(steps - 1);
                list.Add(new dtoGradientStop(t, clsColorMath.Mix(from, to, clsColorMath.Ease(t))));
            }

            return list;
        }

        /// <summary>
        /// يعيد تقسيم تدرج قائم الى نقاط اكثر بمزج
        /// OKLab
        /// </summary>
        /// <param name="source">
        /// نقاط التدرج الاصلية مرتبة
        /// </param>
        /// <returns>
        /// نقاط جديدة اكثر عددا واجود انتقالا
        /// </returns>
        public static List<dtoGradientStop> Resample(IList<dtoGradientStop> source)
        {
            // تدرج لونين فقط ينعم بالكامل
            if (source.Count == 2) return EasedStops(source[0].Color, source[1].Color);

            var list = new List<dtoGradientStop>();

            // تدرج النقطة الواحدة او الفارغ يبقى كما هو
            if (source.Count < 2)
            {
                list.AddRange(source);
                return list;
            }

            // التدرجات متعددة النقاط لا تنعم عند النقاط حتى لا تظهر شرائط
            for (int i = 0; i < source.Count - 1; i++)
            {
                dtoGradientStop a = source[i];
                dtoGradientStop b = source[i + 1];

                for (int k = 0; k < __SubSteps; k++)
                {
                    double t = k / (double)__SubSteps;
                    list.Add(new dtoGradientStop(a.Offset + (b.Offset - a.Offset) * t, clsColorMath.Mix(a.Color, b.Color, t)));
                }
            }

            list.Add(source[source.Count - 1]);
            return list;
        }

        /// <summary>
        /// يقرأ نقاط تدرج خطي
        /// </summary>
        /// <param name="brush">
        /// الفرشاة
        /// </param>
        /// <returns>
        /// النقاط مرتبة حسب الموضع
        /// </returns>
        public static List<dtoGradientStop> ReadStops(GradientBrush brush)
        {
            var list = new List<dtoGradientStop>();

            // قراءة كل نقطة
            foreach (GradientStop stop in brush.GradientStops)
                list.Add(new dtoGradientStop(stop.Offset, stop.Color));

            list.Sort((x, y) => x.Offset.CompareTo(y.Offset));
            return list;
        }

        #endregion

        #region ------------------( التطبيق على الفرشاة )------------------

        /// <summary>
        /// ينشئ فرشاة تدرج خطي جديدة من النقاط
        /// الفرشاة غير مجمدة وللمستدعي ان يجمدها
        /// </summary>
        /// <param name="stops">
        /// النقاط
        /// </param>
        /// <param name="angle">
        /// زاوية التدرج
        /// </param>
        /// <param name="mirrorX">
        /// قلب المحور الافقي
        /// </param>
        /// <returns>
        /// الفرشاة الجديدة
        /// </returns>
        public static LinearGradientBrush Create(IList<dtoGradientStop> stops, double angle, bool mirrorX)
        {
            var brush = new LinearGradientBrush();
            Fill(brush, stops, angle, mirrorX);
            return brush;
        }

        /// <summary>
        /// يحدث فرشاة تدرج في مكانها
        /// لا تستعمل على فرش موارد التطبيق لانها تجمد عند اول استعمال
        /// </summary>
        /// <param name="brush">
        /// الفرشاة المراد تحديثها
        /// </param>
        /// <param name="stops">
        /// النقاط الجديدة
        /// </param>
        /// <param name="angle">
        /// زاوية التدرج
        /// </param>
        /// <param name="mirrorX">
        /// قلب المحور الافقي
        /// </param>
        public static void Fill(LinearGradientBrush brush, IList<dtoGradientStop> stops, double angle, bool mirrorX)
        {
            AnglePoints(angle, mirrorX, out double sx, out double sy, out double ex, out double ey);

            var collection = new GradientStopCollection(stops.Count);
            foreach (dtoGradientStop stop in stops)
                collection.Add(new GradientStop(stop.Color, stop.Offset));

            // تحديث النقاط والاتجاه دفعة واحدة
            brush.StartPoint = new Point(sx, sy);
            brush.EndPoint = new Point(ex, ey);
            brush.GradientStops = collection;
        }

        /// <summary>
        /// يحدث فرشاة تدرج بين لونين بنقاط منعمة
        /// </summary>
        /// <param name="brush">
        /// الفرشاة
        /// </param>
        /// <param name="from">
        /// لون البداية
        /// </param>
        /// <param name="to">
        /// لون النهاية
        /// </param>
        /// <param name="angle">
        /// زاوية التدرج
        /// </param>
        /// <param name="mirrorX">
        /// قلب المحور الافقي
        /// </param>
        public static void Fill(LinearGradientBrush brush, Color from, Color to, double angle, bool mirrorX)
        {
            Fill(brush, EasedStops(from, to), angle, mirrorX);
        }

        #endregion
    }

    #endregion
}
