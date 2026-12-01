// ============================================================
// الملف خدمة الذهب
// الدور عمليات القراءة والكتابة والتحويل من الذهب الى النقدية
// التحقق من الاوزان يتم داخل الاجراءات المخزنة
// ============================================================
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( خدمة الذهب )=============================

    /// <summary>
    /// خدمة ساكنة تتعامل مع حساب الذهب للاشخاص
    /// </summary>
    public static class sGoldService
    {
        #region ------------------( القراءة )------------------

        /// <summary>
        /// يجلب معاملات حساب الذهب لشخص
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
        /// <param name="carat">
        /// العيار او فارغ لكل العيارات
        /// </param>
        /// <returns>
        /// قائمة المعاملات مرتبة من الاحدث
        /// </returns>
        public static async Task<List<mGoldTransaction>> GetByPersonAsync(
            int personId,
            enRecordState state = enRecordState.All,
            enOpFilter op = enOpFilter.All,
            int? carat = null)
        {
            var list = new List<mGoldTransaction>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Gold_GetByPerson");
            cmd.AddInt("@PersonId", personId);
            cmd.AddTinyInt("@StateFilter", (byte)state);
            cmd.AddTinyInt("@OpFilter", (byte)op);
            cmd.AddNullableInt("@Carat", carat);
            await using var r = await cmd.ExecuteReaderAsync().ConfigureAwait(true);

            // قراءة الصفوف وتحويلها الى نماذج
            while (await r.ReadAsync().ConfigureAwait(true))
            {
                list.Add(new mGoldTransaction
                {
                    GoldTransactionId = r.GetInt32(0),
                    PersonId = r.GetInt32(1),
                    Weight = r.GetDecimal(2),
                    Carat = r.GetInt32(3),
                    CostAmount = r.GetDecimal(4),
                    CostCurrency = r.GetString(5),
                    OperationType = r.GetString(6),
                    IsCancelled = r.GetBoolean(7),
                    TransactionDate = r.GetDateTime(8),
                    Notes = r.IsDBNull(9) ? string.Empty : r.GetString(9),
                    TransferGroupId = r.IsDBNull(10) ? (Guid?)null : r.GetGuid(10)
                });
            }

            return list;
        }

        /// <summary>
        /// يجلب ملخص المشتريات والمبيعات لكل عيار
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <returns>
        /// قائمة الملخصات بعدد العيارات الموجودة
        /// </returns>
        public static async Task<List<dtoGoldSummary>> GetSummaryAsync(int personId)
        {
            var list = new List<dtoGoldSummary>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Gold_GetSummary");
            cmd.AddInt("@PersonId", personId);
            await using var r = await cmd.ExecuteReaderAsync().ConfigureAwait(true);

            // قراءة سطر لكل عيار
            while (await r.ReadAsync().ConfigureAwait(true))
            {
                list.Add(new dtoGoldSummary
                {
                    Carat = r.GetInt32(0),
                    TotalBought = r.GetDecimal(1),
                    TotalSold = r.GetDecimal(2)
                });
            }

            return list;
        }

        #endregion

        #region ------------------( الكتابة )------------------

        /// <summary>
        /// يضيف شراء او بيع ذهب
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="weight">
        /// الوزن بالغرام
        /// </param>
        /// <param name="carat">
        /// العيار
        /// </param>
        /// <param name="costAmount">
        /// المبلغ
        /// </param>
        /// <param name="costCurrency">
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
        public static Task<int> InsertAsync(int personId, decimal weight, int carat,
                                            decimal costAmount, string costCurrency,
                                            string opType, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Gold_Insert", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                cmd.AddDecimal("@Weight", weight, 18, 3);
                cmd.AddInt("@Carat", carat);
                cmd.AddDecimal("@CostAmount", costAmount, 18, 2);
                cmd.AddNVarChar("@CostCurrency", 10, costCurrency);
                cmd.AddNVarChar("@OperationType", 20, opType);
                cmd.AddNVarChar("@Notes", 500, notes);
                return cmd.AddOutputInt("@NewId");
            });
        }

        /// <summary>
        /// يعدل معاملة ذهب يدوية
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        /// <param name="weight">
        /// الوزن الجديد
        /// </param>
        /// <param name="carat">
        /// العيار
        /// </param>
        /// <param name="costAmount">
        /// المبلغ
        /// </param>
        /// <param name="costCurrency">
        /// رمز العملة
        /// </param>
        /// <param name="opType">
        /// نوع العملية
        /// </param>
        /// <param name="notes">
        /// الملاحظة
        /// </param>
        public static Task UpdateAsync(int id, decimal weight, int carat,
                                       decimal costAmount, string costCurrency,
                                       string opType, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Gold_Update", cmd =>
            {
                cmd.AddInt("@GoldTransactionId", id);
                cmd.AddDecimal("@Weight", weight, 18, 3);
                cmd.AddInt("@Carat", carat);
                cmd.AddDecimal("@CostAmount", costAmount, 18, 2);
                cmd.AddNVarChar("@CostCurrency", 10, costCurrency);
                cmd.AddNVarChar("@OperationType", 20, opType);
                cmd.AddNVarChar("@Notes", 500, notes);
                return null;
            });
        }

        /// <summary>
        /// يلغي معاملة ذهب والمعاملة المقابلة لها اذا كانت ناتجة عن تحويل
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        public static Task CancelAsync(int id)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Gold_Cancel", cmd =>
            {
                cmd.AddInt("@GoldTransactionId", id);
                return null;
            });
        }

        /// <summary>
        /// يعيد تفعيل معاملة ذهب ملغاة والمعاملة المقابلة لها اذا كانت ناتجة عن تحويل
        /// </summary>
        /// <param name="id">
        /// رقم المعاملة
        /// </param>
        public static Task RestoreAsync(int id)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Gold_Restore", cmd =>
            {
                cmd.AddInt("@GoldTransactionId", id);
                return null;
            });
        }

        /// <summary>
        /// ينفذ التحويل من الذهب الى النقدية داخل ترانزاكشن واحد
        /// </summary>
        /// <param name="personId">
        /// رقم الشخص
        /// </param>
        /// <param name="weight">
        /// الوزن المباع
        /// </param>
        /// <param name="carat">
        /// العيار
        /// </param>
        /// <param name="amount">
        /// المبلغ المودع
        /// </param>
        /// <param name="currency">
        /// رمز العملة
        /// </param>
        /// <param name="notes">
        /// الملاحظة
        /// </param>
        public static Task TransferToCashAsync(int personId, decimal weight, int carat,
                                               decimal amount, string currency, string notes)
        {
            return clsDatabaseHelper.ExecuteWriteAsync("dbo.usp_Gold_TransferToCash", cmd =>
            {
                cmd.AddInt("@PersonId", personId);
                cmd.AddDecimal("@Weight", weight, 18, 3);
                cmd.AddInt("@Carat", carat);
                cmd.AddDecimal("@Amount", amount, 18, 2);
                cmd.AddNVarChar("@Currency", 10, currency);
                cmd.AddNVarChar("@Notes", 500, notes);
                cmd.AddOutputInt("@NewGoldId");
                return cmd.AddOutputInt("@NewCashId");
            });
        }

        #endregion
    }

    #endregion
}
