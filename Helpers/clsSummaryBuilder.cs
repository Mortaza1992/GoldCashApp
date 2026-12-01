// ============================================================
// الملف بناء مجاميع الجداول
// الدور حساب خانات شريط المجاميع اسفل جدول النقدية وجدول الذهب
// من الصفوف الظاهرة في الجدول حاليا فتتغير المجاميع مع البحث والتصفية
// القواعد
//   الصفوف الملغاة لا تحسب في المجاميع
//   الا اذا اختار المستخدم عرض الملغاة فقط فتحسب لانها ما يراه امامه
//   النقدية تجمع لكل عملة على حدة لانه لا معنى لجمع عملتين مختلفتين
//   الذهب يعرض كل مجموع بالمثقال وبالغرام معا
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using GoldCashApp.Core;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة بناء المجاميع )=============================

    /// <summary>
    /// فئة ساكنة تبني خانات شريط المجاميع
    /// </summary>
    public static class clsSummaryBuilder
    {
        #region ------------------( مجاميع النقدية )------------------

        /// <summary>
        /// يبني خانات مجاميع جدول النقدية
        /// </summary>
        /// <param name="rows">
        /// الصفوف الظاهرة في الجدول
        /// </param>
        /// <param name="cancelledView">
        /// صحيح اذا كان المستخدم يعرض الملغاة فقط
        /// </param>
        /// <returns>
        /// الخانات بالترتيب ايداعات ثم سحوبات ثم صافي ثم العدد
        /// </returns>
        public static List<mSummaryItem> ForCash(IEnumerable<mCashTransaction> rows, bool cancelledView)
        {
            // مرحلة اختيار الصفوف المحسوبة
            var counted = rows.Where(t => t.IsCancelled == cancelledView).ToList();

            // مرحلة المجاميع لكل عملة
            var deposits = counted.Where(t => t.IsDeposit)
                                  .GroupBy(t => t.Currency)
                                  .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));
            var withdraws = counted.Where(t => !t.IsDeposit)
                                   .GroupBy(t => t.Currency)
                                   .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

            // العملات التي لها حركة بترتيب ثابت
            var currencies = deposits.Keys.Union(withdraws.Keys).OrderBy(c => c, StringComparer.Ordinal).ToList();

            // مرحلة نصوص الخانات سطر لكل عملة
            string depositText = __Lines(currencies.Where(deposits.ContainsKey),
                                         c => clsFormat.Money(deposits[c], c));
            string withdrawText = __Lines(currencies.Where(withdraws.ContainsKey),
                                          c => clsFormat.Money(withdraws[c], c));
            string netText = __Lines(currencies, c =>
            {
                decimal d = deposits.TryGetValue(c, out decimal dv) ? dv : 0m;
                decimal w = withdraws.TryGetValue(c, out decimal wv) ? wv : 0m;
                return clsFormat.Money(d - w, c);
            });

            string countCaption = cancelledView ? "عدد الحركات الملغاة" : "عدد الحركات الفعالة";

            return new List<mSummaryItem>
            {
                new mSummaryItem("إجمالي الإيداعات", depositText, enStatKind.Success),
                new mSummaryItem("إجمالي السحوبات", withdrawText, enStatKind.Danger),
                new mSummaryItem("المتبقي من الإيداعات", netText, enStatKind.Accent),
                new mSummaryItem(countCaption, counted.Count.ToString(), enStatKind.Accent)
            };
        }

        #endregion

        #region ------------------( مجاميع الذهب )------------------

        /// <summary>
        /// يبني خانات مجاميع جدول الذهب
        /// </summary>
        /// <param name="rows">
        /// الصفوف الظاهرة في الجدول
        /// </param>
        /// <param name="cancelledView">
        /// صحيح اذا كان المستخدم يعرض الملغاة فقط
        /// </param>
        /// <returns>
        /// الخانات بالترتيب مشتريات ثم مبيعات ثم صافي ثم العدد
        /// </returns>
        public static List<mSummaryItem> ForGold(IEnumerable<mGoldTransaction> rows, bool cancelledView)
        {
            // مرحلة اختيار الصفوف المحسوبة
            var counted = rows.Where(t => t.IsCancelled == cancelledView).ToList();

            // مرحلة المجاميع بالغرام وهو الوحدة المخزنة
            decimal bought = counted.Where(t => t.IsBuy).Sum(t => t.Weight);
            decimal sold = counted.Where(t => !t.IsBuy).Sum(t => t.Weight);

            string countCaption = cancelledView ? "عدد الحركات الملغاة" : "عدد الحركات الفعالة";

            return new List<mSummaryItem>
            {
                new mSummaryItem("إجمالي المشتريات", __TwoUnits(bought), enStatKind.Success),
                new mSummaryItem("إجمالي المبيعات", __TwoUnits(sold), enStatKind.Danger),
                new mSummaryItem("المتبقي من المشتريات", __TwoUnits(bought - sold), enStatKind.Gold),
                new mSummaryItem(countCaption, counted.Count.ToString(), enStatKind.Accent)
            };
        }

        #endregion

        #region ------------------( دوال مساعدة )------------------

        /// <summary>
        /// يعرض وزنا بسطرين الاول بالمثقال والثاني بالغرام
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        /// <returns>
        /// نص من سطرين
        /// </returns>
        private static string __TwoUnits(decimal grams)
        {
            return clsFormat.MithqalWithUnit(grams) + Environment.NewLine + clsFormat.GramsWithUnit(grams);
        }

        /// <summary>
        /// يجمع نصوص العملات في اسطر وعند عدم وجود اي عملة يعيد صفرا
        /// </summary>
        /// <param name="currencies">
        /// رموز العملات
        /// </param>
        /// <param name="format">
        /// دالة تنسيق عملة واحدة
        /// </param>
        /// <returns>
        /// النص النهائي
        /// </returns>
        private static string __Lines(IEnumerable<string> currencies, Func<string, string> format)
        {
            var lines = currencies.Select(format).ToList();

            // لا توجد حركات في هذه الخانة
            if (lines.Count == 0) return "0";

            return string.Join(Environment.NewLine, lines);
        }

        #endregion
    }

    #endregion
}
