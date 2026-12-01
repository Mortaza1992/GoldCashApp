// ============================================================
// الملف خدمة الاشعارات
// الدور عرض رسائل قصيرة تظهر وتختفي تلقائيا فوق الواجهة
// بدلا من نوافذ الرسائل التقليدية التي توقف العمل وتقطع الانسياب
// المميزات
//   ظهور بانزلاق خفيف وتلاش
//   اختفاء تلقائي بعد مدة تتناسب مع طول الرسالة
//   ايقاف المؤقت عند وقوف الفأرة على الاشعار
//   حد اقصى لعدد الاشعارات الظاهرة معا
//   اغلاق بالنقر
// يجب ربط الخدمة بحاوية اشعارات في النافذة الرئيسية قبل الاستخدام
// ============================================================
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GoldCashApp.Core;
using GoldCashApp.UserControls;

namespace GoldCashApp.Services
{
    #region =============================( فئة خدمة الاشعارات )=============================

    /// <summary>
    /// فئة ساكنة تعرض الاشعارات داخل حاوية مربوطة
    /// </summary>
    public static class sToastService
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// اكبر عدد اشعارات ظاهرة في نفس الوقت
        /// </summary>
        private const int __MaxVisible = 4;

        /// <summary>
        /// الحد الادنى لمدة الظهور بالميلي ثانية
        /// </summary>
        private const int __MinDurationMs = 2600;

        /// <summary>
        /// مدة الظهور الاضافية لكل حرف بالميلي ثانية
        /// </summary>
        private const int __PerCharMs = 45;

        /// <summary>
        /// الحد الاعلى لمدة الظهور بالميلي ثانية
        /// </summary>
        private const int __MaxDurationMs = 9000;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// الحاوية التي تعرض الاشعارات
        /// </summary>
        private static Panel __Host;

        #endregion

        #region ------------------( الربط )------------------

        /// <summary>
        /// يربط الخدمة بحاوية الاشعارات
        /// </summary>
        /// <param name="host">
        /// الحاوية الموجودة في النافذة الرئيسية
        /// </param>
        public static void Attach(Panel host)
        {
            __Host = host;
        }

        #endregion

        #region ------------------( العرض )------------------

        /// <summary>
        /// يعرض اشعار نجاح
        /// </summary>
        /// <param name="message">
        /// نص الاشعار
        /// </param>
        public static void Success(string message) => Show(message, enToastKind.Success);

        /// <summary>
        /// يعرض اشعار خطأ
        /// </summary>
        /// <param name="message">
        /// نص الاشعار
        /// </param>
        public static void Error(string message) => Show(message, enToastKind.Error);

        /// <summary>
        /// يعرض اشعار معلومة
        /// </summary>
        /// <param name="message">
        /// نص الاشعار
        /// </param>
        public static void Info(string message) => Show(message, enToastKind.Info);

        /// <summary>
        /// يعرض اشعار تحذير
        /// </summary>
        /// <param name="message">
        /// نص الاشعار
        /// </param>
        public static void Warning(string message) => Show(message, enToastKind.Warning);

        /// <summary>
        /// يعرض اشعارا من اي خيط
        /// </summary>
        /// <param name="message">
        /// نص الاشعار
        /// </param>
        /// <param name="kind">
        /// نوع الاشعار
        /// </param>
        public static void Show(string message, enToastKind kind = enToastKind.Info)
        {
            // لا توجد حاوية او لا يوجد نص
            if (__Host == null || string.IsNullOrWhiteSpace(message)) return;

            // اذا استدعيت الخدمة من خيط اخر ننقل التنفيذ الى خيط الواجهة
            if (!__Host.Dispatcher.CheckAccess())
            {
                __Host.Dispatcher.BeginInvoke(new Action(() => Show(message, kind)));
                return;
            }

            // الحفاظ على الحد الاقصى بازالة اقدم اشعار
            while (__Host.Children.Count >= __MaxVisible)
            {
                // اقدم اشعار هو الاول في الحاوية
                if (__Host.Children[0] is ucToast oldest) __Remove(oldest, true);
                else break;
            }

            var toast = new ucToast(message, kind);
            int duration = Math.Min(__MaxDurationMs, __MinDurationMs + message.Length * __PerCharMs);

            // مؤقت الاغلاق التلقائي
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(duration) };
            timer.Tick += (_, __) =>
            {
                timer.Stop();
                __Remove(toast, false);
            };
            toast.Tag = timer;

