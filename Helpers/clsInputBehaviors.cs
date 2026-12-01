// ============================================================
// الملف سلوكيات الادخال
// الدور توفير خصائص مرفقة لمربعات النص
//   الاولى تقييد الادخال بالارقام المالية او الاوزان فقط
//   مع تحويل الارقام العربية والفاصلة العربية الى لاتينية
//   ومنع كتابة خانات عشرية زائدة
//   والثانية نص تلميحي يظهر عندما يكون المربع فارغا
// هذا الملف مع محلل الارقام يمنعان خطأ قراءة الاعداد العشرية
// ============================================================
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GoldCashApp.Core;

namespace GoldCashApp.Helpers
{
    #region =============================( فئة سلوكيات الادخال )=============================

    /// <summary>
    /// فئة ساكنة تعرف الخصائص المرفقة الخاصة بمربعات النص
    /// </summary>
    public static class clsInputBehaviors
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// نمط الادخال الصالح للمبالغ
        /// اثنا عشر رقما وخانتان عشريتان
        /// </summary>
        private static readonly Regex __AmountPattern =
            new Regex(@"^\d{0,12}(\.\d{0,2})?$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// نمط الادخال الصالح للاوزان
        /// تسعة ارقام وثلاث خانات عشرية
        /// </summary>
        private static readonly Regex __WeightPattern =
            new Regex(@"^\d{0,9}(\.\d{0,3})?$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        #endregion

        #region ------------------( خاصية نمط الارقام )------------------

        /// <summary>
        /// خاصية نمط الادخال الرقمي
        /// </summary>
        public static readonly DependencyProperty ModeProperty =
            DependencyProperty.RegisterAttached(
                "Mode",
                typeof(enNumericMode),
                typeof(clsInputBehaviors),
                new PropertyMetadata(enNumericMode.None, __OnModeChanged));

        /// <summary>
        /// يقرأ نمط الادخال من عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <returns>
        /// النمط الحالي
        /// </returns>
        public static enNumericMode GetMode(DependencyObject element)
        {
            // قراءة قيمة الخاصية
            return (enNumericMode)element.GetValue(ModeProperty);
        }

        /// <summary>
        /// يضبط نمط الادخال على عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <param name="value">
        /// النمط الجديد
        /// </param>
        public static void SetMode(DependencyObject element, enNumericMode value)
        {
            // كتابة قيمة الخاصية
            element.SetValue(ModeProperty, value);
        }

        /// <summary>
        /// يربط او يفك معالجات الادخال عند تغير النمط
        /// </summary>
        /// <param name="d">
        /// مربع النص
        /// </param>
        /// <param name="e">
        /// بيانات التغيير
        /// </param>
        private static void __OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // الخاصية تعمل على مربعات النص فقط
            if (d is not TextBox tb) return;

            // فك المعالجات القديمة لمنع التكرار
            tb.PreviewTextInput -= __OnPreviewTextInput;
            DataObject.RemovePastingHandler(tb, __OnPaste);

            // ربط المعالجات عند تفعيل نمط رقمي
            if ((enNumericMode)e.NewValue != enNumericMode.None)
            {
                tb.PreviewTextInput += __OnPreviewTextInput;
                DataObject.AddPastingHandler(tb, __OnPaste);

                // تعطيل محرر الادخال حتى لا يتداخل مع الارقام
                InputMethod.SetIsInputMethodEnabled(tb, false);
            }
        }

        #endregion

        #region ------------------( خاصية النص التلميحي )------------------

        /// <summary>
        /// خاصية النص التلميحي الذي يظهر عند فراغ المربع
        /// </summary>
        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.RegisterAttached(
                "Placeholder",
                typeof(string),
                typeof(clsInputBehaviors),
                new PropertyMetadata(string.Empty));

        /// <summary>
        /// يقرأ النص التلميحي من عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <returns>
        /// النص التلميحي
        /// </returns>
        public static string GetPlaceholder(DependencyObject element)
        {
            // قراءة قيمة الخاصية
            return (string)element.GetValue(PlaceholderProperty);
        }

        /// <summary>
        /// يضبط النص التلميحي على عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <param name="value">
        /// النص التلميحي
        /// </param>
        public static void SetPlaceholder(DependencyObject element, string value)
        {
            // كتابة قيمة الخاصية
            element.SetValue(PlaceholderProperty, value);
        }

        #endregion

        #region ------------------( خاصية حالة الخطأ )------------------

        /// <summary>
        /// خاصية تحدد ان الحقل يحتوي قيمة غير صالحة
        /// وتقرؤها قوالب مربعات الادخال لتلوين الاطار بلون الخطأ
        /// </summary>
        public static readonly DependencyProperty HasErrorProperty =
            DependencyProperty.RegisterAttached(
                "HasError",
                typeof(bool),
                typeof(clsInputBehaviors),
                new PropertyMetadata(false));

        /// <summary>
        /// يقرأ حالة الخطأ من عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <returns>
        /// صحيح اذا كان الحقل في حالة خطأ
        /// </returns>
        public static bool GetHasError(DependencyObject element)
        {
            // قراءة قيمة الخاصية
            return (bool)element.GetValue(HasErrorProperty);
        }

        /// <summary>
        /// يضبط حالة الخطأ على عنصر
        /// </summary>
        /// <param name="element">
        /// العنصر
        /// </param>
        /// <param name="value">
        /// صحيح لتلوين الحقل بلون الخطأ
        /// </param>
        public static void SetHasError(DependencyObject element, bool value)
        {
            // كتابة قيمة الخاصية
            element.SetValue(HasErrorProperty, value);
        }

        #endregion

        #region ------------------( معالجات الادخال )------------------

        /// <summary>
        /// يفحص الحرف المكتوب قبل ادخاله ويحوله الى لاتيني عند الحاجة
        /// </summary>
        /// <param name="sender">
        /// مربع النص
        /// </param>
        /// <param name="e">
        /// بيانات النص المكتوب
        /// </param>
        private static void __OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var tb = (TextBox)sender;

            // توحيد الارقام والفاصلة الى الشكل اللاتيني ونقطة عشرية
            string input = clsNumberParser.NormalizeDigits(e.Text).Replace(',', '.');
            string candidate = __BuildCandidate(tb, input);

            // النص الناتج غير صالح فيمنع الحرف
            if (!__IsValidCandidate(candidate, GetMode(tb)))
            {
                e.Handled = true;
                return;
            }

            // الحرف صالح لكنه تغير بالتوحيد فندخله يدويا
            if (input != e.Text)
            {
                e.Handled = true;
                __Insert(tb, input);
            }
        }

