// ============================================================
// الملف النافذة الرئيسية
// الدور عرض ملخص الارصدة وفتح شاشة ادارة الحسابات
// ما تعالجه هذه النافذة بعد اعادة البناء
//   تحميل البيانات بشكل غير متزامن فلا تتجمد الواجهة
//   منع تداخل عمليتي تحميل متزامنتين فتظهر النتيجة الاحدث فقط
//   عرض ارصدة كل عملة وكل عيار على حدة بدلا من جمعها معا
//   عرض حالة خطأ مع زر اعادة المحاولة اذا تعذر الاتصال بقاعدة البيانات
//   تشغيل شريط الانشغال عند وجود عملية جارية
//   تبديل الثيم بانميشن ناعم وتحديث ايقونة الزر
//   اطار نافذة مخصص بدل الشريط الابيض الاصلي مع ازرار تصغير وتكبير واغلاق
//   الصفحة الرئيسية بلا شريط تمرير وبطاقاتها داخل صندوق يكبر ويصغر مع النافذة
//   فتبقى كل البطاقات ظاهرة بكل تفاصيلها
//   بطاقة اجمالي الذهب لكل الاعيرة وبطاقات الاعيرة تعرض بالمثقال وبالغرام معا
//   زر ادارة الحسابات يتحول الى زر الرئيسية داخل ادارة الحسابات ويعيد الى الصفحة الرئيسية
//   ويعطل الزر مؤقتا عند فتح نافذة منبثقة حتى لا تغلق قبل اتمام ما فيها
// كما كانت الصفحة الرئيسية في النسخة القديمة مغطاة باللوحة الرئيسية
// ذات الخلفية المصمتة فلا تظهر ابدا وتم اصلاح ذلك
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using GoldCashApp.Core;
using GoldCashApp.Helpers;
using GoldCashApp.Services;
using GoldCashApp.UserControls;

namespace GoldCashApp
{
    #region =============================( فئة النافذة الرئيسية )=============================

    /// <summary>
    /// النافذة الرئيسية للتطبيق
    /// </summary>
    public partial class MainWindow : Window
    {
        #region ------------------( الحقول الخاصة )------------------

        /// <summary>
        /// رقم عملية التحميل الاخيرة ويستخدم لتجاهل نتائج العمليات القديمة
        /// </summary>
        private int __LoadToken;

        /// <summary>
        /// صحيح عند اول تحميل ليظهر الانميشن المتتابع مرة واحدة فقط
        /// </summary>
        private bool __FirstLoad = true;

        /// <summary>
        /// لوحة تخصيص الثيم العائمة وتنشأ عند اول فتح وتبقى بعدها لحفظ موضعها وحالتها
        /// </summary>
        private ucThemePanel __ThemePanel;

        #endregion

        #region ------------------( البناء )------------------

        /// <summary>
        /// ينشئ النافذة ويربط الخدمات
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            // ربط خدمة الاشعارات بحاويتها
            sToastService.Attach(pnlToast);

            // متابعة حالة الانشغال والثيم
            clsBusyIndicator.BusyChanged += __OnBusyChanged;
            clsThemeEngine.Changed += __OnThemeEngineChanged;
            clsNavigator.StackChanged += __OnStackChanged;
            SizeChanged += (_, __) => __FitThemePanel();
            Closed += (_, __) =>
            {
                clsBusyIndicator.BusyChanged -= __OnBusyChanged;
                clsThemeEngine.Changed -= __OnThemeEngineChanged;
                clsNavigator.StackChanged -= __OnStackChanged;

                // حفظ اخر تغيير في الثيم لم تنته مهلته
                clsThemeEngine.Flush();
            };

            // اصلاح حجم التكبير بعد انشاء النافذة الحقيقية
            SourceInitialized += (_, __) => clsWindowFrame.Attach(this);

            txtDate.Text = clsFormat.LongDate(DateTime.Now);
            __UpdateNavButton();

            Loaded += (_, __) =>
            {
                // ضبط ايقونة التكبير لان النافذة تبدأ مكبرة بمنطقة عمل الشاشة دون شريط المهام
                Window_StateChanged(this, EventArgs.Empty);

                // تطبيق نسبة حجم الواجهة ولون الثيم المحفوظين
                __ApplyEngineState();
                __RefreshDashboard();
            };
        }

