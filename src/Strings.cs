using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace TslGameTrim
{
    /// <summary>
    /// Interface texts from src\lang. To add a language, copy en.txt to a file named
    /// after its two-letter code and translate the values; the build picks it up.
    /// The flag is assets\flags\<code>.png, 72x48.
    /// </summary>
    public static class Strings
    {
        private const string Prefix = "lang.";
        private static readonly Dictionary<string, string> English = LoadResource("en");
        private static Dictionary<string, string> current = English;

        /// <summary>Codes of the languages that are built in, English first.</summary>
        public static readonly List<string> Languages = FindLanguages();
        public static string CurrentCode { get; private set; }

        public static void Use(string code)
        {
            CurrentCode = code == "auto" ? WindowsCode : Languages.Contains(code) ? code : "en";
            current = LoadResource(CurrentCode);
        }

        /// <summary>The language of Windows, or English if there is no translation for it.</summary>
        public static string WindowsCode
        {
            get
            {
                string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return Languages.Contains(code) ? code : "en";
            }
        }

        public static IEnumerable<string> Keys { get { return English.Keys; } }

        public static string NameOf(string code) { return LoadResource(code)["language"]; }

        public static string T(string key, params object[] args)
        {
            string s;
            if (!current.TryGetValue(key, out s)) s = English[key];
            s = s.Replace("{app}", AppInfo.Name);
            return args.Length == 0 ? s : string.Format(s, args);
        }

        public static Dictionary<string, string> Parse(TextReader reader)
        {
            Dictionary<string, string> table = new Dictionary<string, string>();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int eq = line.IndexOf('=');
                if (eq > 0) table.Add(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
            }
            return table;
        }

        private static Dictionary<string, string> LoadResource(string code)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + code + ".txt"))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return Parse(r);
        }

        private static List<string> FindLanguages()
        {
            List<string> codes = new List<string>();
            foreach (string name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                if (name.StartsWith(Prefix, StringComparison.Ordinal))
                    codes.Add(name.Substring(Prefix.Length, name.Length - Prefix.Length - 4));
            codes.Sort(StringComparer.Ordinal);
            codes.Remove("en");
            codes.Insert(0, "en");
            return codes;
        }
    }
}
