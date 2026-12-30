using System;
using System.Reflection;

namespace TslGameTrim
{
    /// <summary>The name and addresses of the program in one place.</summary>
    public static class AppInfo
    {
        public const string Name = "TslGameTrim";
        public const string ExeName = "TslGameTrim.exe";
        public const string Repository = "Artyom1337/TslGameTrim";
        public const string GitHub = "https://github.com/" + Repository;
        private const string DonatePage = "https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1";

        public static readonly string OwnExe = Assembly.GetExecutingAssembly().Location;
        public static readonly Version Version = Trim(Assembly.GetExecutingAssembly().GetName().Version);

        /// <summary>The donation page opens in the currency that suits the language; it can be changed there.</summary>
        public static string DonateUrl(string language)
        {
            string currency = language == "ru" ? "RUB" : language == "de" || language == "fr" || language == "es" ? "EUR" : "USD";
            return DonatePage + "?currency=" + currency;
        }

        private static Version Trim(Version v) { return new Version(v.Major, v.Minor, v.Build); }
    }
}
