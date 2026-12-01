// ============================================================
// الملف امتدادات معاملات الاوامر
// الدور توفير دوال مختصرة لاضافة معاملات من انواع محددة بدقة
// بدلا من الدالة العامة التي تخمن النوع من القيمة
// لان تخمين نوع القيم العشرية والنصية قد يسبب قطع الكسور
// او مشاكل في الاداء وخطط التنفيذ
// ============================================================
using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace GoldCashApp.Services
{
    #region =============================( فئة الامتدادات )=============================

    /// <summary>
    /// فئة امتدادات تضيف معاملات مضبوطة النوع الى امر قاعدة البيانات
    /// </summary>
    public static class clsSqlExtensions
    {
        #region ------------------( معاملات الادخال )------------------

        /// <summary>
        /// يضيف معاملا من نوع عدد صحيح
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddInt(this SqlCommand cmd, string name, int value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Int);
            p.Value = value;
            return p;
        }

        /// <summary>
        /// يضيف معاملا من نوع عدد صحيح يقبل الفراغ
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="value">
        /// القيمة او فارغ
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddNullableInt(this SqlCommand cmd, string name, int? value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Int);

            // القيمة الفارغة تمرر كقيمة فارغة لقاعدة البيانات
            p.Value = value.HasValue ? value.Value : DBNull.Value;
            return p;
        }

        /// <summary>
        /// يضيف معاملا من نوع عدد صحيح صغير
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddTinyInt(this SqlCommand cmd, string name, byte value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.TinyInt);
            p.Value = value;
            return p;
        }

        /// <summary>
        /// يضيف معاملا منطقيا
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddBit(this SqlCommand cmd, string name, bool value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Bit);
            p.Value = value;
            return p;
        }

        /// <summary>
        /// يضيف معاملا عشريا بدقة وتحديد خانات
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="value">
        /// القيمة
        /// </param>
        /// <param name="precision">
        /// عدد الخانات الكلي
        /// </param>
        /// <param name="scale">
        /// عدد الخانات العشرية
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddDecimal(this SqlCommand cmd, string name, decimal value, byte precision, byte scale)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Decimal);

            // ضبط الدقة والخانات قبل القيمة حتى لا تقطع الكسور
            p.Precision = precision;
            p.Scale = scale;
            p.Value = value;
            return p;
        }

        /// <summary>
        /// يضيف معاملا نصيا يونيكود يقبل الفراغ
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <param name="size">
        /// الحجم الاقصى للنص
        /// </param>
        /// <param name="value">
        /// القيمة او فارغ
        /// </param>
        /// <returns>
        /// المعامل المضاف
        /// </returns>
        public static SqlParameter AddNVarChar(this SqlCommand cmd, string name, int size, string value)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.NVarChar, size);

            // النص الفارغ تماما يمرر كقيمة فارغة
            p.Value = value == null ? DBNull.Value : value;
            return p;
        }

        #endregion

        #region ------------------( معاملات المخرجات )------------------

        /// <summary>
        /// يضيف معامل كود الارجاع
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <returns>
        /// المعامل المضاف لقراءة قيمته بعد التنفيذ
        /// </returns>
        public static SqlParameter AddReturnValue(this SqlCommand cmd)
        {
            var p = cmd.Parameters.Add("@RETURN_VALUE", SqlDbType.Int);
            p.Direction = ParameterDirection.ReturnValue;
            return p;
        }

        /// <summary>
        /// يضيف معامل مخرج من نوع عدد صحيح
        /// </summary>
        /// <param name="cmd">
        /// الامر
        /// </param>
        /// <param name="name">
        /// اسم المعامل
        /// </param>
        /// <returns>
        /// المعامل المضاف لقراءة قيمته بعد التنفيذ
        /// </returns>
        public static SqlParameter AddOutputInt(this SqlCommand cmd, string name)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Int);
            p.Direction = ParameterDirection.Output;
            return p;
        }

        #endregion
    }

    #endregion
}
