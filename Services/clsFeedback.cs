// ============================================================
// الملف تغذية الواجهة الراجعة
// الدور حركات قصيرة تعطي المستخدم احساسا فوريا بنتيجة فعله
// مثل اهتزاز الحقل عند ادخال قيمة خاطئة
// وكشف سطر الخطأ بانزلاق ناعم بدلا من ظهوره المفاجئ
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GoldCashApp.Services
{
    #region =============================( فئة التغذية الراجعة )=============================

    /// <summary>
    /// فئة ساكنة تحتوي حركات التنبيه القصيرة
    /// </summary>
    public static class clsFeedback
    {
        #region ------------------( الاهتزاز )------------------

        /// <summary>
        /// يهز عنصرا افقيا هزة قصيرة للتنبيه
        /// </summary>
        /// <param name="element">
        /// العنصر المراد هزه
        /// </param>
        public static void Shake(FrameworkElement element)
        {
            // لا يوجد عنصر
            if (element == null) return;

            var move = new TranslateTransform(0, 0);
            element.RenderTransform = move;

            // سلسلة ازاحات متناقصة تعطي حركة اهتزاز طبيعية
            var frames = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            double[] offsets = { 0, -9, 8, -6, 5, -3, 2, 0 };
            double time = 0;

            // اضافة كل ازاحة بزمن متزايد
            foreach (double offset in offsets)
            {
                frames.KeyFrames.Add(new EasingDoubleKeyFrame(offset, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(time)),
                    new SineEase { EasingMode = EasingMode.EaseInOut }));
                time += 55;
            }

            // تنظيف التحويل بعد انتهاء الاهتزاز
            frames.Completed += (_, __) => element.ClearValue(UIElement.RenderTransformProperty);

            move.BeginAnimation(TranslateTransform.XProperty, frames);
        }

        #endregion

        #region ------------------( دخول صفوف الجدول )------------------

        /// <summary>
        /// نافذة زمنية تسمح بتحريك الصفوف التي تحمل خلالها
        /// </summary>
        private static readonly DependencyProperty __RowWindowProperty =
            DependencyProperty.RegisterAttached("RowWindow", typeof(DateTime), typeof(clsFeedback),
                                                new PropertyMetadata(DateTime.MinValue));

        /// <summary>
        /// يحدد ان حدث تحميل الصفوف مربوط بالجدول
        /// </summary>
        private static readonly DependencyProperty __RowHookedProperty =
            DependencyProperty.RegisterAttached("RowHooked", typeof(bool), typeof(clsFeedback),
                                                new PropertyMetadata(false));

        /// <summary>
        /// يفعل انميشن دخول الصفوف للتحميل القادم فقط
        /// يجب استدعاؤه قبل تعيين مصدر البيانات للجدول
        /// وبعد النافذة الزمنية القصيرة لا تتحرك الصفوف عند التمرير
        /// فلا تزعج المستخدم اثناء القراءة
        /// </summary>
        /// <param name="grid">
        /// الجدول
        /// </param>
        public static void PlayRowEntrance(DataGrid grid)
        {
            // لا يوجد جدول
            if (grid == null) return;

            // ربط الحدث مرة واحدة فقط لكل جدول
            if (!(bool)grid.GetValue(__RowHookedProperty))
            {
                grid.LoadingRow += __OnLoadingRow;
                grid.SetValue(__RowHookedProperty, true);
            }

            grid.SetValue(__RowWindowProperty, DateTime.UtcNow.AddMilliseconds(500));
        }

        /// <summary>
        /// يحرك صفا عند تحميله اذا كانت النافذة الزمنية مفتوحة
        /// </summary>
        /// <param name="sender">
        /// الجدول
        /// </param>
        /// <param name="e">
        /// بيانات الصف
        /// </param>
        private static void __OnLoadingRow(object sender, DataGridRowEventArgs e)
        {
            var grid = (DataGrid)sender;

            // النافذة الزمنية انتهت فهذا تمرير عادي
            if (DateTime.UtcNow > (DateTime)grid.GetValue(__RowWindowProperty)) return;

            // الصفوف بعد الثامن لا تحرك لان اكثر الجدول خارج مجال الرؤية اصلا وتحريكها يثقل الواجهة بلا فائدة
            int rowIndex = Math.Max(e.Row.GetIndex(), 0);
            if (rowIndex >= 8) return;

            // ترتيب الصف يحدد تاخير بدايته
            var begin = TimeSpan.FromMilliseconds(rowIndex * 20);
            var duration = TimeSpan.FromMilliseconds(260);

            var move = new TranslateTransform(0, 0);
            e.Row.RenderTransform = move;

            var fade = new DoubleAnimation(0, 1, duration)
            {
                BeginTime = begin,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };

            var rise = new DoubleAnimation(8, 0, duration)
            {
                BeginTime = begin,
                EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };

            // تنظيف التحويل بعد الانتهاء
            rise.Completed += (_, __) => e.Row.ClearValue(UIElement.RenderTransformProperty);

            // قبل بدء التاخير يبقى الصف مخفيا حتى لا يومض
            e.Row.Opacity = 0;
            fade.Completed += (_, __) => e.Row.ClearValue(UIElement.OpacityProperty);

            e.Row.BeginAnimation(UIElement.OpacityProperty, fade);
            move.BeginAnimation(TranslateTransform.YProperty, rise);
        }

        #endregion

        #region ------------------( كشف العناصر )------------------

        /// <summary>
        /// يكشف عنصرا بانزلاق من الاعلى وتلاش
        /// يستخدم لسطر رسالة الخطأ داخل النوافذ
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        public static void Reveal(FrameworkElement element)
        {
            // لا يوجد عنصر
            if (element == null) return;

            element.Visibility = Visibility.Visible;

            var move = new TranslateTransform(0, 0);
            element.RenderTransform = move;

            var duration = TimeSpan.FromMilliseconds(260);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            element.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });

            var slide = new DoubleAnimation(-8, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            slide.Completed += (_, __) => element.ClearValue(UIElement.RenderTransformProperty);
            move.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        #endregion
    }

    #endregion
}
