// ============================================================
// الملف اصلاح حجم النافذة المخصصة الاطار
// الدور ضبط حجم النافذة عند التكبير
// المشكلة التي يعالجها
//   عند استبدال شريط العنوان الاصلي باطار مخصص
//   تتكبر النافذة بمقدار اطارها الخفي فتخرج حوافها خارج الشاشة
//   وتختفي اجزاء من الاطراف تحت حافة الشاشة
//   وقد تغطي شريط المهام
// الحل
//   اعتراض رسالة النظام التي تسأل عن اكبر حجم للنافذة
//   واعادة حجم ومكان يطابقان منطقة العمل في الشاشة الحالية بدون شريط المهام
//   كما يعيد الاصلاح الحد الادنى للحجم لان الاعتراض يلغي الحساب الافتراضي
// ============================================================
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة اصلاح اطار النافذة )=============================

    /// <summary>
    /// فئة تثبت اعتراضا على رسائل النافذة لضبط حجم التكبير
    /// </summary>
    public sealed class clsWindowFrame
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// رسالة النظام التي تسأل عن حدود حجم النافذة
        /// </summary>
        private const int __WmGetMinMaxInfo = 0x0024;

        /// <summary>
        /// اختيار اقرب شاشة للنافذة
        /// </summary>
        private const uint __MonitorDefaultToNearest = 0x00000002;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// النافذة المراد اصلاح تكبيرها
        /// </summary>
        private readonly Window __Window;

        /// <summary>
        /// مفوض الاعتراض ويحفظ هنا بمرجع قوي لان قائمة الاعتراضات في النظام تحتفظ بمرجع ضعيف فقط
        /// فلو لم يحفظ لجمعه جامع النفايات وتوقف الاصلاح بصمت
        /// </summary>
        private HwndSourceHook __Hook;

        #endregion

        #region ------------------( الهياكل الاصلية )------------------

        /// <summary>
        /// نقطة بالبكسلات الفعلية
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct nclsPoint
        {
            /// <summary>
            /// الاحداثي الافقي
            /// </summary>
            public int x;

            /// <summary>
            /// الاحداثي الرأسي
            /// </summary>
            public int y;
        }

        /// <summary>
        /// مستطيل بالبكسلات الفعلية
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct nclsRect
        {
            /// <summary>
            /// الحافة اليسرى
            /// </summary>
            public int left;

            /// <summary>
            /// الحافة العليا
            /// </summary>
            public int top;

            /// <summary>
            /// الحافة اليمنى
            /// </summary>
            public int right;

            /// <summary>
            /// الحافة السفلى
            /// </summary>
            public int bottom;
        }

        /// <summary>
        /// حدود حجم النافذة التي يرسلها النظام
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct nclsMinMaxInfo
        {
            /// <summary>
            /// محجوز للنظام
            /// </summary>
            public nclsPoint ptReserved;

            /// <summary>
            /// حجم النافذة عند التكبير
            /// </summary>
            public nclsPoint ptMaxSize;

            /// <summary>
            /// مكان النافذة عند التكبير
            /// </summary>
            public nclsPoint ptMaxPosition;

            /// <summary>
            /// ادنى حجم يمكن سحب النافذة اليه
            /// </summary>
            public nclsPoint ptMinTrackSize;

            /// <summary>
            /// اقصى حجم يمكن سحب النافذة اليه
            /// </summary>
            public nclsPoint ptMaxTrackSize;
        }

        /// <summary>
        /// معلومات الشاشة
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct nclsMonitorInfo
        {
            /// <summary>
            /// حجم الهيكل بالبايت
            /// </summary>
            public int cbSize;

            /// <summary>
            /// مستطيل الشاشة كاملة
            /// </summary>
            public nclsRect rcMonitor;

            /// <summary>
            /// مستطيل منطقة العمل بدون شريط المهام
            /// </summary>
            public nclsRect rcWork;

            /// <summary>
            /// خصائص الشاشة
            /// </summary>
            public int dwFlags;
        }

        #endregion

        #region ------------------( دوال النظام )------------------

        /// <summary>
        /// يعيد الشاشة التي تحتوي النافذة او اقربها
        /// </summary>
        /// <param name="hwnd">
        /// مقبض النافذة
        /// </param>
        /// <param name="flags">
        /// سلوك الاختيار
        /// </param>
        /// <returns>
        /// مقبض الشاشة
        /// </returns>
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        /// <summary>
        /// يقرأ معلومات شاشة
        /// </summary>
        /// <param name="hMonitor">
        /// مقبض الشاشة
        /// </param>
        /// <param name="lpmi">
        /// الهيكل الذي يملا بالمعلومات
        /// </param>
        /// <returns>
        /// صحيح عند النجاح
        /// </returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref nclsMonitorInfo lpmi);

        #endregion

        #region ------------------( التثبيت )------------------

        /// <summary>
        /// ينشئ المصلح لنافذة محددة
        /// </summary>
        /// <param name="window">
        /// النافذة
        /// </param>
        private clsWindowFrame(Window window)
        {
            __Window = window;
        }

        /// <summary>
        /// يثبت الاصلاح على نافذة
        /// يجب استدعاؤه بعد ان تنشأ النافذة الحقيقية اي من حدث التهيئة
        /// SourceInitialized
        /// </summary>
        /// <param name="window">
        /// النافذة
        /// </param>
        public static void Attach(Window window)
        {
            // مصدر النافذة الحقيقي ويحمل مقبضها
            if (PresentationSource.FromVisual(window) is HwndSource source)
            {
                var fix = new clsWindowFrame(window);
                fix.__Hook = fix.__WndProc;
                source.AddHook(fix.__Hook);

                // الاشتراك في اغلاق النافذة يبقي المصلح حيا ويزيل الاعتراض عند الاغلاق
                window.Closed += (_, __) => source.RemoveHook(fix.__Hook);
            }
        }

        #endregion

        #region ------------------( معالجة الرسائل )------------------

        /// <summary>
        /// يعترض رسائل النافذة ويعالج رسالة حدود الحجم فقط
        /// </summary>
        /// <param name="hwnd">
        /// مقبض النافذة
        /// </param>
        /// <param name="msg">
        /// رقم الرسالة
        /// </param>
        /// <param name="wParam">
        /// معامل الرسالة الاول
        /// </param>
        /// <param name="lParam">
        /// معامل الرسالة الثاني
        /// </param>
        /// <param name="handled">
        /// يضبط صحيحا اذا عولجت الرسالة
        /// </param>
        /// <returns>
        /// صفر دائما
        /// </returns>
        private IntPtr __WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // رسالة حدود الحجم هي الوحيدة المطلوبة
            if (msg == __WmGetMinMaxInfo)
            {
                __FillMinMax(hwnd, lParam);
                handled = true;
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// يملا حدود الحجم بمنطقة عمل الشاشة الحالية والحد الادنى للنافذة
        /// </summary>
        /// <param name="hwnd">
        /// مقبض النافذة
        /// </param>
        /// <param name="lParam">
        /// مؤشر الى هيكل الحدود
        /// </param>
        private void __FillMinMax(IntPtr hwnd, IntPtr lParam)
        {
            var info = Marshal.PtrToStructure<nclsMinMaxInfo>(lParam);

            // مرحلة حجم ومكان التكبير بحسب منطقة عمل الشاشة الحالية
            IntPtr monitor = MonitorFromWindow(hwnd, __MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero)
            {
                var monitorInfo = new nclsMonitorInfo { cbSize = Marshal.SizeOf<nclsMonitorInfo>() };

                if (GetMonitorInfo(monitor, ref monitorInfo))
                {
                    // المكان نسبة الى ركن الشاشة وليس الى ركن سطح المكتب
                    info.ptMaxPosition.x = Math.Abs(monitorInfo.rcWork.left - monitorInfo.rcMonitor.left);
                    info.ptMaxPosition.y = Math.Abs(monitorInfo.rcWork.top - monitorInfo.rcMonitor.top);
                    info.ptMaxSize.x = Math.Abs(monitorInfo.rcWork.right - monitorInfo.rcWork.left);
                    info.ptMaxSize.y = Math.Abs(monitorInfo.rcWork.bottom - monitorInfo.rcWork.top);
                }
            }

            // مرحلة الحد الادنى للحجم بالبكسلات الفعلية
            DpiScale dpi = VisualTreeHelper.GetDpi(__Window);
            info.ptMinTrackSize.x = (int)Math.Ceiling(__Window.MinWidth * dpi.DpiScaleX);
            info.ptMinTrackSize.y = (int)Math.Ceiling(__Window.MinHeight * dpi.DpiScaleY);

            Marshal.StructureToPtr(info, lParam, true);
        }

        #endregion
    }

    #endregion
}
