// ============================================================
// الملف مساعد قاعدة البيانات
// الدور توفير سلسلة الاتصال المركزية وفتح الاتصالات وتجهيز
// اوامر الاجراءات المخزنة وتنفيذ اوامر الكتابة مع قراءة كود الارجاع
// تقرأ سلسلة الاتصال بالترتيب التالي
//   متغير البيئة
//   GOLDCASH_CONNECTION
//   ثم ملف الاعدادات
//   appsettings.json
//   ثم القيمة الافتراضية للتطوير المحلي
// ============================================================
using System;
using System.Data;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace GoldCashApp.Services
{
    #region =============================( فئة مساعد قاعدة البيانات )=============================

    /// <summary>
    /// فئة ساكنة تدير الاتصال بقاعدة البيانات وتنفيذ الاجراءات المخزنة
    /// </summary>
    public static class clsDatabaseHelper
    {
        #region ------------------( الثوابت )------------------

        /// <summary>
        /// سلسلة الاتصال الافتراضية للتطوير المحلي
        /// مهلة الاتصال خمس ثوان حتى لا تبقى الواجهة تنتظر طويلا اذا كان الخادم متوقفا
        /// </summary>
        private const string __DefaultConnectionString =
            "Server=localhost;Database=GoldCashDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=5;";

        /// <summary>
        /// مهلة تنفيذ الامر بالثواني
        /// </summary>
        private const int __CommandTimeoutSeconds = 20;

        #endregion

        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// سلسلة الاتصال تقرأ مرة واحدة عند اول استخدام
        /// </summary>
        private static readonly Lazy<string> __ConnectionString = new Lazy<string>(__LoadConnectionString);

        #endregion

        #region ------------------( الخصائص العامة )------------------

        /// <summary>
        /// سلسلة الاتصال الحالية
        /// </summary>
        public static string ConnectionString => __ConnectionString.Value;

        #endregion

        #region ------------------( الاتصال والاوامر )------------------

        /// <summary>
        /// يفتح اتصالا جديدا بقاعدة البيانات
        /// </summary>
        /// <returns>
        /// اتصال مفتوح يجب على المستدعي التخلص منه
        /// </returns>
        public static async Task<SqlConnection> OpenConnectionAsync()
        {
            var conn = new SqlConnection(ConnectionString);

            try
            {
                // فتح الاتصال بشكل غير متزامن حتى لا تتجمد الواجهة
                await conn.OpenAsync().ConfigureAwait(true);
                return conn;
            }
            catch
            {
                // التخلص من الاتصال عند فشل الفتح ثم اعادة رمي الخطأ
                await conn.DisposeAsync().ConfigureAwait(true);
                throw;
            }
        }

        /// <summary>
        /// ينشئ امر اجراء مخزن على اتصال مفتوح
        /// </summary>
        /// <param name="conn">
        /// الاتصال المفتوح
        /// </param>
        /// <param name="procedure">
        /// اسم الاجراء المخزن
        /// </param>
        /// <returns>
        /// الامر الجاهز لاضافة المعاملات
        /// </returns>
        public static SqlCommand CreateProcedure(SqlConnection conn, string procedure)
        {
            var cmd = new SqlCommand(procedure, conn);

            // تحديد ان الامر اجراء مخزن وضبط المهلة
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = __CommandTimeoutSeconds;
            return cmd;
        }

        /// <summary>
        /// ينفذ اجراء كتابة ويتحقق من كود الارجاع ويعيد قيمة المخرج الاول
        /// </summary>
        /// <param name="procedure">
        /// اسم الاجراء المخزن
        /// </param>
        /// <param name="bind">
        /// دالة تضيف المعاملات وتعيد معامل المخرج المطلوب قراءته او فارغا
        /// </param>
        /// <returns>
        /// قيمة معامل المخرج او صفر اذا لم يوجد
        /// </returns>
        /// <exception cref="GoldCashApp.Core.clsBusinessException">
        /// عند رفض الاجراء للعملية
        /// </exception>
        public static async Task<int> ExecuteWriteAsync(string procedure, Func<SqlCommand, SqlParameter> bind)
        {
            await using var conn = await OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = CreateProcedure(conn, procedure);

            // اضافة معاملات الاجراء وكود الارجاع
            SqlParameter output = bind(cmd);
            SqlParameter ret = cmd.AddReturnValue();

            // تنفيذ الاجراء
            await cmd.ExecuteNonQueryAsync().ConfigureAwait(true);

            // تحويل كود الارجاع غير الناجح الى استثناء مفهوم
            clsResultMapper.ThrowIfFailed(ret.Value is int code ? code : 0);

            // قراءة قيمة المخرج الاول ان وجد
            return output != null && output.Value is int value ? value : 0;
        }

        #endregion

        #region ------------------( القراءة الداخلية )------------------

        /// <summary>
        /// يقرأ سلسلة الاتصال من متغير البيئة ثم ملف الاعدادات ثم الافتراضي
        /// </summary>
        /// <returns>
        /// سلسلة الاتصال
        /// </returns>
        private static string __LoadConnectionString()
        {
            // الاولوية الاولى لمتغير البيئة
            string fromEnv = Environment.GetEnvironmentVariable("GOLDCASH_CONNECTION");
            if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;

            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

                // الاولوية الثانية لملف الاعدادات اذا كان موجودا
                if (File.Exists(path))
                {
                    var options = new JsonDocumentOptions
                    {
                        CommentHandling = JsonCommentHandling.Skip,
                        AllowTrailingCommas = true
                    };

                    using var doc = JsonDocument.Parse(File.ReadAllText(path), options);

                    // البحث عن القيمة داخل العقدة المخصصة لسلاسل الاتصال
                    if (doc.RootElement.TryGetProperty("ConnectionStrings", out var section) &&
                        section.TryGetProperty("Default", out var value))
                    {
                        string text = value.GetString();

                        // القيمة المقروءة صالحة
                        if (!string.IsNullOrWhiteSpace(text)) return text;
                    }
                }
            }
            catch (Exception)
            {
                // فشل قراءة ملف الاعدادات لا يوقف البرنامج ونعود للقيمة الافتراضية
            }

            // الاولوية الاخيرة للقيمة الافتراضية
            return __DefaultConnectionString;
        }

        #endregion
    }

    #endregion
}
