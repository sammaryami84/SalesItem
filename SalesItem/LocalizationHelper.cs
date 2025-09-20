using System.Globalization;

namespace SalesItem
{
    public static class LocalizationHelper
    {
        public static string GetString(string key)
        {
            return Resource1.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? $"[{key}]";
        }
    }
}