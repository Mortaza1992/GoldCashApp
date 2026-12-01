// ============================================================
// الملف خدمة النقدية
// الدور عمليات القراءة والكتابة والتحويل من النقدية الى الذهب
// التحقق من الارصدة يتم داخل الاجراءات المخزنة لضمان سلامة
// البيانات حتى لو تجاوزت الواجهة التحقق
// ============================================================
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( خدمة النقدية )=============================

    /// <summary>
    /// خدمة ساكنة تتعامل مع الحساب المالي للاشخاص
    /// </summary>
    public static class sCashService
    {
        #region ------------------( القراءة )------------------

        /// <summary>
        /// يجلب معاملات الحساب المالي لشخص
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="state">
        /// فلتر الحالة
        /// </param>
        /// <param name="op">
        /// فلتر العملية
        /// </param>
        /// <param name="currency">
        /// رمز العملة او فارغ لكل العملات
        /// </param>
        /// <returns>
        /// قائمة المعاملات مرتبة من الاحدث
        /// </returns>
        public static async Task<List<mCashTransaction>> GetByPersonAsync(
            int personId,
            enRecordState state = enRecordState.All,
            enOpFilter op = enOpFilter.All,
            string currency = null)
        {
            var list = new List<mCashTransaction>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Cash_GetByPerson");
            cmd.AddInt("@PersonId", personId);
            cmd.AddTinyInt("@StateFilter", (byte)state);
            cmd.AddTinyInt("@OpFilter", (byte)op);
            cmd.AddNVarChar("@Currency", 10, currency);
            await using var r = await cmd.ExecuteReaderAsync().ConfigureAwait(true);

            // قراءة الصفوف وتحويلها الى نماذج
            while (await r.ReadAsync().ConfigureAwait(true))
            {
                list.Add(new mCashTransaction
                {
                    CashTransactionId = r.GetInt32(0),
                    PersonId = r.GetInt32(1),
                    Amount = r.GetDecimal(2),
                    Currency = r.GetString(3),
                    OperationType = r.GetString(4),
                    IsCancelled = r.GetBoolean(5),
                    TransactionDate = r.GetDateTime(6),
                    Notes = r.IsDBNull(7) ? string.Empty : r.GetString(7),
                    TransferGroupId = r.IsDBNull(8) ? (Guid?)null : r.GetGuid(8)
                });
            }

            return list;
        }

        /// <summary>
        /// يجلب ملخص الايداعات والسحوبات لكل عملة
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <returns>
        /// قائمة الملخصات بعدد العملات الموجودة
        /// </returns>
        public static async Task<List<dtoCashSummary>> GetSummaryAsync(int personId)
        {
            var list = new List<dtoCashSummary>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Cash_GetSummary");
            cmd.AddInt("@PersonId", personId);
            await using var r = await cmd.ExecuteReaderAsync().ConfigureAwait(true);

            // قراءة سطر لكل عملة
            while (await r.ReadAsync().ConfigureAwait(true))
            {
                list.Add(new dtoCashSummary
                {
                    Currency = r.GetString(0),
                    TotalDeposit = r.GetDecimal(1),
                    TotalWithdraw = r.GetDecimal(2)
                });
            }

            return list;
        }

        #endregion

        #region ------------------( الكتابة )------------------

        /// <summary>
        /// يضيف ايداعا او سحبا
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="amount">
        /// المبلغ
        /// </param>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <param name="opType">
        /// نوع العملية
        /// </param>
        /// <param name="notes">
        /// الملاحظة
        /// </param>
        /// <returns>
        /// رقم المعاملة الجديدة
        /// </returns>
        public static Task<int> InsertAsync(int personId, decimal amount, string currency, string opType, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Cash_Insert", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                cmd.AddDecimal("@Amount", amount, 18, 2);
                cmd.AddNVarChar("@Currency", 10, currency);
                cmd.AddNVarChar("@OperationType", 20, opType);
                cmd.AddNVarChar("@Notes", 500, notes);
                return cmd.AddOutputInt("@NewId");
            });
        }

        /// <summary>
        /// يعدل معاملة نقدية يدوية
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        /// <param name="amount">
        /// المبلغ الجديد
        /// </param>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <param name="opType">
        /// نوع العملية
        /// </param>
        /// <param name="notes">
        /// الملاحظة
        /// </param>
        public static Task UpdateAsync(int id, decimal amount, string currency, string opType, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Cash_Update", cmd =>
            {
                cmd.AddInt("@CashTransactionId", id);
                cmd.AddDecimal("@Amount", amount, 18, 2);
                cmd.AddNVarChar("@Currency", 10, currency);
                cmd.AddNVarChar("@OperationType", 20, opType);
                cmd.AddNVarChar("@Notes", 500, notes);
                return null;
            });
        }

        /// <summary>
        /// يلغي معاملة نقدية والمعاملة المقابلة لها اذا كانت ناتجة عن تحويل
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        public static Task CancelAsync(int id)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Cash_Cancel", cmd =>
            {
                cmd.AddInt("@CashTransactionId", id);
                return null;
            });
        }

        /// <summary>
        /// يعيد تفعيل معاملة نقدية ملغاة والمعاملة المقابلة لها اذا كانت ناتجة عن تحويل
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        public static Task RestoreAsync(int id)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Cash_Restore", cmd =>
            {
                cmd.AddInt("@CashTransactionId", id);
                return null;
            });
        }

        /// <summary>
        /// ينفذ التحويل من النقدية الى الذهب داخل ترانزاكشن واحد
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="amount">
        /// المبلغ المسحوب
        /// </param>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <param name="weight">
        /// وزن الذهب المشترى
        /// </param>
        /// <param name="carat">
        /// عيار الذهب
        /// </param>
        /// <param name="notes">
        /// الملاحظة
        /// </param>
        public static Task TransferToGoldAsync(int personId, decimal amount, string currency,
                                               decimal weight, int carat, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Cash_TransferToGold", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                cmd.AddDecimal("@Amount", amount, 18, 2);
                cmd.AddNVarChar("@Currency", 10, currency);
                cmd.AddDecimal("@Weight", weight, 18, 3);
                cmd.AddInt("@Carat", carat);
                cmd.AddNVarChar("@Notes", 500, notes);
                cmd.AddOutputInt("@NewCashId");
                return cmd.AddOutputInt("@NewGoldId");
            });
        }

        #endregion
    }

    #endregion
}