        /// <summary>
        /// يفحص النص الملصوق ويحوله الى رقم قياسي او يلغي اللصق
        /// </summary>
        /// <param name="sender">
        /// مربع النص
        /// </param>
        /// <param name="e">
        /// بيانات اللصق
        /// </param>
        private static void __OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            var tb = (TextBox)sender;
            var mode = GetMode(tb);

            // لا يوجد نص في الحافظة فيلغى اللصق
            if (!e.SourceDataObject.GetDataPresent(DataFormats.UnicodeText, true))
            {
                e.CancelCommand();
                return;
            }

            string raw = e.SourceDataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty;

            // محاولة قراءة النص كرقم كامل بالقواعد الآمنة
            bool parsed = mode == enNumericMode.Weight
                ? clsNumberParser.TryParseWeight(raw, out decimal number)
                : clsNumberParser.TryParseAmount(raw, out number);

            // النص الملصوق ليس رقما صالحا
            if (!parsed)
            {
                e.CancelCommand();
                return;
            }

            // تحويل الرقم الى نص قياسي بنقطة عشرية
            string canonical = number.ToString(mode == enNumericMode.Weight ? "0.###" : "0.##", CultureInfo.InvariantCulture);

            // الناتج بعد اللصق يجب ان يبقى صالحا
            if (!__IsValidCandidate(__BuildCandidate(tb, canonical), mode))
            {
                e.CancelCommand();
                return;
            }

            // استبدال محتوى الحافظة بالنص القياسي
            e.DataObject = new DataObject(DataFormats.UnicodeText, canonical);
            e.FormatToApply = DataFormats.UnicodeText;
        }

        #endregion

        #region ------------------( دوال مساعدة )------------------

        /// <summary>
        /// يبني النص الذي سينتج عن ادخال نص مكان التحديد الحالي
        /// </summary>
        /// <param name="tb">
        /// مربع النص
        /// </param>
        /// <param name="input">
        /// النص المراد ادخاله
        /// </param>
        /// <returns>
        /// النص الناتج
        /// </returns>
        private static string __BuildCandidate(TextBox tb, string input)
        {
            string text = tb.Text ?? string.Empty;

            // حذف الجزء المحدد ثم ادخال النص الجديد مكانه
            return text.Remove(tb.SelectionStart, tb.SelectionLength).Insert(tb.SelectionStart, input);
        }

        /// <summary>
        /// يتحقق ان النص الناتج يطابق نمط الارقام
        /// </summary>
        /// <param name="candidate">
        /// النص الناتج
        /// </param>
        /// <param name="mode">
        /// النمط الرقمي
        /// </param>
        /// <returns>
        /// صحيح اذا كان صالحا
        /// </returns>
        private static bool __IsValidCandidate(string candidate, enNumericMode mode)
        {
            // نمط الوزن بثلاث خانات عشرية
            if (mode == enNumericMode.Weight) return __WeightPattern.IsMatch(candidate);

            // نمط المبلغ بخانتين عشريتين
            return __AmountPattern.IsMatch(candidate);
        }

        /// <summary>
        /// يدخل نصا مكان التحديد ويضع المؤشر بعده
        /// </summary>
        /// <param name="tb">
        /// مربع النص
        /// </param>
        /// <param name="input">
        /// النص المراد ادخاله
        /// </param>
        private static void __Insert(TextBox tb, string input)
        {
            int start = tb.SelectionStart;

            // استبدال التحديد بالنص الجديد
            tb.SelectedText = input;

            // وضع المؤشر بعد النص المدخل وازالة التحديد
            tb.SelectionStart = start + input.Length;
            tb.SelectionLength = 0;
        }

        #endregion
    }

    #endregion
}
