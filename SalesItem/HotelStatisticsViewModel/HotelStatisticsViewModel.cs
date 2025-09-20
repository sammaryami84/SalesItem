// HotelStatisticsViewModel.cs
// نسخه‌ی اصلاح‌شده با قابلیت انتخاب ماه، درصدهای ماه، و فیلتر تا تیر

using RestSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SalesItem
{
    public enum ChartType { Column, Line, Spline, Step, Pie }

    public class IncomeItem
    {
        public string Period { get; set; }
        public string MonthLabel => GetPersianMonthLabelSafe(Period);
        public double IncomeROMTotal { get; set; }
        public double IncomeRSTTotal { get; set; }
        public double RoomTCPercent { get; set; }
        public double RoomOCRPercentS { get; set; }
        public double IncomeDiscountPercent { get; set; }

        public double TotalIncome => IncomeROMTotal + IncomeRSTTotal;

        public string IncomeText => $"{(long)IncomeROMTotal:N0}";
        public string RSTIncomeText => $"{(long)IncomeRSTTotal:N0}";
        public string TotalIncomeText => $"{(long)TotalIncome:N0}";

        private string GetPersianMonthLabelSafe(string period)
        {
            if (string.IsNullOrWhiteSpace(period)) return "نامشخص";
            period = period.Replace("‌", "").Replace("\u00A0", "").Replace("\u200C", "").Trim();
            var parts = period.Split(' ');
            if (parts.Length != 2) return "نامشخص";

            string[] months = {
                "فروردین","اردیبهشت","خرداد","تیر",
                "مرداد","شهریور","مهر","آبان",
                "آذر","دی","بهمن","اسفند"
            };

            var monthName = parts[0].Trim();
            return months.Contains(monthName) ? monthName : "نامشخص";
        }
    }

    public class HotelStatisticsViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<IncomeItem> MonthlyIncomes { get; } = new();

        private List<string> _availablePeriods = new();

        private string _data;
        public string Data
        {
            get => _data;
            set { _data = value; OnPropertyChanged(); }
        }

        private bool _hasData;
        public bool HasData
        {
            get => _hasData;
            set
            {
                _hasData = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsContentVisible));
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsContentVisible));
            }
        }

        public bool IsContentVisible => !IsBusy && HasData;

        public ChartType[] ChartTypes => (ChartType[])Enum.GetValues(typeof(ChartType));

        private ChartType _selectedChartType = ChartType.Column;
        public ChartType SelectedChartType
        {
            get => _selectedChartType;
            set
            {
                if (_selectedChartType == value) return;
                _selectedChartType = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsPieChartVisible));
                OnPropertyChanged(nameof(IsCartesianChartVisible));
            }
        }
        private IncomeItem _selectedIncome;
        public IncomeItem SelectedIncome
        {
            get => _selectedIncome;
            set
            {
                _selectedIncome = value;
                OnPropertyChanged(nameof(SelectedIncome));
                OnPropertyChanged(nameof(SelectedIncomeROM));
                OnPropertyChanged(nameof(SelectedIncomeRST));
                OnPropertyChanged(nameof(HasSelectedIncome));
            }
        }

        public double SelectedIncomeROM => SelectedIncome?.IncomeROMTotal ?? 0;
        public double SelectedIncomeRST => SelectedIncome?.IncomeRSTTotal ?? 0;
        public bool HasSelectedIncome => SelectedIncome != null;

        public bool IsPieChartVisible => SelectedChartType == ChartType.Pie;
        public bool IsCartesianChartVisible => SelectedChartType != ChartType.Pie;

        private string _filterYear = "1404";
        public string FilterYear
        {
            get => _filterYear;
            set
            {
                if (_filterYear == value) return;
                _filterYear = value;
                OnPropertyChanged();

                _filterYear = value;
                OnPropertyChanged();
                _ = LoadDataAsync();
                OnPropertyChanged(nameof(FilteredIncomes));
                MessagingCenter.Send(this, "RefreshChart");

            }
        }


        private int _selectedMonthIndex = 0;
        public int SelectedMonthIndex
        {
            get => _selectedMonthIndex;
            set
            {
                if (_selectedMonthIndex == value) return;
                if (value < 0 || value >= _availablePeriods.Count) return;

                _selectedMonthIndex = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedMonthLabel));
                UpdateSelectedMonthData();
                OnPropertyChanged(nameof(FilteredIncomes));
                MessagingCenter.Send(this, "RefreshChart");

            }
        }

        public string SelectedMonthLabel =>
    _availablePeriods.Count > SelectedMonthIndex
        ? _availablePeriods[SelectedMonthIndex]
        : "نامشخص";

        private double _roomTCPercent;
        public double RoomTCPercent
        {
            get => _roomTCPercent;
            set { _roomTCPercent = value; OnPropertyChanged(); }
        }

        private double _roomOCRPercentS;
        public double RoomOCRPercentS
        {
            get => _roomOCRPercentS;
            set { _roomOCRPercentS = value; OnPropertyChanged(); }
        }

        private double _incomeDiscountPercent;
        public double IncomeDiscountPercent
        {
            get => _incomeDiscountPercent;
            set { _incomeDiscountPercent = value; OnPropertyChanged(); }
        }
        public class ChartFilter : INotifyPropertyChanged
        {
            public string Label { get; set; } // "ROM" یا "RST"
            public Color Color { get; set; }

            private bool _isVisible = true;
            public bool IsVisible
            {
                get => _isVisible;
                set { _isVisible = value; OnPropertyChanged(); }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            void OnPropertyChanged([CallerMemberName] string prop = null)
                => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
        }
        public ObservableCollection<ChartFilter> ChartFilters { get; } = new()
        {
        new ChartFilter { Label = "اقامتی", Color = Color.FromArgb("#FFAAAA") },
        new ChartFilter { Label = "پذیرایی", Color = Color.FromArgb("#C68EFD") }
        };

        public ObservableCollection<IncomeItem> FilteredIncomes =>
            new ObservableCollection<IncomeItem>(
            MonthlyIncomes.Where(item =>
            (ChartFilters.First(f => f.Label == "اقامتی").IsVisible && item.IncomeROMTotal > 0) ||
            (ChartFilters.First(f => f.Label == "پذیرایی").IsVisible && item.IncomeRSTTotal > 0)
            )
        );
        public ICommand ToggleChartFilterCommand => new Command<string>(label =>
        {
            var filter = ChartFilters.FirstOrDefault(f => f.Label == label);
            if (filter != null)
            {
                filter.IsVisible = !filter.IsVisible;
                OnPropertyChanged(nameof(FilteredIncomes));
                MessagingCenter.Send(this, "RefreshChart");
                // ارسال پیام به صفحه برای تغییر سری نمودار
                MessagingCenter.Send(this, "ToggleSeries", label);
            }
        });
        public ICommand PreviousMonthCommand => new Command(() =>
        {
            if (_availablePeriods.Count == 0) return;

            SelectedMonthIndex = SelectedMonthIndex > 0
                ? SelectedMonthIndex - 1
                : _availablePeriods.Count - 1;
        });

        public ICommand NextMonthCommand => new Command(() =>
        {
            if (_availablePeriods.Count == 0) return;

            SelectedMonthIndex = SelectedMonthIndex < _availablePeriods.Count - 1
                ? SelectedMonthIndex + 1
                : 0;
        });
        public ICommand SelectYearCommand => new Command<string>(year =>
        {
            FilterYear = year;
            UpdateSelectedMonthData();
        });

        public void UpdateSelectedMonthData()
        {
            if (_availablePeriods == null || _availablePeriods.Count == 0)
                return;

            if (SelectedMonthIndex < 0 || SelectedMonthIndex >= _availablePeriods.Count)
                return;

            var targetMonthLabel = $"{GetPersianMonthLabelByIndex(SelectedMonthIndex)} {FilterYear}";

            var item = MonthlyIncomes.FirstOrDefault(i =>
                i.Period != null &&
                NormalizePeriodKey(i.Period).Contains(NormalizePeriodKey(targetMonthLabel))
            );

            RoomTCPercent = item?.RoomTCPercent ?? 0;
            RoomOCRPercentS = item?.RoomOCRPercentS ?? 0;
            IncomeDiscountPercent = item?.IncomeDiscountPercent ?? 0;

            OnPropertyChanged(nameof(FilteredIncomes));
            MessagingCenter.Send(this, "RefreshChart");
        }

        private string NormalizePeriodKey(string period)
        {
            if (string.IsNullOrWhiteSpace(period)) return "";

            // حذف کاراکترهای نامرئی و فاصله‌های خاص
            var cleaned = period
                .Replace("‌", "")
                .Replace("\u00A0", "")
                .Replace("\u200C", "")
                .Trim();

            // حذف فاصله‌های اضافی بین کلمات
            return string.Join(" ", cleaned.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
        private string GetPersianMonthLabelByIndex(int index)
        {
            string[] months = {
                "فروردین","اردیبهشت","خرداد","تیر",
                "مرداد","شهریور","مهر","آبان",
                "آذر","دی","بهمن","اسفند"
            };
            return (index >= 0 && index < months.Length) ? months[index] : "نامشخص";
        }

        private int GetMonthIndexByName(string monthName)
        {
            string[] months = {
                "فروردین","اردیبهشت","خرداد","تیر",
                "مرداد","شهریور","مهر","آبان",
                "آذر","دی","بهمن","اسفند"
            };
            return Array.IndexOf(months, monthName.Trim());
        }

        private int GetMonthIndexFromPeriod(string period)
        {
            if (string.IsNullOrWhiteSpace(period)) return -1;
            var parts = period.Split(' ');
            if (parts.Length != 2) return -1;
            return GetMonthIndexByName(parts[0]);
        }
        private async Task<List<JsonElement>> FetchMonthlyDataAsync(string year, string reportType)
        {
            var client = new RestClient("http://185.73.112.181:1111");
            var token = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjEwMCIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL3JzYSI6Imk2Rk84b1hpSFc4PSIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL2hhc2giOiJSWFVQOE9JUm1aWDhMb1JMajBoVHhGcTJLazYzQ0JxQXFLLzVEQnJxd3lGcE5rWlBPRzlZYVVoWE9EMD0iLCJleHAiOjE3ODU4NjQxNjN9.a4AtYsiJubeEiJR3vnXQ_fE1ztUmM5Qeu4X__ZUH7zw"; // ← توکن واقعی‌ات رو بذار اینجا

            var request = new RestRequest("/api/REC__FLIO/HotelStatistics", Method.Post);
            request.AddHeader("Authorization", $"Bearer {token}");

            var payload = new
            {
                BranchIds = new int[] { },
                ChartType = "IncomeAndOccupation",
                CompanyCode = 2002,
                FilterType = "Monthly",
                ForAllYear = false,
                FromDate = $"{year}0101",
                FromDate2 = $"{year}0101",
                FromYear = year,
                GroupBySalePlace = false,
                GroupByType = "Group",
                IncludeGuarantee = "All",
                IsCatering = false,
                IsDaily = false,
                IsDoGroupBySalePlace = false,
                IsGroupByDateAndSalePlace = false,
                IsGroupBySalePlaceAndDate = false,
                IsMealSelected = false,
                IsResidential = true,
                IsSalePlaceSelected = false,
                Month = "01",
                PeriodSum = true,
                ReportType = reportType, // "ROM" یا "KAL"
                SalePlaceTypeId = 0,
                SeriesType = "line",
                ShowSecondPeriod = false,
                ToDate = $"{year}1230",
                ToDate2 = $"{year}1230",
                ToYear = year,
                Token = token,
                UserName = "100",
                Year = year
            };

            request.AddJsonBody(payload);
            var response = await client.ExecuteAsync(request);

            if (!response.IsSuccessful)
            {
                System.Diagnostics.Debug.WriteLine(string.Format(
                    LocalizationHelper.GetString("ReportFetchError"),
                    reportType,
                    year,
                    response.StatusCode)); return new List<JsonElement>();
            }

            var json = JsonDocument.Parse(response.Content);
            return json.RootElement.EnumerateArray().ToList();
        }
        private List<IncomeItem> MergeMonthlyData(List<JsonElement> romItems, List<JsonElement> rstItems)
        {
            var rstMap = rstItems
                .Where(i => i.TryGetProperty("Period", out var p) && i.TryGetProperty("IncomeRSTTotal", out var r))
                .ToDictionary(
                    i => NormalizePeriodKey(i.GetProperty("Period").GetString()),
                    i => i.GetProperty("IncomeRSTTotal").GetDouble()
                );

            var result = new List<IncomeItem>();

            foreach (var item in romItems)
            {
                if (!item.TryGetProperty("Period", out var periodProp)) continue;

                var rawPeriod = periodProp.GetString();
                var period = NormalizePeriodKey(rawPeriod);

                if (string.IsNullOrWhiteSpace(period)) continue;

                // ⛔ حذف آیتم‌هایی که Period شامل "جمع" یا "کل" هست
                if (period.Contains("جمع") || period.Contains("کل")) continue;

                var incomeROM = item.TryGetProperty("IncomeROMTotal", out var romProp) ? romProp.GetDouble() : 0;
                var tc = item.TryGetProperty("RoomOCRPercent", out var tcProp) ? tcProp.GetDouble() : 0;
                var ocr = item.TryGetProperty("RoomOCRPercentS", out var ocrProp) ? ocrProp.GetDouble() : 0;
                var disc = item.TryGetProperty("IncomeDiscountPercent", out var discProp) ? discProp.GetDouble() : 0;

                var incomeRST = rstMap.TryGetValue(period, out var rstVal) ? rstVal : 0;

                result.Add(new IncomeItem
                {
                    Period = period,
                    IncomeROMTotal = incomeROM,
                    IncomeRSTTotal = incomeRST,
                    RoomTCPercent = tc,
                    RoomOCRPercentS = ocr,
                    IncomeDiscountPercent = disc
                });
            }

            return result;
        }
        public async Task LoadAllMonthlyDataAsync()
        {
            AppDataCache.MonthlyByYear.Clear();

            foreach (var year in GetRecentPersianYears())
            {
                var romItems = await FetchMonthlyDataAsync(year, "ROM");
                var rstItems = await FetchMonthlyDataAsync(year, "KAL");

                var combined = MergeMonthlyData(romItems, rstItems);
                AppDataCache.MonthlyByYear[year] = combined;
            }

            AppDataCache.IsLoaded = true;
         }

        public async Task LoadDataAsync()
        {
            IsBusy = true;

            if (AppDataCache.MonthlyByYear.TryGetValue(FilterYear, out var cached))
            {
                MonthlyIncomes.Clear();
                MessagingCenter.Send(this, "RefreshChart");
                _availablePeriods.Clear();
                SelectedMonthIndex = -1;
                RoomTCPercent = 0;
                RoomOCRPercentS = 0;
                IncomeDiscountPercent = 0;
                HasData = false;


                foreach (var item in cached)
                    MonthlyIncomes.Add(item);
                MessagingCenter.Send(this, "RefreshChart");

                _availablePeriods = MonthlyIncomes
                    .Where(i =>
                        !string.IsNullOrWhiteSpace(i.Period) &&
                        (FilterYear != "1404" || GetMonthIndexFromPeriod(i.Period) <= 3)
                    )
                    .OrderBy(i => GetMonthIndexFromPeriod(i.Period))
                    .Select(i => i.Period)
                    .Distinct()
                    .ToList();

                if (_availablePeriods.Count > 0)
                {
                    var farvardinLabel = $"فروردین {FilterYear}";
                    SelectedMonthIndex = _availablePeriods.FindIndex(p =>
                        NormalizePeriodKey(p).StartsWith(NormalizePeriodKey(farvardinLabel))
                    );
                    if (SelectedMonthIndex < 0)
                        SelectedMonthIndex = 0;

                    UpdateSelectedMonthData();
                }


                HasData = MonthlyIncomes.Count > 0;
                Data = HasData
                    ? string.Format(LocalizationHelper.GetString("MonthlyLoadSuccess"), MonthlyIncomes.Count, FilterYear)
                    : LocalizationHelper.GetString("NoMonthlyDataWarning");

            }
            else
            {
                Data = string.Format(LocalizationHelper.GetString("YearNotCachedError"), FilterYear);
                HasData = false;
            }

            IsBusy = false;
            OnPropertyChanged(nameof(FilteredIncomes));
            MessagingCenter.Send(this, "RefreshChart");
            return;
        }


        private List<string> GetRecentPersianYears()
        {
            var pc = new PersianCalendar();
            int currentYear = pc.GetYear(DateTime.Now);
            return Enumerable.Range(currentYear - 4, 5)
                             .Select(y => y.ToString())
                             .ToList();
        }


        public event PropertyChangedEventHandler PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string prop = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}