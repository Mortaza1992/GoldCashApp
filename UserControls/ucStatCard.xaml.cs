// ============================================================
// الملف البطاقة الاحصائية
// الدور بطاقة تعرض رقما رئيسيا مع عنوان وتفصيل صغير ومربع ايقونة ملون
// تستخدم في الصفحة الرئيسية لعرض ارصدة العملات والعيارات
// وتتفاعل مع الفأرة بارتفاع طفيف وظل اعمق
// والرقم الكبير داخل صندوق يصغر تلقائيا اذا كان طويلا
// فلا يقطع ابدا مهما كبر المبلغ
// والعنوان وسطر التفصيل يلتفان على عدة اسطر فلا يخفى منهما شيء
// ويمكن اضافة رقم ثان تحت الرقم الرئيسي
// مثل الذهب بالمثقال في الاعلى وبالغرام تحته
// ============================================================
using System.Windows;
using System.Windows.Controls;
using GoldCashApp.Core;

namespace GoldCashApp.UserControls
{
    #region =============================( فئة البطاقة الاحصائية )=============================

    /// <summary>
    /// يوزر كنترول يعرض احصائية واحدة
    /// </summary>
    public partial class ucStatCard : UserControl
    {
        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ بطاقة احصائية
        /// </summary>
        /// <param name="caption">
        /// العنوان الصغير
        /// </param>
        /// <param name="value">
        /// الرقم الرئيسي
        /// </param>
        /// <param name="detail">
        /// سطر التفصيل اسفل الرقم
        /// </param>
        /// <param name="symbol">
        /// رمز نصي داخل مربع الايقونة مثل رمز العملة
        /// </param>
        /// <param name="kind">
        /// لون مربع الايقونة
        /// </param>
        /// <param name="iconFont">
        /// صحيح اذا كان الرمز من خط الايقونات وليس نصا عاديا
        /// </param>
        /// <param name="secondValue">
        /// رقم ثان يعرض تحت الرقم الرئيسي او فارغ اذا لم يلزم
        /// </param>
        public ucStatCard(string caption, string value, string detail, string symbol, enStatKind kind,
                          bool iconFont = false, string secondValue = null)
        {
            InitializeComponent();

            // الرمز من خط الايقونات
            if (iconFont) txtSymbol.SetResourceReference(TextBlock.FontFamilyProperty, "FontIcons");

            txtCaption.Text = caption;
            txtValue.Text = value;
            txtDetail.Text = detail;
            txtSymbol.Text = symbol;

            // اخفاء سطر التفصيل اذا كان فارغا
            if (string.IsNullOrWhiteSpace(detail)) txtDetail.Visibility = Visibility.Collapsed;

            // الرقم الثاني يظهر فقط اذا وجد
            if (!string.IsNullOrWhiteSpace(secondValue))
            {
                txtValue2.Text = secondValue;
                vbValue2.Visibility = Visibility.Visible;
            }

            // اختيار ستايل مربع الايقونة حسب النوع
            switch (kind)
            {
                case enStatKind.Success:
                    tileIcon.Style = (Style)FindResource("sIconTileSuccess");
                    break;
                case enStatKind.Gold:
                    tileIcon.Style = (Style)FindResource("sIconTileGold");
                    txtSymbol.SetResourceReference(TextBlock.ForegroundProperty, "BrGoldText");
                    break;
                case enStatKind.Danger:
                    tileIcon.Style = (Style)FindResource("sIconTileDanger");
                    break;
                default:
                    tileIcon.Style = (Style)FindResource("sIconTile");
                    break;
            }
        }

        #endregion
    }

    #endregion
}
