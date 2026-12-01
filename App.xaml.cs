// ============================================================
// الملف التطبيق
// الدور نقطة بدء البرنامج
//   تطبيق الثيم المحفوظ قبل ظهور اي نافذة حتى لا يحدث وميض
//   قراءة اعدادات العرض المحفوظة مثل وحدة الوزن
//   تشغيل محرك الثيم الذي يطبق تخصيصات المستخدم المحفوظة
//   تسجيل معالجات الاخطاء غير المتوقعة بحيث لا ينهار البرنامج
//   ثم انشاء النافذة الرئيسية وعرضها
// الاخطاء غير المعالجة تكتب في ملف السجل ويظهر للمستخدم اشعار
// بدلا من اغلاق البرنامج فجأة وفقدان ما كان يعمل عليه
// ============================================================
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using GoldCashApp.Services;

namespace GoldCashApp
{
    #region =============================( فئة التطبيق )=============================

    /// <summary>
    /// فئة التطبيق الرئيسية
    /// </summary>
    public partial class App : Application
    {
        #region ------------------( بدء التشغيل )------------------

        /// <summary>
        /// يعمل عند بدء التطبيق
        /// </summary>
        /// <param name="e">
        /// معاملات بدء التشغيل
        /// </param>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // مرحلة تسجيل معالجات الاخطاء قبل اي عمل اخر
            DispatcherUnhandledException += __OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += __OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += __OnUnobservedTaskException;

            // مرحلة تطبيق الثيم المحفوظ
            clsThemeManager.Initialize();

            // مرحلة قراءة اعدادات العرض مثل وحدة الوزن وعدد غرامات المثقال
            clsSettings.Initialize();

            // مرحلة محرك الثيم وهو يطبق لون الثيم والتدرج والظل والتوهج المحفوظة
            clsThemeEngine.Initialize();

            // مرحلة عرض النافذة الرئيسية
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }

        #endregion

        #region ------------------( معالجات الاخطاء )------------------

        /// <summary>
        /// خطأ غير معالج في خيط الواجهة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الخطأ
        /// </param>
        private void __OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            clsLogger.Write(e.Exception, "خطأ غير معالج في الواجهة");
            sToastService.Error("حدث خطأ غير متوقع وتم تسجيله في ملف السجل");

            // منع انهيار البرنامج
            e.Handled = true;
        }

        /// <summary>
        /// خطأ غير معالج في اي خيط اخر
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الخطأ
        /// </param>
        private void __OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            clsLogger.Write(e.ExceptionObject as Exception, "خطأ غير معالج في النطاق");
        }

        /// <summary>
        /// خطأ في مهمة لم يلاحظها احد
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الخطأ
        /// </param>
        private void __OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            clsLogger.Write(e.Exception, "خطأ في مهمة غير مراقبة");
            e.SetObserved();
        }

        #endregion
    }

    #endregion
}
