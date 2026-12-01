// ============================================================
// الملف خدمة لوحة المعلومات
// الدور جلب اجماليات النقدية والذهب لكل الحسابات الفعالة
// باستعلامين فقط بدل استعلامين لكل شخص
// حيث كانت النسخة السابقة تنفذ عددا كبيرا من الاستعلامات
// كلما زاد عدد الحسابات
// ============================================================
using System.Collections.Generic;
using System.Threading.Tasks;
using GoldCashApp.Core;

namespace GoldCashApp.Services
{
    #region =============================( خدمة لوحة المعلومات )=============================

    /// <summary>
    /// خدمة ساكنة تجلب الاجماليات العامة
    /// </summary>
    public static class sDashboardService
    {
        #region ------------------( الاجماليات )------------------

        /// <summary>
        /// يجلب اجمالي النقدية لكل عملة
        /// الحسابات الملغية لا تدخل في الاجمالي
        /// </summary>
        /// <returns>
        /// قائمة الاجماليات
        /// </returns>
        public static async Task<List<dtoCashSummary>> GetCashTotalsAsync()
        {
            var list = new List<dtoCashSummary>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Dashboard_GetCashTotals");
            cmd.AddBit("@IncludeCancelledAccounts", false);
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

        /// <summary>
        /// يجلب اجمالي الذهب لكل عيار
        /// الحسابات الملغية لا تدخل في الاجمالي
        /// </summary>
        /// <returns>
        /// قائمة الاجماليات
        /// </returns>
        public static async Task<List<dtoGoldSummary>> GetGoldTotalsAsync()
        {
            var list = new List<dtoGoldSummary>();

            await using var conn = await clsDatabaseHelper.OpenConnectionAsync().ConfigureAwait(true);
            await using var cmd = clsDatabaseHelper.CreateProcedure(conn, "dbo.usp_Dashboard_GetGoldTotals");
            cmd.AddBit("@IncludeCancelledAccounts", false);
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
    }

    #endregion
}
