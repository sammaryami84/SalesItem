using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using RestSharp;
using System.Collections.Generic;
using System.Net.Http;
 
namespace SalesItem
{
    public enum AnnualChartType
    {
        Column, Line, Spline, Step, Pie
    }

    public class PieChartItem
    {
        public string Label { get; set; }
        public double Value { get; set; }
    }

    public class YearlyIncomeItem : INotifyPropertyChanged
    {
        public string Year { get; set; }
        public double IncomeROMTotal { get; set; }
        public double IncomeRSTTotal { get; set; }
        public double IncomeSALTotal { get; set; }
        public double IncomeOTHTotal { get; set; }

        public string IncomeText => $"{(long)IncomeROMTotal:N0}";
        public string RSTIncomeText => $"{(long)IncomeRSTTotal:N0}";
        public double TotalIncome => IncomeROMTotal + IncomeRSTTotal + IncomeSALTotal + IncomeOTHTotal;
        public string TotalIncomeText => $"{(long)TotalIncome:N0}";

        private bool _isVisible = true;
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible != value)
                {
                    _isVisible = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class AnnualStatisticsViewModel : INotifyPropertyChanged
    {
        public Dictionary<string, YearlyIncomeItem> _cachedYearlyData = new();

        public ObservableCollection<YearlyIncomeItem> YearlyIncomes { get; } = new();

        private YearlyIncomeItem _selectedYearIncome;
        public YearlyIncomeItem SelectedYearIncome
        {
            get => _selectedYearIncome;
            set
            {
                _selectedYearIncome = value;
                OnPropertyChanged();
            }
        }

        private string _data;
        public string Data
        {
            get => _data;
            set { _data = value; OnPropertyChanged(); }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public AnnualChartType[] ChartTypes => (AnnualChartType[])Enum.GetValues(typeof(AnnualChartType));

        private AnnualChartType _selectedChartType = AnnualChartType.Column;
        public AnnualChartType SelectedChartType
        {
            get => _selectedChartType;
            set
            {
                if (_selectedChartType != value)
                {
                    _selectedChartType = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsPieChartVisible));
                    OnPropertyChanged(nameof(HasData));
                    OnPropertyChanged(nameof(IsCartesianChartVisible));
                }
            }
        }

        public bool IsPieChartVisible => SelectedChartType == AnnualChartType.Pie;
        public bool IsCartesianChartVisible => !IsPieChartVisible;
        public bool HasData => YearlyIncomes.Count > 0;

        public event PropertyChangedEventHandler PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
        public async Task LoadAnnualDataAsync()
        {
            IsBusy = true;
            try
            {
#if ANDROID
                var httpClient = new HttpClient(new Xamarin.Android.Net.AndroidMessageHandler());
                var client = new RestClient(httpClient, new RestClientOptions("http://185.73.112.181:1111")
                {
                    Timeout = TimeSpan.FromSeconds(120)
                });
#else
                var client = new RestClient(new RestClientOptions("http://185.73.112.181:1111")
                {
                    Timeout = TimeSpan.FromSeconds(120)
                });
#endif
                var requestROM = new RestRequest("/api/REC__FLIO/HotelStatistics", Method.Post);
                var token = "Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjEwMCIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL3JzYSI6IjMxRis2c0FTaTNNPSIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL2hhc2giOiJoa2p1NGZLbG9xdE42cVRtdlVUWlVVYmRtREZzaVFpeVR1N1AvRDRxYkRJek1VWXJObk5CVTJrelRUMD0iLCJleHAiOjE3ODU5NTA0OTR9.nyEXVNf3WXw1vGyIGe_UkWe597tu6KJDudUv15-8I9U";
                requestROM.AddHeader("Authorization", token);

                var payloadROM = new
                {
                    CompanyCode = 2002,
                    UserName = "100",
                    ChartType = "IncomeAndOccupation",
                    FilterType = "Yearly",
                    FromDate = "14000101",
                    ToDate = "14041229",
                    FromYear = 1400,
                    ToYear = 1404,
                    Year = "1404",
                    ForAllYear = true,
                    PeriodSum = true,
                    IsResidential = true,
                    ReportType = "ROM",
                    SeriesType = SelectedChartType.ToString().ToLower(),
                    BranchIds = Array.Empty<int>()
                };

                requestROM.AddJsonBody(payloadROM);

                var requestRST = new RestRequest("/api/REC__FLIO/HotelStatistics", Method.Post);
                requestRST.AddHeader("Authorization", token);

                var payloadRST = new
                {
                    CompanyCode = 2002,
                    UserName = "100",
                    ChartType = "CateringIncome",
                    FilterType = "Yearly",
                    FromDate = "14000101",
                    ToDate = "14041229",
                    FromYear = 1400,
                    ToYear = 1404,
                    Year = "1404",
                    ForAllYear = true,
                    PeriodSum = true,
                    IsCatering = true,
                    IsResidential = false,
                    ReportType = "KAL",
                    SeriesType = SelectedChartType.ToString().ToLower(),
                    BranchIds = Array.Empty<int>()
                };

                requestRST.AddJsonBody(payloadRST);

                var responseROM = await client.ExecuteAsync(requestROM);
                var responseRST = await client.ExecuteAsync(requestRST);

                if (responseROM.IsSuccessful && responseRST.IsSuccessful)
                {
                    try
                    {
                        var jsonDocumentROM = JsonDocument.Parse(responseROM.Content);
                        var jsonDocumentRST = JsonDocument.Parse(responseRST.Content);

                        var dataArrayROM = jsonDocumentROM.RootElement;
                        var dataArrayRST = jsonDocumentRST.RootElement;

                        var rstData = new Dictionary<string, double>();
                        foreach (var item in dataArrayRST.EnumerateArray())
                        {
                            try
                            {
                                var period = item.GetProperty("Period").GetString();
                                var incomeRST = item.GetProperty("IncomeRSTTotal").GetDouble();
                                var isHotelTotal = item.GetProperty("IsHotelTotal").GetBoolean();

                                if (!isHotelTotal && !string.IsNullOrEmpty(period))
                                {
                                    rstData[period] = incomeRST;
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"{LocalizationHelper.GetString("RstParseError")}: {ex.Message}");
                            }
                        }

                        foreach (var item in dataArrayROM.EnumerateArray())
                        {
                            AddIncome(item, rstData);
                        }

                        // ✅ فقط ۵ سال اخیر رو نگه داریم برای نمودارهای مقایسه‌ای
                        YearlyIncomes.Clear();
                        foreach (var item in _cachedYearlyData
                            .Values
                            .OrderByDescending(x => x.Year)
                            .Take(5)
                            .OrderBy(x => x.Year))
                        {
                            YearlyIncomes.Add(item);
                        }

                        // انتخاب پیش‌فرض برای PieChart
                        if (_cachedYearlyData.ContainsKey("1404"))
                            SelectedYearIncome = _cachedYearlyData["1404"];

                        OnPropertyChanged(nameof(HasData));
                        OnPropertyChanged(nameof(YearlyIncomes));
                        OnPropertyChanged(nameof(IsPieChartVisible));
                        OnPropertyChanged(nameof(IsCartesianChartVisible));

                        Data = $"✅ {LocalizationHelper.GetString("FetchSuccess")}\nتعداد رکوردها: {_cachedYearlyData.Count}";
                    }
                    catch (JsonException ex)
                    {
                        var romPreview = responseROM.Content?.Substring(0, Math.Min(200, responseROM.Content?.Length ?? 0));
                        var rstPreview = responseRST.Content?.Substring(0, Math.Min(200, responseRST.Content?.Length ?? 0));
                        Data = $"❌ {LocalizationHelper.GetString("JsonParseError")}\n{ex.Message}\n\nROM Preview:\n{romPreview}\n\nRST Preview:\n{rstPreview}";
                    }
                }
                else
                {
                    var errorMessage = "";
                    if (!responseROM.IsSuccessful)
                        errorMessage += $"{LocalizationHelper.GetString("RomError")}: {responseROM.StatusCode}\n";
                    if (!responseRST.IsSuccessful)
                        errorMessage += $"{LocalizationHelper.GetString("RstError")}: {responseRST.StatusCode}\n";


                    Data = $"❌ {LocalizationHelper.GetString("HttpError")}\n{errorMessage}";
                }
            }
            catch (Exception ex)
            {
                Data = $"❌ {LocalizationHelper.GetString("UnexpectedError")}: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ✅ متد جدید برای انتخاب سال فقط برای PieChart
        public void SetSelectedYear(string year)
        {
            if (_cachedYearlyData.TryGetValue(year, out var item))
            {
                SelectedYearIncome = item;
            }
        }

        public async Task TestHttpClientAsync()
        {
            try
            {
                var httpClient = new HttpClient();
                var response = await httpClient.GetAsync("http://185.73.112.181:1111");
                var content = await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                Data = $"{LocalizationHelper.GetString("HttpClientError")}: {ex.Message}";
            }
        }

        private void AddIncome(JsonElement item, Dictionary<string, double> rstData = null)
        {
            if (!item.TryGetProperty("IncomeROMTotal", out var incomeProp) ||
                !incomeProp.TryGetDouble(out var incomeVal))
                return;

            string label = item.TryGetProperty("Period", out var periodProp)
                    ? periodProp.GetString() ?? LocalizationHelper.GetString("UnknownLabel")
                    : LocalizationHelper.GetString("UnknownLabel");

            double incomeRST = 0;
            if (rstData != null && rstData.ContainsKey(label))
            {
                incomeRST = rstData[label];
            }

            double incomeSAL = item.TryGetProperty("IncomeSALTotal", out var salProp) && salProp.TryGetDouble(out var salVal)
                ? salVal : 0;

            double incomeOTH = item.TryGetProperty("IncomeOTHTotal", out var othProp) && othProp.TryGetDouble(out var othVal)
                ? othVal : 0;

            var incomeItem = new YearlyIncomeItem
            {
                Year = label,
                IncomeROMTotal = incomeVal,
                IncomeRSTTotal = incomeRST,
                IncomeSALTotal = incomeSAL,
                IncomeOTHTotal = incomeOTH
            };

            _cachedYearlyData[label] = incomeItem;
        }
    }
}