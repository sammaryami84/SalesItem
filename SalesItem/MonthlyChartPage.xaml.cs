using Microsoft.Maui.Controls;
using SalesItem;
using Syncfusion.Maui.Charts;
using System.Globalization;

namespace SalesItem
{
    public partial class MonthlyChartPage : ContentPage
    {
        private HotelStatisticsViewModel ViewModel;
        private ColumnSeries? romSeries;
        private ColumnSeries? rstSeries;

        public MonthlyChartPage(string selectedYear, string section)
        {
            InitializeComponent();

            // مقداردهی ViewModel قبل از BindingContext
            ViewModel = new HotelStatisticsViewModel
            {
                FilterYear = selectedYear
            };

            BindingContext = ViewModel;

            SubscribeToMessages();
        }

        private void SubscribeToMessages()
        {
            MessagingCenter.Subscribe<HotelStatisticsViewModel, string>(this, "ToggleSeries", (_, label) =>
            {
                ToggleSeriesVisibility(label);
            });

            MessagingCenter.Subscribe<HotelStatisticsViewModel>(this, "RefreshChart", sender =>
            {
                BuildMonthlyChart();
            });
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            ViewModel.IsBusy = true;

            try
            {
                if (!AppDataCache.IsLoaded)
                    await ViewModel.LoadAllMonthlyDataAsync();

                await ViewModel.LoadDataAsync();
                ViewModel.UpdateSelectedMonthData();
                BuildMonthlyChart();
            }
            catch (Exception ex)
            {
                ViewModel.Data = $"❌ خطا در بارگذاری داده‌ها:\n{ex.Message}";
            }
            finally
            {
                ViewModel.IsBusy = false;
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            MessagingCenter.Unsubscribe<HotelStatisticsViewModel, string>(this, "ToggleSeries");
            MessagingCenter.Unsubscribe<HotelStatisticsViewModel>(this, "RefreshChart");
        }

        private void BuildMonthlyChart()
        {
            bool romVisible = romSeries?.IsVisible ?? true;
            bool rstVisible = rstSeries?.IsVisible ?? true;

            MonthlyChart.Series.Clear();

            if (!ViewModel.HasData || ViewModel.FilteredIncomes.Count == 0)
                return;

            romSeries = CreateSeries(ViewModel.FilteredIncomes, nameof(IncomeItem.IncomeROMTotal), "#FFAAAA", "اقامت");
            rstSeries = CreateSeries(ViewModel.FilteredIncomes, nameof(IncomeItem.IncomeRSTTotal), "#C68EFD", "پذیرایی");

            romSeries.IsVisible = romVisible;
            rstSeries.IsVisible = rstVisible;

            MonthlyChart.Series.Add(romSeries);
            MonthlyChart.Series.Add(rstSeries);
        }

        private ColumnSeries CreateSeries(IEnumerable<IncomeItem> source, string yPath, string colorHex, string label)
        {
            var selector = new DataPointSelectionBehavior();
            selector.SelectionChanged += OnMonthlyPointSelected;

            return new ColumnSeries
            {
                ItemsSource = source,
                XBindingPath = nameof(IncomeItem.MonthLabel),
                YBindingPath = yPath,
                Fill = new SolidColorBrush(Color.FromArgb(colorHex)),
                Stroke = new SolidColorBrush(Color.FromArgb(colorHex)),
                CornerRadius = new CornerRadius(6),
                SelectionBehavior = selector,
                Label = label
            };
        }

        private void ToggleSeriesVisibility(string label)
        {
            if (label == "اقامتی" && romSeries != null)
                romSeries.IsVisible = !romSeries.IsVisible;
            else if (label == "پذیرایی" && rstSeries != null)
                rstSeries.IsVisible = !rstSeries.IsVisible;
        }

        private void OnMonthlyPointSelected(object sender, ChartSelectionChangedEventArgs e)
        {
            if (e.NewIndexes?.Count > 0)
            {
                int idx = e.NewIndexes[0];
                IncomeItem? item = null;

                if (sender is DataPointSelectionBehavior dp)
                {
                    var series = MonthlyChart.Series
                        .OfType<ChartSeries>()
                        .FirstOrDefault(s => s.SelectionBehavior == dp);

                    var items = series?.ItemsSource as IEnumerable<IncomeItem>;
                    item = items?.ElementAtOrDefault(idx);
                }

                item ??= ViewModel.MonthlyIncomes.ElementAtOrDefault(idx);
                ViewModel.SelectedIncome = item;
            }

            if (sender is DataPointSelectionBehavior dp2)
                dp2.ClearSelection();
        }

        private void OnLabelCreated(object sender, ChartAxisLabelEventArgs e)
        {
            var raw = e.Label.Replace(",", "").Replace("٬", "");
            if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
            {
                e.Label = val switch
                {
                    >= 1_000_000_000 => $"{val / 1_000_000_000:0.#} میلیارد",
                    >= 1_000_000 => $"{val / 1_000_000:0.#} میلیون",
                    >= 1_000 => $"{val / 1_000:0.#} هزار",
                    _ => val.ToString("N0", CultureInfo.InvariantCulture).Replace(",", "٬")
                };
            }
        }
        private void ThemeSwitch_Toggled(object sender, ToggledEventArgs e)
        {
            Preferences.Set("IsDarkTheme", e.Value);
            (Application.Current as App)?.SetTheme(e.Value);

            // اعمال رنگ جدید به نمودار
            var newColor = Application.Current.Resources["GaugeAxisColor"] as Color;
            radialGauge.BackgroundColor = newColor;



        }

        private void OnAxisLabelCreated(object sender, ChartAxisLabelEventArgs e)
        {
            if (double.TryParse(e.Label, out double value))
            {
                e.Label = $"{value:N0} تومان";
            }
        }
    }
}