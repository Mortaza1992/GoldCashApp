// ============================================================
// الملف دائرة تحديد الاتجاه
// الدور اختيار زاوية بسحب مقبض على محيط دائرة
//   الزاوية صفر تعني الاعلى وتزداد مع عقارب الساعة حتى ثلاثمئة وتسع وخمسين
//   الضغط على اي نقطة في الدائرة ينقل المقبض اليها
//   الضغط مع مفتاح
//   Shift
//   يثبت الزاوية على مضاعفات الخمس عشرة درجة
//   عجلة الفأرة تغير الزاوية بخمس درجات
// الحدث
//   يطلق الحدث
//   AngleChanged
//   عند تغيير المستخدم فقط ولا يطلقه تغيير الخاصية من الكود
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GoldCashApp.UserControls
{
    #region =============================( دائرة الاتجاه )=============================

    /// <summary>
    /// عنصر لاختيار زاوية من صفر الى ثلاثمئة وتسع وخمسين
    /// </summary>
    public partial class ucAngleDial : UserControl
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// طول اليد من المركز الى مركز المقبض
        /// </summary>
        private const double __HandLength = 47;

        /// <summary>
        /// الحجم الاساسي للدائرة
        /// </summary>
        private const double __Size = 132;

        #endregion

        #region ------------------( خصائص التبعية )------------------

        /// <summary>
        /// الزاوية بالدرجات
        /// </summary>
        public static readonly DependencyProperty AngleProperty =
            DependencyProperty.Register(nameof(Angle), typeof(double), typeof(ucAngleDial),
                new FrameworkPropertyMetadata(180.0, (d, e) => ((ucAngleDial)d).__Refresh()));

        /// <summary>
        /// الزاوية بالدرجات من صفر الى ثلاثمئة وتسع وخمسين
        /// </summary>
        public double Angle
        {
            get => (double)GetValue(AngleProperty);
            set => SetValue(AngleProperty, __Wrap(value));
        }

        /// <summary>
        /// يحدث عندما يغير المستخدم الزاوية
        /// </summary>
        public event EventHandler<double> AngleChanged;

        #endregion

        #region ------------------( الانشاء )------------------

        /// <summary>
        /// ينشئ الدائرة ويرسم علامات الدرجات
        /// </summary>
        public ucAngleDial()
        {
            InitializeComponent();
            __DrawTicks();
            __Refresh();
        }

        #endregion

        #region ------------------( الفأرة )------------------

        /// <summary>
        /// بدء السحب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Host_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            host.CaptureMouse();
            __SetFromPoint(e.GetPosition(host));
            e.Handled = true;
        }

        /// <summary>
        /// متابعة السحب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Host_MouseMove(object sender, MouseEventArgs e)
        {
            // لا سحب جار
            if (!host.IsMouseCaptured) return;

            __SetFromPoint(e.GetPosition(host));
        }

        /// <summary>
        /// انتهاء السحب
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الفأرة
        /// </param>
        private void Host_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            host.ReleaseMouseCapture();
        }

        /// <summary>
        /// عجلة الفأرة تحرك الزاوية بخمس درجات
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات العجلة
        /// </param>
        private void Dial_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            // الاتجاه مع عقارب الساعة عند الدوران للاعلى
            double step = e.Delta > 0 ? 5 : -5;
            Angle = Math.Round(Angle / 5) * 5 + step;
            AngleChanged?.Invoke(this, Angle);
            e.Handled = true;
        }

        /// <summary>
        /// يحسب الزاوية من موضع الفأرة بالنسبة لمركز الدائرة
        /// </summary>
        /// <param name="position">
        /// موضع الفأرة داخل الدائرة
        /// </param>
        private void __SetFromPoint(Point position)
        {
            double dx = position.X - host.ActualWidth / 2;
            double dy = position.Y - host.ActualHeight / 2;

            // النقطة على المركز تماما لا اتجاه لها
            if (Math.Abs(dx) < 1 && Math.Abs(dy) < 1) return;

            // صفر للاعلى وتزداد مع عقارب الساعة
            double angle = Math.Atan2(dx, -dy) * 180.0 / Math.PI;
            angle = Math.Round(angle);

            // مفتاح التثبيت يقرب الى اقرب خمس عشرة درجة
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) angle = Math.Round(angle / 15) * 15;

            Angle = angle;
            AngleChanged?.Invoke(this, Angle);
        }

        #endregion

        #region ------------------( الرسم )------------------

        /// <summary>
        /// يحصر الزاوية بين صفر وثلاثمئة وستين
        /// </summary>
        /// <param name="angle">
        /// الزاوية
        /// </param>
        /// <returns>
        /// الزاوية بعد الحصر
        /// </returns>
        private static double __Wrap(double angle)
        {
            // قيمة غير رقمية
            if (double.IsNaN(angle) || double.IsInfinity(angle)) return 0;

            double result = angle % 360;
            return result < 0 ? result + 360 : result;
        }

        /// <summary>
        /// يرسم علامات الدرجات حول الدائرة
        /// </summary>
        private void __DrawTicks()
        {
            double center = __Size / 2;

            // علامة كل ثلاثين درجة والاتجاهات الاربعة اطول
            for (int i = 0; i < 12; i++)
            {
                double rad = i * 30 * Math.PI / 180.0;
                double outer = center - 6;
                double inner = outer - (i % 3 == 0 ? 9 : 5);

                var tick = new Line
                {
                    X1 = center + Math.Sin(rad) * inner,
                    Y1 = center - Math.Cos(rad) * inner,
                    X2 = center + Math.Sin(rad) * outer,
                    Y2 = center - Math.Cos(rad) * outer,
                    StrokeThickness = i % 3 == 0 ? 2 : 1.2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };

                // اللون بالمرجع الديناميكي ليتبع الثيم
                tick.SetResourceReference(Shape.StrokeProperty, "BrForegroundFaint");
                cvTicks.Children.Add(tick);
            }
        }

        /// <summary>
        /// يضع اليد والمقبض بحسب الزاوية الحالية
        /// </summary>
        private void __Refresh()
        {
            // العناصر لم تبن بعد
            if (hand == null) return;

            double center = __Size / 2;
            double rad = Angle * Math.PI / 180.0;
            double x = center + Math.Sin(rad) * __HandLength;
            double y = center - Math.Cos(rad) * __HandLength;

            hand.X1 = center;
            hand.Y1 = center;
            hand.X2 = x;
            hand.Y2 = y;

            Canvas.SetLeft(knob, x - knob.Width / 2);
            Canvas.SetTop(knob, y - knob.Height / 2);

            txtAngle.Text = Math.Round(Angle) + "°";
        }

        #endregion
    }

    #endregion
}
