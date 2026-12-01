// ============================================================
// الملف مسجل الاخطاء
// الدور كتابة الاخطاء التقنية في ملف نصي داخل مجلد بيانات المستخدم
// حتى يمكن الرجوع اليها لاحقا دون اظهار تفاصيلها للمستخدم
// المسار
// LocalApplicationData\GoldCashApp\logs
// ولا يرمي المسجل اي استثناء مهما حدث حتى لا يسبب خطأ جديدا
// ============================================================
using System;
using System.IO;
using System.Text;

namespace GoldCashApp.Services
{
    #region =============================( فئة مسجل الاخطاء )=============================

    /// <summary>
    /// فئة ساكنة تكتب الاخطاء في ملف يومي
    /// </summary>
    public static class clsLogger
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// قفل لمنع تداخل الكتابة من اكثر من خيط
        /// </summary>
        private static readonly object __Lock = new object();

        #endregion

        #region ------------------( الكتابة )------------------

        /// <summary>
        /// يكتب استثناء في ملف السجل
        /// </summary>
        /// <param name="ex">
        /// الاستثناء
        /// </param>
        /// <param name="context">
        /// وصف قصير للعملية التي حدث فيها الخطأ
        /// </param>
        public static void Write(Exception ex, string context = null)
        {
            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GoldCashApp", "logs");

                var sb = new StringBuilder();
                sb.AppendLine("----------------------------------------");
                sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                // اضافة وصف العملية اذا وجد
                if (!string.IsNullOrWhiteSpace(context)) sb.AppendLine(context);

                sb.AppendLine(ex?.ToString() ?? "unknown");

                // الكتابة داخل القفل حتى لا تتداخل الاسطر
                lock (__Lock)
                {
                    Directory.CreateDirectory(folder);
                    File.AppendAllText(
                        Path.Combine(folder, "error-" + DateTime.Now.ToString("yyyyMMdd") + ".log"),
                        sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // المسجل لا يجوز ان يسبب خطأ جديدا
            }
        }

        #endregion
    }

    #endregion
}
