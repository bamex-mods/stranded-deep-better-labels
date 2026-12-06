using System;

namespace Bamex.StrandedDeep.BetterLabels
{
    // Pure policy, shared by editor, category/Auto text and optional settings.
    internal static class LanguagePolicy
    {
        internal static int Resolve(string selectedPath, string systemLanguage)
        {
            if (!String.IsNullOrWhiteSpace(selectedPath))
            {
                // Native official path identifiers. An unknown explicit selection
                // uses English, never the operating-system language.
                if (String.Equals(selectedPath, "ru-DEFAULT", StringComparison.Ordinal)) return 1;
                if (String.Equals(selectedPath, "de-DEFAULT", StringComparison.Ordinal)) return 2;
                return 0;
            }
            // Native empty-path behaviour uses Application.systemLanguage.
            if (String.Equals(systemLanguage, "Russian", StringComparison.Ordinal)) return 1;
            if (String.Equals(systemLanguage, "German", StringComparison.Ordinal)) return 2;
            return 0;
        }
        internal static string Translate(int language, string ru, string en, string de)
        {
            return language == 1 ? ru : language == 2 ? de : en;
        }
    }
}
