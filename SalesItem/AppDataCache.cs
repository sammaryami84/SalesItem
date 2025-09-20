using System.Collections.Generic;

namespace SalesItem
{
    public static class AppDataCache
    {
        // داده‌های ماهانه برای هر سال (۱۴۰۰ تا ۱۴۰۴)
        public static Dictionary<string, List<IncomeItem>> MonthlyByYear { get; set; } = new();

        // بررسی اینکه آیا داده‌های ماهانه کامل لود شده‌اند
        public static bool IsMonthlyLoaded => MonthlyByYear.Count == 5;

        // وضعیت کلی بارگذاری (قابل کنترل دستی)
        public static bool IsLoaded { get; set; } = false;
    }
}