            // ايقاف المؤقت اثناء وقوف الفأرة ثم اعادته بمدة قصيرة
            toast.MouseEnter += (_, __) => timer.Stop();
            toast.MouseLeave += (_, __) =>
            {
                timer.Interval = TimeSpan.FromMilliseconds(1600);
                timer.Start();
            };

            // الاغلاق بالنقر او بزر الاغلاق
            toast.CloseRequested += (_, __) => __Remove(toast, false);

            __Host.Children.Add(toast);
            __AnimateIn(toast);
            timer.Start();
        }

        #endregion

        #region ------------------( الانميشن )------------------

        /// <summary>
        /// يشغل انميشن ظهور الاشعار
        /// </summary>
        /// <param name="toast">
        /// الاشعار
        /// </param>
        private static void __AnimateIn(ucToast toast)
        {
            var scale = new ScaleTransform(1, 1);
            var move = new TranslateTransform(0, 0);
            var group = new TransformGroup();
            group.Children.Add(scale);
            group.Children.Add(move);

            toast.RenderTransformOrigin = new Point(0.5, 1);
            toast.RenderTransform = group;

            var duration = TimeSpan.FromMilliseconds(380);
            var ease = new QuinticEase { EasingMode = EasingMode.EaseOut };

            // الاشعار ينزلق من الاسفل ويكبر قليلا
            toast.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, duration) { FillBehavior = FillBehavior.Stop, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            move.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(26, 0, duration) { FillBehavior = FillBehavior.Stop, EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,
                new DoubleAnimation(0.94, 1, duration) { FillBehavior = FillBehavior.Stop, EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(0.94, 1, duration) { FillBehavior = FillBehavior.Stop, EasingFunction = ease });
        }

        /// <summary>
        /// يزيل اشعارا بانميشن او فورا
        /// </summary>
        /// <param name="toast">
        /// الاشعار
        /// </param>
        /// <param name="immediate">
        /// صحيح لازالته بدون انميشن
        /// </param>
        private static void __Remove(ucToast toast, bool immediate)
        {
            // الاشعار غير موجود
            if (toast == null) return;

            // الازالة الفورية تتم دائما حتى لو كان الاشعار قيد الاغلاق
            // وهذا يمنع بقاء اشعار عالق يمنع ظهور الجديد
            if (immediate || __Host == null)
            {
                toast.IsClosing = true;
                if (toast.Tag is DispatcherTimer fast) fast.Stop();
                toast.BeginAnimation(UIElement.OpacityProperty, null);
                __Host?.Children.Remove(toast);
                return;
            }

            // الاشعار قيد الاغلاق مسبقا
            if (toast.IsClosing) return;
            toast.IsClosing = true;

            // ايقاف المؤقت حتى لا يعمل بعد الازالة
            if (toast.Tag is DispatcherTimer timer) timer.Stop();

            // الانميشن يقلص ارتفاع الاشعار ليتحرك ما فوقه بسلاسة
            var squeeze = new ScaleTransform(1, 1);
            toast.LayoutTransform = squeeze;
            toast.IsHitTestVisible = false;

            var duration = TimeSpan.FromMilliseconds(240);
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

            var fade = new DoubleAnimation(1, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.HoldEnd };
            fade.Completed += (_, __) => __Host?.Children.Remove(toast);

            toast.BeginAnimation(UIElement.OpacityProperty, fade);
            squeeze.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(1, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.HoldEnd });
        }

        #endregion
    }

    #endregion
}