        #endregion

        #region ------------------( تحميل الملخص )------------------

        /// <summary>
        /// يبدأ تحميل الملخص دون انتظار نتيجته
        /// يستخدم من الاحداث التي لا تستطيع الانتظار
        /// </summary>
        private async void __RefreshDashboard()
        {
            await LoadDashboardAsync();
        }

        /// <summary>
        /// يحمل ارصدة النقدية والذهب ويبني البطاقات
        /// </summary>
        /// <returns>
        /// مهمة تكتمل بعد عرض البطاقات
        /// </returns>
        public async Task LoadDashboardAsync()
        {
            // رقم هذه العملية لمقارنته بعد انتهاء الانتظار
            int token = ++__LoadToken;

            string error = null;
            List<mPerson> persons = null;
            List<dtoCashSummary> cash = null;
            List<dtoGoldSummary> gold = null;

            // مرحلة قراءة البيانات من قاعدة البيانات
            bool ok = await clsUiGuard.RunAsync(async () =>
            {
                persons = await sPersonService.GetAllAsync();
                cash = await sDashboardService.GetCashTotalsAsync();
                gold = await sDashboardService.GetGoldTotalsAsync();
            }, message => error = message, "تحميل الصفحة الرئيسية");

            // عملية تحميل اخرى بدأت بعد هذه فنتجاهل نتيجتها
            if (token != __LoadToken) return;

            // فشل التحميل فتعرض بطاقة الخطأ
            if (!ok)
            {
                __ShowError(error);
                return;
            }

            // مرحلة بناء البطاقات
            __BuildCards(persons, cash, gold);
        }

        /// <summary>
        /// يعرض حالة الخطأ ويخفي البطاقات
        /// </summary>
        /// <param name="message">
        /// رسالة الخطأ
        /// </param>
        private void __ShowError(string message)
        {
            txtError.Text = message;
            __ClearCards();

            // اخفاء العناوين وعرض بطاقة الخطأ
            txtSecOverview.Visibility = Visibility.Collapsed;
            cardEmpty.Visibility = Visibility.Collapsed;

            // اظهار بطاقة الخطأ بحركة كشف ان لم تكن ظاهرة
            if (cardError.Visibility != Visibility.Visible) clsFeedback.Reveal(cardError);
        }

