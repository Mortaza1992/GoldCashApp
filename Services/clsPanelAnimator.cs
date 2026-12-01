// ============================================================
// الملف محرك الانتقال بين اللوحات
// الدور اظهار واخفاء اليوزر كونترولز بانميشن ناعم
// يفرق المحرك بين نوعين من العناصر
//   الصفحات الكاملة وتنزلق مع تلاش خفيف وتكبير طفيف
//   وتتحرك الصفحة السابقة حركة عكسية خفيفة لاعطاء احساس العمق
//   والنوافذ المنبثقة التي تنفذ الواجهة التالية
//   IDialogView
//   فتتلاشى الطبقة المعتمة وحدها وترتفع بطاقة النافذة مع تكبير
// كما يعالج المحرك مشاكل كانت موجودة سابقا
//   منع فتح نفس الشاشة مرتين عند النقر المزدوج
//   منع تنفيذ الاغلاق مرتين
//   حبس مفتاح التبويب داخل اللوحة العلوية
//   اعادة التركيز للعنصر السابق بعد الاغلاق
//   تحرير الانميشن بعد انتهائه
// ============================================================
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GoldCashApp.Core;
using GoldCashApp.Helpers;

namespace GoldCashApp.Services
{
    #region =============================( فئة محرك الانتقال )=============================

    /// <summary>
    /// فئة ساكنة تدير ظهور واختفاء اللوحات داخل الحاوية الرئيسية
    /// </summary>
    public static class clsPanelAnimator
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// مسافة انزلاق الصفحة بالبكسل
        /// </summary>
        private const double __PageDistance = 56;

        /// <summary>
        /// نسبة حركة الصفحة السابقة بالنسبة لحركة الصفحة الجديدة
        /// </summary>
        private const double __ParallaxFactor = 0.3;

        /// <summary>
        /// شفافية الصفحة السابقة اثناء تغطيتها
        /// </summary>
        private const double __ParallaxOpacity = 0.35;

        /// <summary>
        /// زمن دخول الصفحة بالميلي ثانية
        /// </summary>
        private const int __PageEnterMs = 420;

        /// <summary>
        /// زمن خروج الصفحة بالميلي ثانية
        /// </summary>
        private const int __PageExitMs = 260;

        /// <summary>
        /// زمن ظهور النافذة بالميلي ثانية
        /// </summary>
        private const int __DialogEnterMs = 380;

        /// <summary>
        /// زمن اختفاء النافذة بالميلي ثانية
        /// </summary>
        private const int __DialogExitMs = 200;

        #endregion

        #region ------------------( الخصائص المرفقة الخاصة )------------------

        /// <summary>
        /// تحدد ان اللوحة في مرحلة الاغلاق فلا تحسب لوحة فعالة
        /// </summary>
        private static readonly DependencyProperty __IsClosingProperty =
            DependencyProperty.RegisterAttached("IsClosing", typeof(bool), typeof(clsPanelAnimator), new PropertyMetadata(false));

        /// <summary>
        /// اتجاه دخول اللوحة ليعكس عند الخروج
        /// </summary>
        private static readonly DependencyProperty __DirectionProperty =
            DependencyProperty.RegisterAttached("Direction", typeof(enSlideDirection), typeof(clsPanelAnimator), new PropertyMetadata(enSlideDirection.FromLeft));

        /// <summary>
        /// العنصر الذي كان يملك التركيز قبل ظهور اللوحة
        /// </summary>
        private static readonly DependencyProperty __PreviousFocusProperty =
            DependencyProperty.RegisterAttached("PreviousFocus", typeof(IInputElement), typeof(clsPanelAnimator), new PropertyMetadata(null));

        #endregion

        #region ------------------( الواجهة العامة )------------------

