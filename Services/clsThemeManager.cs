// ============================================================
// الملف مدير الثيمات
// الدور التبديل بين الوضع الفاتح والداكن وحفظ اختيار المستخدم
// التبديل يتم باستبدال قاموس الالوان في موارد التطبيق
// وكل الواجهات تقرأ الالوان بالمرجع الديناميكي
// DynamicResource
// فتتغير فورا بدون اعادة بناء
// ويدعم الملف تبديلا ناعما عبر طبقة تغطية تعتم الواجهة
// ثم تنتقل من لون الخلفية القديم الى الجديد ثم تزول
// وهذا الاسلوب لا يعتمد على التقاط صورة للواجهة
// فلا تظهر مشاكل انعكاس الصورة في الواجهات من اليمين لليسار
// ============================================================
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GoldCashApp.Services
{
    #region =============================( فئة مدير الثيمات )=============================

    /// <summary>
    /// فئة ساكنة تدير الثيم الحالي للتطبيق
    /// </summary>
    public static class clsThemeManager
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// مسار قاموس الوضع الفاتح داخل التجميع
        /// </summary>
        private const string __LightPath = "/GoldCashApp;component/Themes/Colors.Light.xaml";

        /// <summary>
        /// مسار قاموس الوضع الداكن داخل التجميع
        /// </summary>
        private const string __DarkPath = "/GoldCashApp;component/Themes/Colors.Dark.xaml";

        /// <summary>
        /// مفتاح لون الخلفية داخل قواميس الالوان
        /// </summary>
        private const string __BackgroundColorKey = "ClrBackground";

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// يمنع بدء تبديل جديد اثناء تشغيل تبديل سابق
        /// </summary>
        private static bool __IsTransitioning;

        #endregion

        #region ------------------( الخصائص والاحداث )------------------

        /// <summary>
        /// صحيح اذا كان الوضع الداكن مفعلا
        /// </summary>
        public static bool IsDark { get; private set; }

        /// <summary>
        /// يحدث بعد تطبيق ثيم جديد
        /// </summary>
        public static event EventHandler ThemeChanged;

        #endregion

        #region ------------------( التطبيق )------------------

        /// <summary>
        /// يقرأ الثيم المحفوظ سابقا ويطبقه
        /// يستدعى مرة واحدة عند بدء التطبيق
        /// </summary>
        public static void Initialize()
        {
            // الوضع الفاتح هو الافتراضي عند عدم وجود اختيار محفوظ
            Apply(__LoadSaved());
        }

        /// <summary>
        /// يطبق الثيم المطلوب فورا بدون انميشن
        /// </summary>
        /// <param name="dark">
        /// صحيح للوضع الداكن وخطأ للفاتح
        /// </param>
        public static void Apply(bool dark)
        {
            var app = Application.Current;

            // لا يوجد تطبيق يطبق عليه الثيم
            if (app == null) return;

            var merged = app.Resources.MergedDictionaries;

            // البحث عن قاموس الالوان الحالي
            var old = merged.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.Contains("Colors.Light") ||
                 d.Source.OriginalString.Contains("Colors.Dark")));

            // بناء القاموس الجديد
            var fresh = new ResourceDictionary
            {
                Source = new Uri(dark ? __DarkPath : __LightPath, UriKind.Relative)
            };

            // استبدال القاموس في نفس موضعه حتى يبقى ترتيب القواميس ثابتا
            if (old != null)
            {
                int index = merged.IndexOf(old);
                merged[index] = fresh;
            }
            else
            {
                merged.Insert(0, fresh);
            }

            IsDark = dark;
            __Save(dark);
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// يبدل الثيم فورا بدون انميشن
        /// </summary>
        public static void Toggle()
        {
            Apply(!IsDark);
        }

        /// <summary>
        /// يبدل الثيم بانميشن ناعم عبر طبقة تغطية
        /// </summary>
        /// <param name="veil">
        /// طبقة التغطية الموضوعة فوق الواجهة كلها وتكون مخفية في الوضع العادي
        /// </param>
        public static void ToggleAnimated(Border veil)
        {
            // التبديل جار حاليا فتتجاهل النقرة الثانية
            if (__IsTransitioning) return;

            // لا توجد طبقة تغطية فيتم التبديل مباشرة
            if (veil == null)
            {
                Toggle();
                return;
            }

            __IsTransitioning = true;

            // مرحلة التحضير بلون الخلفية القديم
            Color from = __GetBackgroundColor();
            var brush = new SolidColorBrush(from);
            veil.Background = brush;
            veil.Opacity = 0;
            veil.Visibility = Visibility.Visible;

            // مرحلة اعتام الواجهة
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
                FillBehavior = FillBehavior.HoldEnd
            };

            fadeIn.Completed += (_, __) =>
            {
                // الواجهة معتمة بالكامل فيبدل الثيم بدون ان يلاحظ المستخدم
                Apply(!IsDark);
                Color to = __GetBackgroundColor();

                // مرحلة الانتقال من لون الخلفية القديم الى الجديد
                var shift = new ColorAnimation(from, to, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                };
                brush.BeginAnimation(SolidColorBrush.ColorProperty, shift);

                // مرحلة كشف الواجهة بالثيم الجديد
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(380))
                {
                    BeginTime = TimeSpan.FromMilliseconds(120),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.HoldEnd
                };

                fadeOut.Completed += (___, ____) =>
                {
                    // تنظيف الطبقة واعادتها للحالة المخفية
                    veil.BeginAnimation(UIElement.OpacityProperty, null);
                    brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                    veil.Opacity = 0;
                    veil.Visibility = Visibility.Collapsed;
                    veil.Background = null;
                    __IsTransitioning = false;
                };

                veil.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            };

            veil.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        #endregion

        #region ------------------( دوال مساعدة )------------------

        /// <summary>
        /// يقرأ لون الخلفية من الثيم الحالي
        /// </summary>
        /// <returns>
        /// لون الخلفية او رمادي فاتح اذا لم يوجد
        /// </returns>
        private static Color __GetBackgroundColor()
        {
            object resource = Application.Current?.TryFindResource("BrBackground");

            // خلفية الصفحة الفعلية بعد تخصيصات المستخدم وهي ادق من لون القاموس الاصلي
            if (resource is SolidColorBrush solid) return solid.Color;
            if (resource is GradientBrush gradient && gradient.GradientStops.Count > 0)
                return gradient.GradientStops[gradient.GradientStops.Count / 2].Color;

            // البحث عن اللون في موارد التطبيق
            if (Application.Current?.TryFindResource(__BackgroundColorKey) is Color color) return color;

            return Colors.WhiteSmoke;
        }

        /// <summary>
        /// يعيد مسار ملف الاعدادات المحلي
        /// </summary>
        /// <returns>
        /// المسار الكامل للملف
        /// </returns>
        private static string __SettingsPath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GoldCashApp");

            return Path.Combine(folder, "theme.txt");
        }

        /// <summary>
        /// يقرأ الثيم المحفوظ
        /// </summary>
        /// <returns>
        /// صحيح اذا كان المحفوظ هو الوضع الداكن
        /// </returns>
        private static bool __LoadSaved()
        {
            try
            {
                string path = __SettingsPath();

                // لا يوجد ملف محفوظ سابقا
                if (!File.Exists(path)) return false;

                return string.Equals(File.ReadAllText(path).Trim(), "dark", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                // فشل القراءة لا يوقف التطبيق ويستخدم الوضع الفاتح
                clsLogger.Write(ex, "قراءة الثيم المحفوظ");
                return false;
            }
        }

        /// <summary>
        /// يحفظ اختيار الثيم
        /// </summary>
        /// <param name="dark">
        /// صحيح اذا كان الثيم داكنا
        /// </param>
        private static void __Save(bool dark)
        {
            try
            {
                string path = __SettingsPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, dark ? "dark" : "light");
            }
            catch (Exception ex)
            {
                // فشل الحفظ لا يوقف التطبيق
                clsLogger.Write(ex, "حفظ الثيم");
            }
        }

        #endregion
    }

    #endregion
}
