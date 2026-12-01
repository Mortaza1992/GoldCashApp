// ============================================================
// الملف مساعد حقلي الوزن
// الدور ربط حقلين لكتابة الوزن
//   حقل بالغرام وحقل بالمثقال
// وعند الكتابة في احدهما يملا الاخر تلقائيا بما يساويه
// المرجع الوحيد للقيمة المحفوظة هو حقل الغرام
// لان الوزن يخزن في قاعدة البيانات بالغرام دائما
// وحقل المثقال للعرض والادخال المريح فقط
// الحدث
// Changed
// يطلق بعد اكتمال تعبئة الحقلين ليحدث الدخول سعر الوحدة والرسائل
// ويطلق مرة واحدة فقط لكل تغيير من المستخدم
// ============================================================
using System;
using System.Windows.Controls;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة مساعد حقلي الوزن )=============================

    /// <summary>
    /// يزامن بين حقل الغرام وحقل المثقال
    /// </summary>
    public sealed class clsWeightPair
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// حقل الوزن بالغرام وهو المرجع
        /// </summary>
        private readonly TextBox __Grams;

        /// <summary>
        /// حقل الوزن بالمثقال
        /// </summary>
        private readonly TextBox __Mithqal;

        /// <summary>
        /// صحيح اثناء التعبئة البرمجية للحقل الاخر حتى لا يعاد الاستدعاء بلا نهاية
        /// </summary>
        private bool __IsSyncing;

        #endregion

        #region ------------------( الاحداث )------------------

        /// <summary>
        /// يحدث بعد تغيير الوزن وتعبئة الحقلين
        /// </summary>
        public event EventHandler Changed;

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ المساعد ويربط الحقلين
        /// </summary>
        /// <param name="grams">
        /// حقل الغرام
        /// </param>
        /// <param name="mithqal">
        /// حقل المثقال
        /// </param>
        public clsWeightPair(TextBox grams, TextBox mithqal)
        {
            __Grams = grams ?? throw new ArgumentNullException(nameof(grams));
            __Mithqal = mithqal ?? throw new ArgumentNullException(nameof(mithqal));

            __Grams.TextChanged += __OnGramsChanged;
            __Mithqal.TextChanged += __OnMithqalChanged;
        }

        #endregion

        #region ------------------( وضع الوزن وقراءته )------------------

        /// <summary>
        /// يضع وزنا بالغرام في الحقلين
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام
        /// </param>
        public void SetGrams(decimal grams)
        {
            __IsSyncing = true;

            try
            {
                __Grams.Text = clsFormat.WeightInput(grams);
                __Mithqal.Text = clsFormat.MithqalInput(grams);
            }
            finally
            {
                __IsSyncing = false;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// يقرأ الوزن بالغرام من حقل الغرام
        /// </summary>
        /// <param name="grams">
        /// الوزن بالغرام او صفر عند الفشل
        /// </param>
        /// <returns>
        /// صحيح اذا كان الحقل وزنا صالحا موجبا
        /// </returns>
        public bool TryGetGrams(out decimal grams)
        {
            return clsNumberParser.TryParseWeight(__Grams.Text, out grams);
        }

        #endregion

        #region ------------------( المزامنة )------------------

        /// <summary>
        /// المستخدم كتب في حقل الغرام فيحدث حقل المثقال
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnGramsChanged(object sender, TextChangedEventArgs e)
        {
            // التعبئة البرمجية لا تعد كتابة من المستخدم
            if (__IsSyncing) return;

            __IsSyncing = true;

            try
            {
                string text = __Grams.Text;

                // الحقل فارغ فيفرغ الحقل الاخر ايضا
                if (string.IsNullOrWhiteSpace(text))
                {
                    __Mithqal.Text = string.Empty;
                }
                // رقم صالح فيحول الى مثقال
                else if (clsNumberParser.TryParseWeight(text, out decimal grams))
                {
                    __Mithqal.Text = clsFormat.MithqalInput(grams);
                }
                // رقم ناقص مثل نقطة في النهاية فيبقى الحقل الاخر كما هو
            }
            finally
            {
                __IsSyncing = false;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// المستخدم كتب في حقل المثقال فيحدث حقل الغرام
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnMithqalChanged(object sender, TextChangedEventArgs e)
        {
            // التعبئة البرمجية لا تعد كتابة من المستخدم
            if (__IsSyncing) return;

            __IsSyncing = true;

            try
            {
                string text = __Mithqal.Text;

                // الحقل فارغ فيفرغ الحقل الاخر ايضا
                if (string.IsNullOrWhiteSpace(text))
                {
                    __Grams.Text = string.Empty;
                }
                // رقم صالح فيحول الى غرامات
                else if (clsNumberParser.TryParseWeight(text, out decimal mithqal))
                {
                    __Grams.Text = clsFormat.WeightInput(clsFormat.ToGrams(mithqal));
                }
                // رقم ناقص مثل نقطة في النهاية فيبقى الحقل الاخر كما هو
            }
            finally
            {
                __IsSyncing = false;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }

    #endregion
}
