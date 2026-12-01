// ============================================================
// الملف خدمة الاشخاص
// الدور عمليات القراءة والكتابة على جدول الاشخاص
// كل العمليات غير متزامنة حتى لا تتجمد الواجهة اثناء الانتقال
// ============================================================
using System.Collections.Generic;
using System.Threading.Tasks;
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( خدمة الاشخاص )=============================

    /// <summary>
    /// خدمة ساكنة تتعامل مع حسابات الاشخاص
    /// </summary>
    public static class sPersonService
    {
        #region ------------------( القراءة )------------------

        /// <summary>
        /// يجلب جميع الاشخاص الفعالين والملغيين
        /// </summary>
        /// <returns>
        /// قائمة الاشخاص
        /// </returns>
        public static async Task<List<mPerson>> GetAllAsync()
        {
            var list = new List<mPerson>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Persons_GetAll");
            await using var r = await cmd.ExecuteReaderAsync().ConfigureAwait(true);

            // قراءة الصفوف واحدا واحدا وتحويلها الى نماذج
            while (await r.ReadAsync().ConfigureAwait(true))
            {
                list.Add(new mPerson
                {
                    PersonId = r.GetInt32(0),
                    FullName = r.GetString(1),
                    IsDeleted = r.GetBoolean(2),
                    CreatedAt = r.GetDateTime(3)
                });
            }

            return list;
        }

        #endregion

        #region ------------------( الكتابة )------------------

        /// <summary>
        /// يضيف شخصا جديدا
        /// </summary>
        /// <param name="fullName">
        /// اسم الشخص
        /// </param>
        /// <returns>
        /// رقم الشخص الجديد
        /// </returns>
        public static Task<int> InsertAsync(string fullName)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Persons_Insert", cmd =>
            {
                cmd.AddNVarChar("@FullName", 100, fullName);
                return cmd.AddOutputInt("@NewId");
            });
        }

        /// <summary>
        /// يعدل اسم شخص
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="fullName">
        /// الاسم الجديد
        /// </param>
        public static Task UpdateAsync(int personId, string fullName)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Persons_Update", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                cmd.AddNVarChar("@FullName", 100, fullName);
                return null;
            });
        }

        /// <summary>
        /// يلغي حساب شخص الغاء منطقيا
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        public static Task SoftDeleteAsync(int personId)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Persons_SoftDelete", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                return null;
            });
        }

        /// <summary>
        /// يعيد تفعيل حساب شخص ملغي
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        public static Task RestoreAsync(int personId)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Persons_Restore", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                return null;
            });
        }

        #endregion
    }

    #endregion
}