        /// <summary>
        /// يظهر لوحة داخل الحاوية بانميشن
        /// </summary>
        /// <param name="container">
        /// الحاوية الرئيسية
        /// </param>
        /// <param name="control">
        /// اللوحة المراد اظهارها
        /// </param>
        /// <param name="direction">
        /// اتجاه الدخول للصفحات ويتجاهل في النوافذ المنبثقة
        /// </param>
        /// <returns>
        /// صحيح اذا اظهرت اللوحة وخطأ اذا رفض الطلب
        /// مثل وجود لوحة من نفس النوع مفتوحة مسبقا
        /// </returns>
        public static bool Show(Panel container, UserControl control,
                                enSlideDirection direction = enSlideDirection.FromLeft)
        {
            // لا يمكن الاظهار بدون حاوية او لوحة
            if (container == null || control == null) return false;

            // منع فتح لوحة من نفس النوع مرتين عند النقر المزدوج
            if (__ContainsActive(container, control.GetType())) return false;

            // مرحلة التحضير وتسجيل بيانات اللوحة
            UIElement previous = __GetTopActive(container, null);
            control.SetValue(__DirectionProperty, direction);
            control.SetValue(__PreviousFocusProperty, Keyboard.FocusedElement);

            // حبس مفتاح التبويب داخل اللوحة حتى لا يصل للعناصر التي تحتها
            KeyboardNavigation.SetTabNavigation(control, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetControlTabNavigation(control, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(control, KeyboardNavigationMode.Cycle);

            // مرحلة الاضافة للحاوية
            container.Children.Add(control);

            // مرحلة تشغيل الانميشن حسب نوع اللوحة
            if (control is IDialogView dialog)
            {
                __AnimateDialogIn(control, dialog.DialogSurface);
            }
            else
            {
                __AnimatePageIn(control, direction);

                // الصفحة السابقة تتحرك حركة عكسية خفيفة
                if (previous != null && previous is not IDialogView)
                    __AnimateParallax(previous, direction, true);
            }

            // مرحلة نقل التركيز الى داخل اللوحة بعد اكتمال بنائها
            control.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                // اذا لم تأخذ اللوحة التركيز بنفسها ننقله لاول عنصر فيها
                if (!control.IsKeyboardFocusWithin) clsVisualHelper.FocusFirst(control);
            }));