        /// <summary>
        /// يزيل كل البطاقات الحالية
        /// </summary>
        private void __ClearCards()
        {
            pnlOverview.Children.Clear();
            pnlCash.Children.Clear();
            pnlGold.Children.Clear();
            txtSecCash.Visibility = Visibility.Collapsed;
            txtSecGold.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// يبني بطاقات الملخص من البيانات المقروءة
        /// </summary>
        /// <param name="persons">
        /// كل الحسابات
        /// </param>
        /// <param name="cash">
        /// اجمالي النقدية لكل عملة
        /// </param>
        /// <param name="gold">
        /// اجمالي الذهب لكل عيار
        /// </param>
        private void __BuildCards(List<mPerson> persons, List<dtoCashSummary> cash, List<dtoGoldSummary> gold)
        {
            __ClearCards();
            cardError.Visibility = Visibility.Collapsed;
            txtSecOverview.Visibility = Visibility.Visible;

            var animated = new List<UIElement>();

            // مرحلة بطاقة الحسابات
            int active = persons.Count(p => !p.IsDeleted);
            int cancelled = persons.Count - active;
            string accountsDetail = cancelled > 0 ? cancelled + " حساب ملغي" : "كل الحسابات فعالة";

            var accountsCard = new ucStatCard("الحسابات الفعالة", active.ToString(), accountsDetail,
                                              "", enStatKind.Accent, true);
            __AddCard(pnlOverview, accountsCard, animated);

            // مرحلة بطاقة اجمالي الذهب لكل الاعيرة بالمثقال وبالغرام
            decimal totalGold = gold.Sum(g => g.Remaining);
            decimal totalBought = gold.Sum(g => g.TotalBought);
            decimal totalSold = gold.Sum(g => g.TotalSold);

            var totalGoldCard = new ucStatCard(
                "إجمالي الذهب  كل الأعيرة",
                clsFormat.MithqalWithUnit(totalGold),
                "مشتريات " + clsFormat.WeightBoth(totalBought) + "\nمبيعات " + clsFormat.WeightBoth(totalSold),
                "◆", enStatKind.Gold, false,
                clsFormat.GramsWithUnit(totalGold));
            __AddCard(pnlOverview, totalGoldCard, animated);
            pnlOverview.Columns = 3;

            // مرحلة بطاقات النقدية
            foreach (var c in cash)
            {
                var card = new ucStatCard(
                    "رصيد " + c.CurrencyDisplay,
                    clsFormat.Money(c.Remaining, c.Currency),
                    "إيداعات " + clsFormat.Amount(c.TotalDeposit) + "\nسحوبات " + clsFormat.Amount(c.TotalWithdraw),
                    clsFormat.CurrencySymbol(c.Currency),
                    c.Remaining < 0 ? enStatKind.Danger : enStatKind.Success);

                __AddCard(pnlCash, card, animated);
            }

            pnlCash.Columns = __ColumnsFor(cash.Count);
            txtSecCash.Visibility = cash.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            // مرحلة بطاقات الذهب لكل عيار بالمثقال وبالغرام
            foreach (var g in gold)
            {
                var card = new ucStatCard(
                    "ذهب " + g.CaratDisplay,
                    clsFormat.MithqalWithUnit(g.Remaining),
                    "مشتريات " + clsFormat.WeightBoth(g.TotalBought) + "\nمبيعات " + clsFormat.WeightBoth(g.TotalSold),
                    "◆", enStatKind.Gold, false,
                    clsFormat.GramsWithUnit(g.Remaining));

                __AddCard(pnlGold, card, animated);
            }

            pnlGold.Columns = __ColumnsFor(gold.Count);
            txtSecGold.Visibility = gold.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            // حالة عدم وجود اي حركة مالية
            bool hasData = cash.Count > 0 || gold.Count > 0;
            cardEmpty.Visibility = hasData ? Visibility.Collapsed : Visibility.Visible;

            // الانميشن المتتابع عند اول تحميل فقط حتى لا يتكرر مع كل تحديث
            if (__FirstLoad)
            {
                __FirstLoad = false;
                clsPanelAnimator.StaggerIn(animated);
            }
        }

        /// <summary>
        /// يضيف بطاقة الى شبكة ويسجلها للانميشن المتتابع
        /// </summary>
        /// <param name="grid">
        /// الشبكة المتساوية الخانات
        /// </param>
        /// <param name="card">
        /// البطاقة
        /// </param>
        /// <param name="animated">
        /// قائمة العناصر المتحركة
        /// </param>
        private static void __AddCard(System.Windows.Controls.Primitives.UniformGrid grid, ucStatCard card,
                                      List<UIElement> animated)
        {
            // هامش متماثل يعوضه هامش سالب على الشبكة فلا تزيح البطاقات عن الحواف
            card.Margin = new Thickness(10, 0, 10, 20);
            grid.Children.Add(card);
            animated.Add(card);
        }

        /// <summary>
        /// يحسب عدد اعمدة صف البطاقات
        /// ثلاثة اعمدة كحد ادنى حتى لا تتمدد بطاقة واحدة على كل العرض
        /// واربعة كحد اقصى حتى تبقى النصوص واسعة وما زاد ينزل الى صف جديد
        /// </summary>
        /// <param name="count">
        /// عدد البطاقات
        /// </param>
        /// <returns>
        /// عدد الاعمدة
        /// </returns>
        private static int __ColumnsFor(int count)
        {
            return Math.Min(4, Math.Max(3, count));
        }

        #endregion

        #region ------------------( شريط الانشغال )------------------

        /// <summary>
        /// يشغل او يوقف شريط الانشغال
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnBusyChanged(object sender, EventArgs e)
        {
            // تنفيذ التغيير على خيط الواجهة
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => __OnBusyChanged(sender, e)));
                return;
            }

            var story = (Storyboard)FindResource("sbBusyBar");

            // بدء الشريط
            if (clsBusyIndicator.IsBusy)
            {
                barBusy.Visibility = Visibility.Visible;
                story.Begin(this, true);
            }
            // ايقاف الشريط
            else
            {
                story.Stop(this);
                barBusy.Visibility = Visibility.Collapsed;
            }
        }

        #endregion

        #region ------------------( زر التنقل )------------------

        /// <summary>
        /// تغيرت الشاشات المفتوحة فيحدث الزر
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnStackChanged(object sender, EventArgs e)
        {
            __UpdateNavButton();
        }

        /// <summary>
        /// يضبط نص الزر وايقونته وحالته حسب الشاشات المفتوحة
        /// داخل ادارة الحسابات يصبح الزر الرئيسية وفي الصفحة الرئيسية يفتح ادارة الحسابات
        /// ويعطل الزر عند وجود نافذة منبثقة مفتوحة
        /// </summary>
        private void __UpdateNavButton()
        {
            bool inside = clsNavigator.GetPageCount(pnlHost) > 0;

            btnNav.Content = inside ? "الرئيسية" : "إدارة الحسابات";
            btnNav.ToolTip = inside ? "العودة إلى الصفحة الرئيسية" : "فتح إدارة الحسابات";
            clsIcon.SetGlyph(btnNav, inside ? "\uE80F" : "\uE716");

            // النافذة المنبثقة قد تكون في منتصف حفظ فلا يسمح بالخروج قبل انتهائها
            btnNav.IsEnabled = !clsNavigator.HasDialog(pnlHost);
        }

        #endregion

        #region ------------------( الثيم ولوحة التخصيص )------------------

        /// <summary>
        /// ارتفاع الشريط العلوي الاصلي بالبكسل قبل تطبيق نسبة التكبير
        /// </summary>
        private const double __HeaderHeight = 76;

        /// <summary>
        /// عند تغير اعدادات الثيم يطبق ما يخص النافذة نفسها
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void __OnThemeEngineChanged(object sender, EventArgs e)
        {
            __ApplyEngineState();
        }

        /// <summary>
        /// يطبق على النافذة نسبة حجم الواجهة ولون شريط الانشغال
        /// </summary>
        private void __ApplyEngineState()
        {
            double scale = clsThemeEngine.Settings.UiScale / 100.0;

            // تغير حجم الواجهة
            if (Math.Abs(uiScale.ScaleX - scale) > 0.0001)
            {
                uiScale.ScaleX = scale;
                uiScale.ScaleY = scale;

                // منطقة سحب النافذة تتبع ارتفاع الشريط العلوي بعد التكبير
                WindowChrome chrome = WindowChrome.GetWindowChrome(this);
                if (chrome != null)
                {
                    // الكائن المجمد لا يعدل فينسخ
                    if (chrome.IsFrozen) chrome = (WindowChrome)chrome.Clone();

                    chrome.CaptionHeight = __HeaderHeight * scale;
                    WindowChrome.SetWindowChrome(this, chrome);
                }

                __FitThemePanel();
            }

            // لون شريط الانشغال يتبع لون الثيم
            gsBusyB.Color = clsThemeEngine.AccentColor;
        }

        /// <summary>
        /// يضبط ارتفاع لوحة الثيم وموضعها حتى لا تخرج من النافذة
        /// </summary>
        private void __FitThemePanel()
        {
            // اللوحة غير مفتوحة
            if (__ThemePanel == null || __ThemePanel.Visibility != Visibility.Visible) return;

            double top = Canvas.GetTop(__ThemePanel);
            __ThemePanel.SetAvailableHeight(pnlFloating.ActualHeight - (double.IsNaN(top) ? 0 : top) - 16);
            __ThemePanel.ClampToCanvas();
        }

        /// <summary>
        /// يفتح لوحة الثيم او يغلقها
        /// </summary>
        private void __ToggleThemePanel()
        {
            // مفتوحة فتغلق
            if (__ThemePanel != null && __ThemePanel.Visibility == Visibility.Visible && __ThemePanel.IsHitTestVisible)
            {
                __HideThemePanel();
                return;
            }

            // مرحلة انشاء اللوحة عند اول فتح
            if (__ThemePanel == null)
            {
                __ThemePanel = new ucThemePanel { Visibility = Visibility.Collapsed };
                __ThemePanel.CloseRequested += (_, __) => __HideThemePanel();
                __ThemePanel.DarkToggleRequested += (_, __) => clsThemeManager.ToggleAnimated(pnlThemeVeil);

                pnlFloating.Children.Add(__ThemePanel);

                // الموضع الاول تحت الشريط العلوي من جهة اليسار حيث زر الثيم
                Canvas.SetLeft(__ThemePanel, 24);
                Canvas.SetTop(__ThemePanel, __HeaderHeight * (clsThemeEngine.Settings.UiScale / 100.0) + 12);
            }

            // مرحلة اظهار اللوحة بانميشن ناعم
            __ThemePanel.Visibility = Visibility.Visible;
            __ThemePanel.IsHitTestVisible = true;
            __ThemePanel.Reload();
            __FitThemePanel();

            var move = new TranslateTransform(0, -14);
            __ThemePanel.RenderTransform = move;
            __ThemePanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)));
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-14, 0, TimeSpan.FromMilliseconds(230))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        /// <summary>
        /// يغلق لوحة الثيم بانميشن ناعم
        /// </summary>
        private void __HideThemePanel()
        {
            // اللوحة غير موجودة
            if (__ThemePanel == null) return;

            ucThemePanel panel = __ThemePanel;
            panel.IsHitTestVisible = false;

            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140));
            fade.Completed += (_, __) =>
            {
                // لو فتحت من جديد قبل انتهاء الاغلاق لا تخفى
                if (!panel.IsHitTestVisible) panel.Visibility = Visibility.Collapsed;
            };

            panel.BeginAnimation(OpacityProperty, fade);
        }

        #endregion

        #region ------------------( الاحداث )------------------

        /// <summary>
        /// زر الثيم يفتح لوحة تخصيص الثيم العائمة او يغلقها
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            __ToggleThemePanel();
        }

        /// <summary>
        /// زر تحديث الملخص
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            __RefreshDashboard();
        }

        /// <summary>
        /// زر ادارة الحسابات ويصبح زر الرئيسية داخل ادارة الحسابات
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnNav_Click(object sender, RoutedEventArgs e)
        {
            // داخل ادارة الحسابات فيعود الى الصفحة الرئيسية ويحدث الملخص لان الارصدة قد تغيرت
            if (clsNavigator.GetPageCount(pnlHost) > 0)
            {
                clsNavigator.CloseAll(pnlHost, __RefreshDashboard);
                return;
            }

            // في الصفحة الرئيسية فيفتح ادارة الحسابات ويحدث الملخص بعد اغلاقها
            clsNavigator.Open(pnlHost, new ucAccountList(), enSlideDirection.FromLeft, __RefreshDashboard);
        }

        /// <summary>
        /// زر تصغير النافذة الى شريط المهام
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            SystemCommands.MinimizeWindow(this);
        }

        /// <summary>
        /// زر التكبير والاستعادة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            // النافذة مكبرة فتعاد الى حجمها السابق
            if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);

            // النافذة بحجمها العادي فتكبر
            else SystemCommands.MaximizeWindow(this);
        }

        /// <summary>
        /// زر اغلاق النافذة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            SystemCommands.CloseWindow(this);
        }

        /// <summary>
        /// تغيرت حالة النافذة فتحدث ايقونة زر التكبير وتلميحه
        /// يحدث التغيير ايضا من الاختصارات ومن سحب النافذة الى حافة الشاشة
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Window_StateChanged(object sender, EventArgs e)
        {
            bool maximized = WindowState == WindowState.Maximized;

            // ايقونة الاستعادة عند التكبير وايقونة التكبير عند الحجم العادي
            clsIcon.SetGlyph(btnMaximize, maximized ? "\uE923" : "\uE922");
            btnMaximize.ToolTip = maximized ? "استعادة" : "تكبير";
        }

        /// <summary>
        /// اختصارات لوحة المفاتيح
        /// </summary>
        /// <param name="sender">
        /// المصدر
        /// </param>
        /// <param name="e">
        /// بيانات الحدث
        /// </param>
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // مفتاح التحديث يعمل فقط عندما لا توجد شاشة مفتوحة فوق الصفحة الرئيسية
            if (e.Key == Key.F5 && pnlHost.Children.Count == 0)
            {
                e.Handled = true;
                __RefreshDashboard();
            }
        }

        #endregion
    }

    #endregion
}
