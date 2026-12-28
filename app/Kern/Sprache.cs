namespace Ancaria.Kern
{
    public static class T
    {
        static bool deutsch = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

        [System.ThreadStatic]
        static bool? hier;
        public static bool Deutsch
        {
            get => hier ?? deutsch;
            set => deutsch = value;
        }

        public static R In<R>(bool de, System.Func<R> tu)
        {
            var vor = hier;
            hier = de;
            try
            {
                return tu();
            }
            finally
            {
                hier = vor;
            }
        }

        public static string X(string de, string en) => Deutsch ? de : en;
    }
}