            return true;
        }

        /// <summary>
        /// يخفي لوحة بانميشن ثم يزيلها من الحاوية
        /// </summary>
        /// <param name="container">
        /// الحاوية الرئيسية
        /// </param>
        /// <param name="control">
        /// اللوحة المراد اخفاؤها
        /// </param>
        /// <param name="onComplete">
        /// عمل يستدعى مرة واحدة بعد اكتمال الاخفاء
        /// </param>
        public static void Hide(Panel container, UserControl control, Action onComplete = null)
        {
            // لا توجد لوحة فيكتفى باستدعاء العمل التالي
            if (control == null)
            {
                onComplete?.Invoke();
                return;
            }

            // اللوحة قيد الاغلاق اصلا فلا ينفذ الاغلاق مرتين
            if ((bool)control.GetValue(__IsClosingProperty)) return;

            // اللوحة ليست داخل الحاوية فلا يوجد ما يخفى
            if (container == null || !container.Children.Contains(control))
            {
                onComplete?.Invoke();
                return;
            }

            // مرحلة التحضير وتعطيل التفاعل اثناء الاخفاء
            control.SetValue(__IsClosingProperty, true);
            control.IsHitTestVisible = false;

            UIElement previous = __GetTopActive(container, control);
            var direction = (enSlideDirection)control.GetValue(__DirectionProperty);

            // الانميشن الذي يحدد لحظة الاكتمال
            var driver = new DoubleAnimation
            {
                From = 1,
                To = 0,
                FillBehavior = FillBehavior.HoldEnd
            };

            // ربط حدث الاكتمال قبل بدء الانميشن
            driver.Completed += (_, __) =>
            {
                // ازالة اللوحة من الحاوية
                container.Children.Remove(control);

                // اعادة التركيز للعنصر الذي كان يملكه قبل الظهور
                if (control.GetValue(__PreviousFocusProperty) is UIElement prev &&
                    prev.IsVisible && prev.IsEnabled && prev.Focusable)
                    Keyboard.Focus(prev);

                // تنفيذ العمل التالي مثل اعادة تحميل البيانات
                onComplete?.Invoke();
            };

            // مرحلة تشغيل الانميشن حسب نوع اللوحة
            if (control is IDialogView dialog)
            {
                __AnimateDialogOut(control, dialog.DialogSurface, driver);
            }
            else
            {
                __AnimatePageOut(control, direction, driver);

                // الصفحة السابقة تعود لمكانها بحركة عكسية
                if (previous != null && previous is not IDialogView)
                    __AnimateParallax(previous, direction, false);
            }
        }

        /// <summary>
        /// يخفي كل اللوحات الفعالة في الحاوية معا بانميشن واحد ثم يزيلها
        /// يستخدم لزر الرئيسية للعودة من اي عمق دفعة واحدة
        /// </summary>
        /// <param name="container">
        /// الحاوية الرئيسية
        /// </param>
        /// <param name="onComplete">
        /// عمل يستدعى مرة واحدة بعد اكتمال اخفاء الكل
        /// </param>
        public static void HideAll(Panel container, Action onComplete = null)
        {
            // مرحلة جمع اللوحات الفعالة وتجاهل التي تغلق اصلا
            var targets = new List<UserControl>();

            if (container != null)
            {
                foreach (UIElement child in container.Children)
                {
                    if (child is UserControl panel && !(bool)panel.GetValue(__IsClosingProperty))
                        targets.Add(panel);
                }
            }

            // لا يوجد ما يخفى
            if (targets.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            int remaining = targets.Count;

            // مرحلة اخفاء كل لوحة بانميشنها وتنفيذ العمل التالي عند اكتمال الاخيرة
            foreach (UserControl panel in targets)
            {
                panel.SetValue(__IsClosingProperty, true);
                panel.IsHitTestVisible = false;

                UserControl current = panel;
                var direction = (enSlideDirection)current.GetValue(__DirectionProperty);

                var driver = new DoubleAnimation
                {
                    From = 1,
                    To = 0,
                    FillBehavior = FillBehavior.HoldEnd
                };

                driver.Completed += (_, __) =>
                {
                    container.Children.Remove(current);
                    remaining--;

                    // اكتملت كل اللوحات
                    if (remaining == 0) onComplete?.Invoke();
                };

                if (current is IDialogView dialog) __AnimateDialogOut(current, dialog.DialogSurface, driver);
                else __AnimatePageOut(current, direction, driver);
            }
        }

        /// <summary>
        /// يظهر مجموعة عناصر بالتتابع من الاسفل مع تلاش
        /// يستخدم لظهور البطاقات عند اول تحميل
        /// </summary>
        /// <param name="elements">
        /// العناصر بالترتيب
        /// </param>
        /// <param name="initialDelayMs">
        /// تأخير بدء اول عنصر
        /// </param>
        /// <param name="stepMs">
        /// الفرق الزمني بين كل عنصر والذي يليه
        /// </param>
        public static void StaggerIn(IEnumerable<UIElement> elements, int initialDelayMs = 40, int stepMs = 60)
        {
            // لا توجد عناصر
            if (elements == null) return;

            int index = 0;

            // تحريك كل عنصر بتأخير يزيد مع ترتيبه
            foreach (UIElement element in elements)
            {
                // تجاوز العناصر الفارغة
                if (element == null) continue;

                var move = new TranslateTransform(0, 18);
                element.RenderTransform = move;
                element.Opacity = 0;

                var begin = TimeSpan.FromMilliseconds(initialDelayMs + index * stepMs);
                var duration = TimeSpan.FromMilliseconds(460);

                var fade = new DoubleAnimation(0, 1, duration)
                {
                    BeginTime = begin,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.HoldEnd
                };
                var rise = new DoubleAnimation(18, 0, duration)
                {
                    BeginTime = begin,
                    EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.HoldEnd
                };

                // تحرير الانميشن بعد الانتهاء وتثبيت القيم النهائية
                UIElement captured = element;
                fade.Completed += (_, __) =>
                {
                    captured.BeginAnimation(UIElement.OpacityProperty, null);
                    captured.Opacity = 1;
                    captured.RenderTransform = Transform.Identity;
                };

                // العنصر يحفظ كصورة اثناء الحركة
                __CacheDuring(element, fade);

                element.BeginAnimation(UIElement.OpacityProperty, fade);
                move.BeginAnimation(TranslateTransform.YProperty, rise);
                index++;
            }
        }

        #endregion

        #region ------------------( انميشن الصفحات )------------------

        /// <summary>
        /// يشغل انميشن دخول صفحة
        /// </summary>
        /// <param name="page">
        /// الصفحة
        /// </param>
        /// <param name="direction">
        /// اتجاه الدخول
        /// </param>
        private static void __AnimatePageIn(UserControl page, enSlideDirection direction)
        {
            __GetOffset(direction, out double dx, out double dy);

            var scale = new ScaleTransform(1, 1);
            var move = new TranslateTransform(0, 0);
            page.RenderTransformOrigin = new Point(0.5, 0.5);
            page.RenderTransform = __Group(scale, move);

            var duration = TimeSpan.FromMilliseconds(__PageEnterMs);
            var slide = new QuinticEase { EasingMode = EasingMode.EaseOut };

            // القيم الاساسية نهائية والانميشن مؤقت يعود اليها بعد الانتهاء
            var fade = __Anim(0, 1, duration, new CubicEase { EasingMode = EasingMode.EaseOut });

            // الصفحة تحفظ كصورة اثناء الحركة فلا يعاد رسم محتواها في كل اطار
            __CacheDuring(page, fade);

            page.BeginAnimation(UIElement.OpacityProperty, fade);
            move.BeginAnimation(TranslateTransform.XProperty, __Anim(dx, 0, duration, slide));
            move.BeginAnimation(TranslateTransform.YProperty, __Anim(dy, 0, duration, slide));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, __Anim(0.985, 1, duration, slide));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, __Anim(0.985, 1, duration, slide));
        }

        /// <summary>
        /// يشغل انميشن خروج صفحة
        /// </summary>
        /// <param name="page">
        /// الصفحة
        /// </param>
        /// <param name="direction">
        /// اتجاه الدخول الاصلي وتخرج الصفحة بنفس الاتجاه
        /// </param>
        /// <param name="driver">
        /// الانميشن الذي يحمل حدث الاكتمال
        /// </param>
        private static void __AnimatePageOut(UserControl page, enSlideDirection direction, DoubleAnimation driver)
        {
            __GetOffset(direction, out double dx, out double dy);

            var scale = new ScaleTransform(1, 1);
            var move = new TranslateTransform(0, 0);
            page.RenderTransformOrigin = new Point(0.5, 0.5);
            page.RenderTransform = __Group(scale, move);

            var duration = TimeSpan.FromMilliseconds(__PageExitMs);
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

            driver.Duration = duration;
            driver.EasingFunction = ease;

            // الصفحة تحفظ كصورة اثناء الخروج فلا يعاد رسم محتواها في كل اطار
            __CacheDuring(page, driver);

            page.BeginAnimation(UIElement.OpacityProperty, driver);
            move.BeginAnimation(TranslateTransform.XProperty, __Hold(0, dx * 0.6, duration, ease));
            move.BeginAnimation(TranslateTransform.YProperty, __Hold(0, dy * 0.6, duration, ease));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, __Hold(1, 0.985, duration, ease));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, __Hold(1, 0.985, duration, ease));
        }

        /// <summary>
        /// يحرك الصفحة السابقة حركة عكسية خفيفة مع خفوت اثناء تغطيتها
        /// او عودتها عند اغلاق الصفحة التي فوقها
        /// </summary>
        /// <param name="previous">
        /// الصفحة السابقة
        /// </param>
        /// <param name="direction">
        /// اتجاه الصفحة الجديدة
        /// </param>
        /// <param name="covering">
        /// صحيح عند التغطية وخطأ عند الكشف
        /// </param>
        private static void __AnimateParallax(UIElement previous, enSlideDirection direction, bool covering)
        {
            __GetOffset(direction, out double dx, out double dy);

            var move = new TranslateTransform(0, 0);
            previous.RenderTransform = move;

            // الحركة عكس اتجاه الصفحة الجديدة وبنسبة اصغر
            double px = -dx * __ParallaxFactor;
            double py = -dy * __ParallaxFactor;
            var duration = TimeSpan.FromMilliseconds(covering ? __PageEnterMs : __PageExitMs);
            var ease = new CubicEase { EasingMode = covering ? EasingMode.EaseOut : EasingMode.EaseIn };

            var fade = __Anim(covering ? 1 : __ParallaxOpacity, covering ? __ParallaxOpacity : 1, duration, ease);

            // تنظيف التحويل بعد انتهاء الحركة
            fade.Completed += (_, __) => previous.ClearValue(UIElement.RenderTransformProperty);

            // الصفحة السابقة تحفظ كصورة اثناء الحركة
            __CacheDuring(previous, fade);

            previous.BeginAnimation(UIElement.OpacityProperty, fade);
            move.BeginAnimation(TranslateTransform.XProperty, __Anim(covering ? 0 : px, covering ? px : 0, duration, ease));
            move.BeginAnimation(TranslateTransform.YProperty, __Anim(covering ? 0 : py, covering ? py : 0, duration, ease));
        }

        #endregion

        #region ------------------( انميشن النوافذ المنبثقة )------------------

        /// <summary>
        /// يشغل انميشن ظهور نافذة منبثقة
        /// </summary>
        /// <param name="root">
        /// اللوحة التي تحمل الطبقة المعتمة
        /// </param>
        /// <param name="surface">
        /// بطاقة النافذة
        /// </param>
        private static void __AnimateDialogIn(UserControl root, FrameworkElement surface)
        {
            // الطبقة المعتمة تظهر بتلاش فقط
            root.BeginAnimation(UIElement.OpacityProperty,
                __Anim(0, 1, TimeSpan.FromMilliseconds(240), new CubicEase { EasingMode = EasingMode.EaseOut }));

            // لا توجد بطاقة لتحريكها
            if (surface == null) return;

            var scale = new ScaleTransform(1, 1);
            var move = new TranslateTransform(0, 0);
            surface.RenderTransformOrigin = new Point(0.5, 0.5);
            surface.RenderTransform = __Group(scale, move);

            var duration = TimeSpan.FromMilliseconds(__DialogEnterMs);
            var ease = new QuinticEase { EasingMode = EasingMode.EaseOut };

            // البطاقة ترتفع وتكبر وتظهر وتحفظ كصورة اثناء الحركة
            var fade = __Anim(0, 1, duration, new CubicEase { EasingMode = EasingMode.EaseOut });
            __CacheDuring(surface, fade);
            surface.BeginAnimation(UIElement.OpacityProperty, fade);
            move.BeginAnimation(TranslateTransform.YProperty, __Anim(32, 0, duration, ease));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, __Anim(0.94, 1, duration, ease));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, __Anim(0.94, 1, duration, ease));
        }

        /// <summary>
        /// يشغل انميشن اختفاء نافذة منبثقة
        /// </summary>
        /// <param name="root">
        /// اللوحة التي تحمل الطبقة المعتمة
        /// </param>
        /// <param name="surface">
        /// بطاقة النافذة
        /// </param>
        /// <param name="driver">
        /// الانميشن الذي يحمل حدث الاكتمال
        /// </param>
        private static void __AnimateDialogOut(UserControl root, FrameworkElement surface, DoubleAnimation driver)
        {
            var duration = TimeSpan.FromMilliseconds(__DialogExitMs);
            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

            driver.Duration = duration;
            driver.EasingFunction = ease;
            root.BeginAnimation(UIElement.OpacityProperty, driver);

            // لا توجد بطاقة لتحريكها
            if (surface == null) return;

            var scale = new ScaleTransform(1, 1);
            var move = new TranslateTransform(0, 0);
            surface.RenderTransformOrigin = new Point(0.5, 0.5);
            surface.RenderTransform = __Group(scale, move);

            // البطاقة تنزل قليلا وتصغر وتحفظ كصورة اثناء الحركة
            var shrink = __Hold(0, 14, duration, ease);
            __CacheDuring(surface, shrink);
            move.BeginAnimation(TranslateTransform.YProperty, shrink);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, __Hold(1, 0.97, duration, ease));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, __Hold(1, 0.97, duration, ease));
        }

        #endregion

        #region ------------------( دوال مساعدة )------------------

        /// <summary>
        /// يحسب ازاحة البداية حسب اتجاه الدخول
        /// </summary>
        /// <param name="direction">
        /// اتجاه الدخول
        /// </param>
        /// <param name="dx">
        /// الازاحة الافقية
        /// </param>
        /// <param name="dy">
        /// الازاحة العمودية
        /// </param>
        private static void __GetOffset(enSlideDirection direction, out double dx, out double dy)
        {
            dx = 0;
            dy = 0;

            // اختيار الازاحة المناسبة للاتجاه
            switch (direction)
            {
                case enSlideDirection.FromRight: dx = __PageDistance; break;
                case enSlideDirection.FromLeft: dx = -__PageDistance; break;
                case enSlideDirection.FromBottom: dy = __PageDistance; break;
                case enSlideDirection.FromTop: dy = -__PageDistance; break;
            }
        }

        /// <summary>
        /// يحفظ العنصر كصورة اثناء تشغيل انميشن ثم يعيده لوضعه الطبيعي بعد الانتهاء
        /// الصورة المحفوظة تجعل الحركة سلسة لان المحتوى لا يعاد رسمه مع كل اطار
        /// وتزال بعد الانتهاء حتى يبقى النص حادا
        /// </summary>
        /// <param name="element">
        /// العنصر المتحرك
        /// </param>
        /// <param name="timeline">
        /// الانميشن الذي يحدد لحظة الانتهاء
        /// </param>
        private static void __CacheDuring(UIElement element, Timeline timeline)
        {
            element.CacheMode = new BitmapCache();
            timeline.Completed += (_, __) => element.ClearValue(UIElement.CacheModeProperty);
        }

        /// <summary>
        /// ينشئ مجموعة تحويل من تكبير وازاحة
        /// </summary>
        /// <param name="scale">
        /// تحويل التكبير
        /// </param>
        /// <param name="move">
        /// تحويل الازاحة
        /// </param>
        /// <returns>
        /// مجموعة التحويل
        /// </returns>
        private static TransformGroup __Group(ScaleTransform scale, TranslateTransform move)
        {
            var group = new TransformGroup();
            group.Children.Add(scale);
            group.Children.Add(move);
            return group;
        }

        /// <summary>
        /// ينشئ انميشن مؤقتا يعود للقيمة الاساسية بعد الانتهاء
        /// </summary>
        /// <param name="from">
        /// قيمة البداية
        /// </param>
        /// <param name="to">
        /// قيمة النهاية
        /// </param>
        /// <param name="duration">
        /// المدة
        /// </param>
        /// <param name="ease">
        /// دالة التسارع
        /// </param>
        /// <returns>
        /// الانميشن
        /// </returns>
        private static DoubleAnimation __Anim(double from, double to, TimeSpan duration, IEasingFunction ease)
        {
            return new DoubleAnimation(from, to, duration)
            {
                EasingFunction = ease,
                FillBehavior = FillBehavior.Stop
            };
        }

        /// <summary>
        /// ينشئ انميشن يثبت قيمته النهائية
        /// </summary>
        /// <param name="from">
        /// قيمة البداية
        /// </param>
        /// <param name="to">
        /// قيمة النهاية
        /// </param>
        /// <param name="duration">
        /// المدة
        /// </param>
        /// <param name="ease">
        /// دالة التسارع
        /// </param>
        /// <returns>
        /// الانميشن
        /// </returns>
        private static DoubleAnimation __Hold(double from, double to, TimeSpan duration, IEasingFunction ease)
        {
            return new DoubleAnimation(from, to, duration)
            {
                EasingFunction = ease,
                FillBehavior = FillBehavior.HoldEnd
            };
        }

        /// <summary>
        /// يتحقق من وجود لوحة فعالة من نوع معين داخل الحاوية
        /// </summary>
        /// <param name="container">
        /// الحاوية
        /// </param>
        /// <param name="type">
        /// نوع اللوحة
        /// </param>
        /// <returns>
        /// صحيح اذا وجدت لوحة غير مغلقة من هذا النوع
        /// </returns>
        private static bool __ContainsActive(Panel container, Type type)
        {
            // المرور على اللوحات الموجودة
            foreach (UIElement child in container.Children)
            {
                // لوحة من نفس النوع وليست في مرحلة الاغلاق
                if (child.GetType() == type && !(bool)child.GetValue(__IsClosingProperty))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// يعيد اعلى لوحة فعالة في الحاوية مع تجاهل لوحة معينة
        /// وعند تحديد اللوحة المتجاهلة يعاد اللوحة التي تحتها مباشرة
        /// </summary>
        /// <param name="container">
        /// الحاوية
        /// </param>
        /// <param name="below">
        /// اللوحة المراد معرفة ما تحتها او فارغ لمعرفة الاعلى
        /// </param>
        /// <returns>
        /// اللوحة او فارغ
        /// </returns>
        private static UIElement __GetTopActive(Panel container, UIElement below)
        {
            bool passed = below == null;

            // المرور من الاعلى الى الاسفل
            for (int i = container.Children.Count - 1; i >= 0; i--)
            {
                UIElement child = container.Children[i];

                // الوصول للوحة المحددة فيبدأ البحث بما تحتها
                if (!passed)
                {
                    if (ReferenceEquals(child, below)) passed = true;
                    continue;
                }

                // اول لوحة غير مغلقة
                if (!(bool)child.GetValue(__IsClosingProperty)) return child;
            }

            return null;
        }

        #endregion
    }

    #endregion
}
