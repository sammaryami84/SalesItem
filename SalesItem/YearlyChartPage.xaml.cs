using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Charts;

namespace SalesItem;

public partial class YearlyChartPage : ContentPage
{
    // قفل ناوبری برای جلوگیری از دوبار اجرا
    private bool _isNavigating = false;

    private AnnualStatisticsViewModel ViewModel => BindingContext as AnnualStatisticsViewModel;

    private HashSet<string> hiddenYears = new();
    private Dictionary<string, Color> yearColorMap = new();
    private Dictionary<string, bool> seriesVisibility = new()
    {
        { "اقامت", true },
        { "پذیرایی", true },
        { "سالن", true },
        { "سایر", true }
    };
    private readonly Color romColor = Color.FromArgb("#06B6D4");
    private readonly Color rstColor = Color.FromArgb("#F59E42");
    private readonly Color salColor = Color.FromArgb("#6366F1");
    private readonly Color othColor = Color.FromArgb("#10B981");
    private string selectedYear = "";

    public YearlyChartPage()
    {
        InitializeComponent();
        BindingContext = new AnnualStatisticsViewModel();
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.SelectedChartType))
                UpdateChartSeries();
        };

        if (ViewModel.YearlyIncomes is INotifyCollectionChanged obs)
        {
            obs.CollectionChanged += async (_, __) =>
            {
                await Task.Delay(50);
                yearColorMap.Clear(); // اگر داده‌ها عوض شد، رنگ‌ها را دوباره مقداردهی کن
                UpdateChartSeries();
            };
        }

        UpdateChartSeries();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (ViewModel != null && !ViewModel.HasData)
        {
            await ViewModel.LoadAnnualDataAsync();
            UpdateChartSeries();
        }
    }

    private void UpdateChartSeries()
    {
        if (ViewModel?.YearlyIncomes == null || ViewModel.YearlyIncomes.Count == 0)
            return;

        // PieChart و راهنمای سال‌ها همیشه نمایش داده شوند
        UpdatePieChart();
        CreateLegend();

        // فقط نمودار خطی/میله‌ای و راهنمای سری‌ها با ChartType تغییر کند
        UpdateCartesianChart();
        CreateCartesianLegend();
    }

    private void UpdatePieChart()
    {
        PieChart.Series.Clear();

        if (ViewModel?.YearlyIncomes == null || ViewModel.YearlyIncomes.Count == 0)
            return;

        var item = ViewModel.SelectedYearIncome;
        if (item == null) return;
        var pieSectionColors = new Dictionary<string, Color>
    {
        { "اقامت", Color.FromArgb("#06B6D4") },
        { "پذیرایی", Color.FromArgb("#F59E42") },
        { "سالن", Color.FromArgb("#6366F1") },
        { "سایر", Color.FromArgb("#10B981") }
    };

        var pieData = new List<PieChartItem>();

        if (!hiddenYears.Contains("اقامت"))
            pieData.Add(new PieChartItem { Label = "اقامت", Value = item.IncomeROMTotal });

        if (!hiddenYears.Contains("پذیرایی"))
            pieData.Add(new PieChartItem { Label = "پذیرایی", Value = item.IncomeRSTTotal });

        if (!hiddenYears.Contains("سالن"))
            pieData.Add(new PieChartItem { Label = "سالن", Value = item.IncomeSALTotal });

        if (!hiddenYears.Contains("سایر"))
            pieData.Add(new PieChartItem { Label = "سایر", Value = item.IncomeOTHTotal });

        // ✅ تعریف رفتار انتخاب برای هندل کردن کلیک
        var selectionBehavior = new DataPointSelectionBehavior();
        selectionBehavior.SelectionChanged += OnPieSelectionChanged;

        var pieSeries = new DoughnutSeries
        {
            ItemsSource = pieData,
            XBindingPath = nameof(PieChartItem.Label),
            YBindingPath = nameof(PieChartItem.Value),
            ShowDataLabels = false,
            EnableTooltip = false,
            InnerRadius = 0.78,
            PaletteBrushes = new List<Brush>(),
            SelectionBehavior = selectionBehavior // 👈 این خط حیاتی‌ه
        };

        foreach (var itemData in pieData)
        {
            if (pieSectionColors.TryGetValue(itemData.Label, out var color))
                pieSeries.PaletteBrushes.Add(new SolidColorBrush(color));
        }

        var totalIncome = pieData.Sum(x => x.Value);

        // 🎯 اینجا رنگ‌ها رو از منابع می‌گیریم
        Color titleColor = Colors.Gray;
        Color valueColor = Colors.Black;

        if (Application.Current.Resources.TryGetValue("PieCenterTitleColor", out var titleObj) && titleObj is Color tColor)
            titleColor = tColor;

        if (Application.Current.Resources.TryGetValue("PieCenterValueColor", out var valueObj) && valueObj is Color vColor)
            valueColor = vColor;

        // ✅ حالا ساختن CenterView با رنگ‌های تم
        var centerStack = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        centerStack.Children.Add(new Label
        {
            Text = "مجموع کل",
            FontSize = 14,
            TextColor = titleColor,
            HorizontalOptions = LayoutOptions.Center
        });

        var valueLabel = new Label
        {
            Text = $"{FormatRoundedAmount(totalIncome)} ریال",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = valueColor,
            HorizontalOptions = LayoutOptions.Center
        };

        centerStack.Children.Add(valueLabel);
        pieSeries.CenterView = centerStack;

        PieChart.Series.Add(pieSeries);

        _ = AnimateNumber(valueLabel, 0, totalIncome, "ریال");
    }

    private async void OnPieSelectionChanged(object sender, ChartSelectionChangedEventArgs e)
    {
        if (PieChart.Series.Count == 0 || PieChart.Series[0] is not DoughnutSeries pieSeries)
            return;

        var visibleList = pieSeries.ItemsSource as IEnumerable<PieChartItem>;
        if (visibleList == null) return;

        var visible = visibleList.ToList();

        if (e.NewIndexes?.Count > 0 && e.NewIndexes[0] < visible.Count)
        {
            var selectedItem = visible[e.NewIndexes[0]];

            // فقط رفتن به صفحه‌ی ماهانه
            if (!string.IsNullOrEmpty(selectedYear) && !_isNavigating)
            {
                _isNavigating = true;
                await Navigation.PushAsync(new MonthlyChartPage(selectedYear, selectedItem.Label));
                _isNavigating = false;
            }
        }
    }

    private void CreateLegend()
    {
        if (LegendContainerPie == null || ViewModel?.YearlyIncomes == null || ViewModel.YearlyIncomes.Count == 0)
            return;

        LegendContainerPie.Children.Clear();

        var item = ViewModel.SelectedYearIncome;
        if (item == null) return;
        var pieSectionColors = new Dictionary<string, Color>
    {
        { "اقامت", Color.FromArgb("#06B6D4") },
        { "پذیرایی", Color.FromArgb("#F59E42") },
        { "سالن", Color.FromArgb("#6366F1") },
        { "سایر", Color.FromArgb("#10B981") }
    };

        var pieValues = new Dictionary<string, double>
    {
        { "اقامت", item.IncomeROMTotal },
        { "پذیرایی", item.IncomeRSTTotal },
        { "سالن", item.IncomeSALTotal },
        { "سایر", item.IncomeOTHTotal }
    };

        var total = pieValues.Values.Sum();

        foreach (var section in pieSectionColors.Keys)
        {
            var value = pieValues[section];
            var percent = total > 0 ? (value / total) * 100 : 0;
            var color = pieSectionColors[section];
            var isHidden = hiddenYears.Contains(section);

            var colorBox = new BoxView
            {
                Color = color,
                WidthRequest = 16,
                HeightRequest = 16,
                CornerRadius = 3,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Opacity = isHidden ? 0.3 : 1
            };

            var label = new Label
            {
                Text = $"{section} - {percent:F1}%",
                FontAttributes = FontAttributes.Bold,
                TextColor = color,
                FontSize = 16,
                VerticalOptions = LayoutOptions.Center,
                Opacity = isHidden ? 0.3 : 1
            };

            var row = new HorizontalStackLayout
            {
                Spacing = 6,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Center,
                Children = { colorBox, label }
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (s, e) =>
            {
                if (hiddenYears.Contains(section))
                    hiddenYears.Remove(section);
                else
                    hiddenYears.Add(section);

                UpdatePieChart();
                CreateLegend(); // 👈 برای به‌روزرسانی درصد و Opacity
            };
            row.GestureRecognizers.Add(tap);

            LegendContainerPie.Children.Add(row);
        }
    }

    private void EnsureYearColorMap()
    {
        if (yearColorMap.Count == 0 && ViewModel.YearlyIncomes.Count > 0)
        {
            var customColors = new List<Color>
            {
                Color.FromArgb("#06B6D4"),
                Color.FromArgb("#F59E42"),
                Color.FromArgb("#6366F1"),
                Color.FromArgb("#10B981"),
                Color.FromArgb("#F43F5E"),
                Color.FromArgb("#A21CAF"),
                Color.FromArgb("#F97316"),
                Color.FromArgb("#0EA5E9"),
            };
            for (int i = 0; i < ViewModel.YearlyIncomes.Count; i++)
            {
                var item = ViewModel.YearlyIncomes[i];
                yearColorMap[item.Year] = customColors[i % customColors.Count];
            }
        }
    }

    private void UpdateCartesianChart()
    {
        CartesianChart.Series.Clear();
        if (Application.Current.Resources.TryGetValue("CardBackgroundColor", out var bgObj) && bgObj is Color bgColor)
            CartesianChart.Background = new SolidColorBrush(bgColor);
        else
            CartesianChart.Background = new SolidColorBrush(Colors.White); // پیش‌فرض
        
        // سری اقامت
        if (seriesVisibility["اقامت"])
        {
            var behRom = new DataPointSelectionBehavior();
            behRom.SelectionChanged += OnPointSelected;

            switch (ViewModel.SelectedChartType)
            {
                case AnnualChartType.Line:
                    // Shadow under line
                    CartesianChart.Series.Add(new AreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        Fill = new SolidColorBrush(romColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new LineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 12,
                            Height = 12,
                            Fill = romColor,
                            Stroke = Colors.White,
                            StrokeWidth = 3
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["ResidentialTooltipTemplate"],
                        SelectionBehavior = behRom,
                        Label = "اقامت",
                        Fill = new SolidColorBrush(romColor)
                    });
                    break;
                case AnnualChartType.Column:
                    // Shadow bar (background, lighter)
                    
                    // Main bar (foreground, solid)
                    CartesianChart.Series.Add(new ColumnSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        ShowTrackballLabel = true,
                        CornerRadius = new CornerRadius(8),
                        Fill = new LinearGradientBrush(
                            new GradientStopCollection
                            {
                                new GradientStop(Colors.White, 0.0f),
                                new GradientStop(romColor, 1.0f)
                            },
                            new Point(0, 1), new Point(0, 0)
                        ),
                        TooltipTemplate = (DataTemplate)Resources["ResidentialTooltipTemplate"],
                        SelectionBehavior = behRom,
                        Label = "اقامت"
                    });
                    break;
                case AnnualChartType.Spline:
                    CartesianChart.Series.Add(new SplineAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        Fill = new SolidColorBrush(romColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new SplineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = romColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["ResidentialTooltipTemplate"],
                        SelectionBehavior = behRom,
                        Label = "اقامت",
                        Fill = new SolidColorBrush(romColor)
                    });
                    break;
                case AnnualChartType.Step:
                    CartesianChart.Series.Add(new StepAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        Fill = new SolidColorBrush(romColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new StepLineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeROMTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = romColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["ResidentialTooltipTemplate"],
                        SelectionBehavior = behRom,
                        Label = "اقامت",
                        Fill = new SolidColorBrush(romColor)
                    });
                    break;
            }
        }

        // سری پذیرایی
        if (seriesVisibility["پذیرایی"])
        {
            var behRst = new DataPointSelectionBehavior();
            behRst.SelectionChanged += OnPointSelected;

            switch (ViewModel.SelectedChartType)
            {
                case AnnualChartType.Line:
                    CartesianChart.Series.Add(new AreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        Fill = new SolidColorBrush(rstColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new LineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 12,
                            Height = 12,
                            Fill = rstColor,
                            Stroke = Colors.White,
                            StrokeWidth = 3
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["CateringTooltipTemplate"],
                        SelectionBehavior = behRst,
                        Label = "پذیرایی",
                        Fill = new SolidColorBrush(rstColor)
                    });
                    break;
                case AnnualChartType.Column:
                    
                    CartesianChart.Series.Add(new ColumnSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        ShowTrackballLabel = true,
                        CornerRadius = new CornerRadius(8),
                        Fill = new LinearGradientBrush(
                            new GradientStopCollection
                            {
                                new GradientStop(Colors.White, 0.0f),
                                new GradientStop(rstColor, 1.0f)
                            },
                            new Point(0, 1), new Point(0, 0)
                        ),
                        TooltipTemplate = (DataTemplate)Resources["CateringTooltipTemplate"],
                        SelectionBehavior = behRst,
                        Label = "پذیرایی"
                    });
                    break;
                case AnnualChartType.Spline:
                    CartesianChart.Series.Add(new SplineAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        Fill = new SolidColorBrush(rstColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new SplineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = rstColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["CateringTooltipTemplate"],
                        SelectionBehavior = behRst,
                        Label = "پذیرایی",
                        Fill = new SolidColorBrush(rstColor)
                    });
                    break;
                case AnnualChartType.Step:
                    CartesianChart.Series.Add(new StepAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        Fill = new SolidColorBrush(rstColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new StepLineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeRSTTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = rstColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["CateringTooltipTemplate"],
                        SelectionBehavior = behRst,
                        Label = "پذیرایی",
                        Fill = new SolidColorBrush(rstColor)
                    });
                    break;
            }
        }
        if (seriesVisibility["سالن"])
        {
            var behSal = new DataPointSelectionBehavior();
            behSal.SelectionChanged += OnPointSelected;

            switch (ViewModel.SelectedChartType)
            {
                case AnnualChartType.Line:
                    CartesianChart.Series.Add(new AreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        Fill = new SolidColorBrush(salColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new LineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = salColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["HallTooltipTemplate"],
                        SelectionBehavior = behSal,
                        Label = "سالن",
                        Fill = new SolidColorBrush(salColor)
                    });
                    break;

                case AnnualChartType.Column:
                    CartesianChart.Series.Add(new ColumnSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        ShowTrackballLabel = true,
                        CornerRadius = new CornerRadius(8),
                        Fill = new LinearGradientBrush(
                            new GradientStopCollection
                            {
                        new GradientStop(Colors.White, 0.0f),
                        new GradientStop(salColor, 1.0f)
                            },
                            new Point(0, 1), new Point(0, 0)
                        ),
                        TooltipTemplate = (DataTemplate)Resources["HallTooltipTemplate"],
                        SelectionBehavior = behSal,
                        Label = "سالن"
                    });
                    break;

                case AnnualChartType.Spline:
                    CartesianChart.Series.Add(new SplineAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        Fill = new SolidColorBrush(salColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new SplineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = salColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["HallTooltipTemplate"],
                        SelectionBehavior = behSal,
                        Label = "سالن",
                        Fill = new SolidColorBrush(salColor)
                    });
                    break;

                case AnnualChartType.Step:
                    CartesianChart.Series.Add(new StepAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        Fill = new SolidColorBrush(salColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new StepLineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeSALTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = salColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["HallTooltipTemplate"],
                        SelectionBehavior = behSal,
                        Label = "سالن",
                        Fill = new SolidColorBrush(salColor)
                    });
                    break;
            }
        }
        if (seriesVisibility["سایر"])
        {
            var behOth = new DataPointSelectionBehavior();
            behOth.SelectionChanged += OnPointSelected;

            switch (ViewModel.SelectedChartType)
            {
                case AnnualChartType.Line:
                    CartesianChart.Series.Add(new AreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        Fill = new SolidColorBrush(othColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new LineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = othColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["OtherTooltipTemplate"],
                        SelectionBehavior = behOth,
                        Label = "سایر",
                        Fill = new SolidColorBrush(othColor)
                    });
                    break;

                case AnnualChartType.Column:
                    CartesianChart.Series.Add(new ColumnSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        ShowTrackballLabel = true,
                        CornerRadius = new CornerRadius(8),
                        Fill = new LinearGradientBrush(
                            new GradientStopCollection
                            {
                        new GradientStop(Colors.White, 0.0f),
                        new GradientStop(othColor, 1.0f)
                            },
                            new Point(0, 1), new Point(0, 0)
                        ),
                        TooltipTemplate = (DataTemplate)Resources["OtherTooltipTemplate"],
                        SelectionBehavior = behOth,
                        Label = "سایر"
                    });
                    break;

                case AnnualChartType.Spline:
                    CartesianChart.Series.Add(new SplineAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        Fill = new SolidColorBrush(othColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new SplineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = othColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["OtherTooltipTemplate"],
                        SelectionBehavior = behOth,
                        Label = "سایر",
                        Fill = new SolidColorBrush(othColor)
                    });
                    break;

                case AnnualChartType.Step:
                    CartesianChart.Series.Add(new StepAreaSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        Fill = new SolidColorBrush(othColor.WithAlpha(0.18f)),
                        EnableTooltip = false,
                        Label = null
                    });
                    CartesianChart.Series.Add(new StepLineSeries
                    {
                        ItemsSource = ViewModel.YearlyIncomes,
                        XBindingPath = nameof(YearlyIncomeItem.Year),
                        YBindingPath = nameof(YearlyIncomeItem.IncomeOTHTotal),
                        ShowMarkers = true,
                        MarkerSettings = new ChartMarkerSettings
                        {
                            Width = 10,
                            Height = 10,
                            Fill = othColor,
                            Stroke = Colors.White,
                            StrokeWidth = 2
                        },
                        StrokeWidth = 4,
                        TooltipTemplate = (DataTemplate)Resources["OtherTooltipTemplate"],
                        SelectionBehavior = behOth,
                        Label = "سایر",
                        Fill = new SolidColorBrush(othColor)
                    });
                    break;
            }
        }


        CreateCartesianLegend();
    }

    private void OnPointSelected(object sender, ChartSelectionChangedEventArgs e)
    {
        if (e.NewIndexes?.Count > 0)
        {
            int idx = e.NewIndexes[0];
            YearlyIncomeItem? item = null;

            // سری مربوطه را از SelectionBehavior پیدا کن
            if (sender is DataPointSelectionBehavior dp)
            {
                var series = CartesianChart.Series
                    .OfType<ChartSeries>()
                    .FirstOrDefault(s => s.SelectionBehavior == dp);

                var items = series?.ItemsSource as IEnumerable<YearlyIncomeItem>;
                if (items != null)
                {
                    var list = items.ToList();
                    if (idx >= 0 && idx < list.Count)
                        item = list[idx];
                }
            }

            // اگر نشد، از لیست اصلی استفاده کن
            if (item == null && idx >= 0 && idx < ViewModel.YearlyIncomes.Count)
                item = ViewModel.YearlyIncomes[idx];

            SetSummaryFrames(item);
        }

        // پاک کردن انتخاب قبلی (اختیاری)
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

    private async void OnLoadDataClicked(object sender, EventArgs e)
    {
        await ViewModel.LoadAnnualDataAsync();
        yearColorMap.Clear();
        UpdateChartSeries();
    }

    private async void OnTestConnectionClicked(object sender, EventArgs e)
    {
        await ViewModel.TestHttpClientAsync();
    }

    private string FormatRoundedAmount(double amount)
    {
        return amount.ToString("N0");
    }

    // Update the AnimateNumber method to use 3 frames for faster animation.
    private async Task AnimateNumber(Label label, double from, double to, string suffix = "ریال", int duration = 800)
    {
        int frames = 3;
        double step = (to - from) / frames;
        double current = from;
        for (int i = 0; i < frames; i++)
        {
            current += step;
            label.Text = $"{FormatRoundedAmount(current)} {suffix}".Trim();
            await Task.Delay(duration / frames);
        }
        label.Text = $"{FormatRoundedAmount(to)} {suffix}".Trim();
    }
    private void OnYearSelected(object sender, CheckedChangedEventArgs e)
    {
        if (e.Value && sender is RadioButton rb)
        {
            selectedYear = rb.Value.ToString();

            // فقط PieChart باید با داده‌ی سال انتخاب‌شده آپدیت بشه
            ViewModel.SetSelectedYear(selectedYear);

            UpdatePieChart();   // 👈 PieChart با داده‌ی جدید ساخته می‌شه
            CreateLegend();     // 👈 راهنمای PieChart هم آپدیت می‌شه

            // رفتن به صفحه‌ی ماهانه (اختیاری)
        }
    }
    private void CreateCartesianLegend()
    {
        if (LegendContainerCartesian == null)
            return;

        LegendContainerCartesian.Children.Clear();

        // تعریف رنگ‌ها برای هر سری
        var seriesColors = new Dictionary<string, Color>
    {
        { "اقامت", romColor },
        { "پذیرایی", rstColor },
        { "سالن", salColor },
        { "سایر", othColor }
    };

        foreach (var kvp in seriesColors)
        {
            var key = kvp.Key;
            var color = kvp.Value;
            var isVisible = seriesVisibility.ContainsKey(key) && seriesVisibility[key];

            var colorBox = new BoxView
            {
                Color = color,
                WidthRequest = 20,
                HeightRequest = 20,
                CornerRadius = 4,
                Opacity = isVisible ? 1 : 0.3,
                Margin = new Thickness(0, 0, 8, 0)
            };

            var label = new Label
            {
                Text = key,
                FontAttributes = FontAttributes.Bold,
                TextColor = color,
                FontSize = 16,
                Opacity = isVisible ? 1 : 0.3,
                VerticalOptions = LayoutOptions.Center
            };

            var row = new HorizontalStackLayout
            {
                Spacing = 4,
                Children = { colorBox, label }
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (s, e) =>
            {
                seriesVisibility[key] = !seriesVisibility[key];
                UpdateCartesianChart();
            };
            row.GestureRecognizers.Add(tap);

            LegendContainerCartesian.Children.Add(row);
        }
    }
    private void ThemeSwitch_Toggled(object sender, ToggledEventArgs e)
    {
        Preferences.Set("IsDarkTheme", e.Value); // ذخیره انتخاب کاربر
        (Application.Current as App)?.SetTheme(e.Value); // اعمال تم جدید
        UpdateChartSeries();
    }

    private void SetSummaryFrames(YearlyIncomeItem item)
    {
        if (item == null)
        {
            LabelROM.Text = LabelRST.Text = LabelSAL.Text = LabelOTH.Text = LabelTotal.Text = "-";
            return;
        }

        LabelROM.Text = $"{FormatRoundedAmount(item.IncomeROMTotal)} ریال";
        LabelRST.Text = $"{FormatRoundedAmount(item.IncomeRSTTotal)} ریال";
        LabelSAL.Text = $"{FormatRoundedAmount(item.IncomeSALTotal)} ریال";
        LabelOTH.Text = $"{FormatRoundedAmount(item.IncomeOTHTotal)} ریال";

        double total = item.IncomeROMTotal + item.IncomeRSTTotal + item.IncomeSALTotal + item.IncomeOTHTotal;
        LabelTotal.Text = $"{FormatRoundedAmount(total)} ریال";
    }


}