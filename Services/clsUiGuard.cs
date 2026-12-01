// ============================================================
// الملف حارس الواجهة
// الدور تنفيذ العمليات غير المتزامنة القادمة من الازرار بشكل آمن
// المشكلة التي يعالجها ان دوال الاحداث التي تعلن بالكلمة
// async void
// اذا حدث فيها استثناء توقف التطبيق كله
// وايضا تتكرر في كل شاشة نفس الكتل من التقاط الاستثناءات وعرضها
// فيجمع هذا الملف المعالجة في مكان واحد
//   الاخطاء المنطقية تعرض رسالتها العربية كما هي
//   اخطاء الاتصال بقاعدة البيانات تعرض رسالة مفهومة مع ارشاد
//   باقي الاخطاء تسجل في الملف وتعرض رسالة عامة
// ويشغل مؤشر الانشغال طوال مدة العملية
// ============================================================
using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( فئة حارس الواجهة )=============================

    /// <summary>
    /// فئة ساكنة تنفذ العمليات غير المتزامنة وتعالج اخطاءها
    /// </summary>
    public static class clsUiGuard
    {
        #region ------------------( التنفيذ )------------------

        /// <summary>
        /// ينفذ عملية غير متزامنة ويعالج ما قد ينتج عنها من اخطاء
        /// </summary>
        /// <param name="action">
        /// العملية المراد تنفيذها
        /// </param>
        /// <param name="onError">
        /// عمل يستقبل رسالة الخطأ لعرضها في مكان خاص مثل سطر الخطأ داخل نافذة
        /// واذا كان فارغا يعرض الخطأ كاشعار
        /// </param>
        /// <param name="context">
        /// وصف قصير للعملية يكتب في السجل
        /// </param>
        /// <returns>
        /// صحيح اذا نجحت العملية وخطأ اذا فشلت
        /// </returns>
        public static async Task<bool> RunAsync(Func<Task> action, Action<string> onError = null, string context = null)
        {
            // لا توجد عملية
            if (action == null) return true;

            clsBusyIndicator.Begin();

            try
            {
                await action();
                return true;
            }
            catch (Exception ex)
            {
                // تحويل الاستثناء الى رسالة وتسجيله عند الحاجة
                string message = Describe(ex, context);

                // عرض الرسالة في المكان المطلوب
                if (onError != null) onError(message);
                else sToastService.Error(message);

                return false;
            }
            finally
            {
                clsBusyIndicator.End();
            }
        }

        /// <summary>
        /// ينفذ عملية غير متزامنة تعيد قيمة ويعالج الاخطاء
        /// </summary>
        /// <typeparam name="T">
        /// نوع القيمة المرجعة
        /// </typeparam>
        /// <param name="action">
        /// العملية
        /// </param>
        /// <param name="fallback">
        /// القيمة المرجعة عند الفشل
        /// </param>
        /// <param name="onError">
        /// عمل يستقبل رسالة الخطأ
        /// </param>
        /// <param name="context">
        /// وصف العملية
        /// </param>
        /// <returns>
        /// نتيجة العملية او القيمة البديلة عند الفشل
        /// </returns>
        public static async Task<T> RunAsync<T>(Func<Task<T>> action, T fallback = default,
                                                Action<string> onError = null, string context = null)
        {
            // لا توجد عملية
            if (action == null) return fallback;

            clsBusyIndicator.Begin();

            try
            {
                return await action();
            }
            catch (Exception ex)
            {
                string message = Describe(ex, context);

                // عرض الرسالة في المكان المطلوب
                if (onError != null) onError(message);
                else sToastService.Error(message);

                return fallback;
            }
            finally
            {
                clsBusyIndicator.End();
            }
        }

        #endregion

        #region ------------------( وصف الاخطاء )------------------

        /// <summary>
        /// يحول استثناء الى رسالة عربية مفهومة ويسجل الاخطاء التقنية
        /// </summary>
        /// <param name="ex">
        /// الاستثناء
        /// </param>
        /// <param name="context">
        /// وصف العملية
        /// </param>
        /// <returns>
        /// الرسالة الجاهزة للعرض
        /// </returns>
        public static string Describe(Exception ex, string context = null)
        {
            // الخطأ المنطقي رسالته جاهزة ولا يحتاج تسجيلا
            if (ex is clsBusinessException) return ex.Message;

            // الخطأ التقني يسجل دائما
            clsLogger.Write(ex, context);

            // اخطاء قاعدة البيانات
            if (ex is SqlException sql) return __DescribeSql(sql);

            // انتهاء مهلة التنفيذ
            if (ex is TimeoutException) return "انتهت مهلة العملية حاول مرة أخرى";

            // اي خطأ اخر
            return "حدث خطأ غير متوقع وتم تسجيله في ملف السجل";
        }

        /// <summary>
        /// يترجم رقم خطأ قاعدة البيانات الى رسالة ارشادية
        /// </summary>
        /// <param name="ex">
        /// استثناء قاعدة البيانات
        /// </param>
        /// <returns>
        /// الرسالة الجاهزة للعرض
        /// </returns>
        private static string __DescribeSql(SqlException ex)
        {
            // اختيار الرسالة حسب رقم الخطأ
            switch (ex.Number)
            {
                case 4060:
                    return "قاعدة البيانات غير موجودة شغل ملف إنشاء قاعدة البيانات أولا";
                case 18456:
                    return "فشل تسجيل الدخول إلى الخادم تحقق من بيانات الاتصال";
                case 2812:
                    return "الإجراء المخزن غير موجود شغل ملف الإجراءات أولا";
                case 208:
                    return "جدول مفقود في قاعدة البيانات شغل ملف إنشاء الجداول أولا";
                case -2:
                    return "انتهت مهلة تنفيذ العملية في قاعدة البيانات";
                case 1205:
                    return "تعذر تنفيذ العملية بسبب تعارض مع عملية أخرى حاول مرة أخرى";
                case 2:
                case 53:
                case -1:
                case 40:
                    return "تعذر الاتصال بخادم قاعدة البيانات تحقق من تشغيله ومن نص الاتصال";
                default:
                    return "حدث خطأ في قاعدة البيانات وتم تسجيله في ملف السجل";
            }
        }

        #endregion
    }

    #endregion
}
