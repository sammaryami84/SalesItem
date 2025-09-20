using System.Globalization;
using System.Threading;
using Microsoft.Maui.Controls;

namespace SalesItem
{
    public partial class App : Application
    {
        public App()
        {
            // تنظیم زبان پیش‌فرض فارسی
            SetLanguage("fa");

            // تنظیم تم روشن یا تاریک
            bool isDark = Preferences.Get("IsDarkTheme", false);
            SetTheme(isDark);

            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new NavigationPage(new MainPage()));
        }

        public void SetTheme(bool isDark)
        {
            var resources = Application.Current.Resources;

            // رنگ‌های عمومی
            resources["PageBackgroundColor"] = isDark ? Color.FromArgb("#121212") : Color.FromArgb("#FFFFFF");
            resources["TextPrimaryColor"] = isDark ? Color.FromArgb("#FFFFFF") : Color.FromArgb("#000000");
            resources["CardBackgroundColor"] = isDark ? Color.FromArgb("#1E1E1E") : Color.FromArgb("#FFFFFF");
            resources["DividerColor"] = isDark ? Color.FromArgb("#333333") : Color.FromArgb("#CCCCCC");

            resources["GaugeAxisColor"] = isDark ? Color.FromArgb("#1E1E1E") : Color.FromArgb("#FFFFFF");

            // رنگ‌های گرادیان نمودار
            resources["ChartGradientStart"] = isDark ? Color.FromArgb("#2C2C2C") : Color.FromArgb("#F0F4FF");
            resources["ChartGradientEnd"] = isDark ? Color.FromArgb("#1A1A1A") : Color.FromArgb("#E0E7FF");
            resources["PieCenterTitleColor"] = isDark ? Color.FromArgb("#CCCCCC") : Color.FromArgb("#666666");
            resources["PieCenterValueColor"] = isDark ? Color.FromArgb("#FFFFFF") : Color.FromArgb("#000000");
            resources["ChartBackgroundColor"] = isDark ? Color.FromArgb("#1A1A1A") : Color.FromArgb("#FFFFFF");

            // رنگ‌های اضافی
            resources["AccentColor"] = isDark ? Color.FromArgb("#BB86FC") : Color.FromArgb("#6200EE");
            resources["LabelSecondaryColor"] = isDark ? Color.FromArgb("#AAAAAA") : Color.FromArgb("#666666");
        }

        /// <summary>
        /// تنظیم زبان اپلیکیشن
        /// </summary>
        /// <param name="langCode">مثلاً "fa" یا "en"</param>
        public void SetLanguage(string langCode)
        {
            var culture = new CultureInfo(langCode);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
        }
    }
}