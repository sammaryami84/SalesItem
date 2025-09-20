using System;
using System.ComponentModel;
using Microsoft.Maui.Controls;

namespace SalesItem
{
    public partial class MainPage : ContentPage, INotifyPropertyChanged
    {
        private bool isShowingSettings;

        /// <summary>
        /// مشخص می‌کند که آیا حالت تنظیمات فعال است یا نه
        /// </summary>
        public bool IsShowingSettings
        {
            get => isShowingSettings;
            set
            {
                if (isShowingSettings != value)
                {
                    isShowingSettings = value;
                    OnPropertyChanged(nameof(IsShowingSettings));
                }
            }
        }

        public MainPage()
        {
            InitializeComponent();
            BindingContext = this;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            AnimateBackground();
            UpdateDynamicContent(); // نمایش فرم اولیه
        }

        /// <summary>
        /// انیمیشن ساده برای حرکت تصویر بک‌گراند به چپ و راست
        /// </summary>
        private async void AnimateBackground()
        {
            while (true)
            {
                await BackgroundImage.TranslateTo(-20, 0, 5000); // حرکت به چپ
                await BackgroundImage.TranslateTo(20, 0, 5000);  // حرکت به راست
            }
        }

        /// <summary>
        /// تغییر حالت بین فرم ورود و تنظیمات
        /// </summary>
        private void OnToggleModeTapped(object sender, EventArgs e)
        {
            IsShowingSettings = !IsShowingSettings;
            UpdateDynamicContent();
        }

        /// <summary>
        /// بروزرسانی محتوای صفحه بر اساس حالت فعلی
        /// </summary>
        private void UpdateDynamicContent()
        {
            DynamicContent.Children.Clear();

            if (IsShowingSettings)
            {
                // فقط یک Entry برای تنظیمات
                DynamicContent.Children.Add(new Label
                {
                    Text = "Enter the address serviece : ",
                    FontSize = 18,
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Start ,
                    HorizontalTextAlignment = TextAlignment.End,
                    FlowDirection = FlowDirection.RightToLeft

                });

                DynamicContent.Children.Add(new Frame
                {
                    BackgroundColor = Color.FromArgb("#1E1E1E"),
                    CornerRadius = 30,
                    HeightRequest = 60,
                    Content = new Entry
                    {
                        Placeholder = "🌐 https://your-api-endpoint ",
                        Keyboard = Keyboard.Url,
                        TextColor = Colors.WhiteSmoke,
                        PlaceholderColor = Color.FromArgb("#888"),
                        BackgroundColor = Color.FromArgb("#1E1E1E"),
                        HeightRequest = 50,
                        HorizontalTextAlignment = TextAlignment.End,
                        FlowDirection = FlowDirection.RightToLeft
                    }
                });

                DynamicContent.Children.Add(new Button
                {
                    Text = "Submit",
                    BackgroundColor = Colors.MediumPurple,
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    CornerRadius = 8,
                    HeightRequest = 50
                });
            }
            else
            {
                // فرم ورود اولیه
                DynamicContent.Children.Add(new Frame
                {
                    BackgroundColor = Color.FromArgb("#1E1E1E"),
                    CornerRadius = 30,
                    HeightRequest = 60,
                    Content = new Entry
                    {
                        Placeholder = "👤 Username",
                        Keyboard = Keyboard.Email,
                        TextColor = Colors.WhiteSmoke,
                        PlaceholderColor = Color.FromArgb("#888"),
                        BackgroundColor = Color.FromArgb("#1E1E1E"),
                        HeightRequest = 50,
                        HorizontalTextAlignment = TextAlignment.End,
                        FlowDirection = FlowDirection.RightToLeft
                    }
                });

                DynamicContent.Children.Add(new Frame
                {
                    BackgroundColor = Color.FromArgb("#1E1E1E"),
                    CornerRadius = 30,
                    HeightRequest = 60,
                    Content = new Entry
                    {
                        Placeholder = " 🔐 Password ",
                        IsPassword = true,
                        TextColor = Colors.WhiteSmoke,
                        PlaceholderColor = Color.FromArgb("#888"),
                        BackgroundColor = Color.FromArgb("#1E1E1E"),
                        HeightRequest = 50,
                        HorizontalTextAlignment = TextAlignment.Start,
                        FlowDirection = FlowDirection.LeftToRight
                    }
                });

                var enterButton = new Button
                {
                    Text = "Enter",
                    BackgroundColor = Colors.MediumPurple,
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    CornerRadius = 8,
                    HeightRequest = 50
                };

                // رویداد کلیک
                enterButton.Clicked += OnEnterClicked;

                // اضافه کردن به صفحه
                DynamicContent.Children.Add(enterButton);
            }
        }

        // ✅ پیاده‌سازی درست INotifyPropertyChanged
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private async void OnEnterClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new YearlyChartPage());
        }
    }
}