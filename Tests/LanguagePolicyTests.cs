using System;
using Bamex.StrandedDeep.BetterLabels;
internal static class LanguagePolicyTests
{
    private static int passed;
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        passed++; Console.WriteLine("PASS " + name);
    }
    public static void Main()
    {
        Check(LanguagePolicy.Resolve("en-DEFAULT", "Russian") == 0, "explicit EN overrides Russian OS");
        Check(LanguagePolicy.Resolve("en-DEFAULT", "German") == 0, "explicit EN overrides German OS");
        Check(LanguagePolicy.Resolve("ru-DEFAULT", "English") == 1, "explicit RU overrides English OS");
        Check(LanguagePolicy.Resolve("de-DEFAULT", "Russian") == 2, "explicit DE overrides Russian OS");
        Check(LanguagePolicy.Resolve("fr-DEFAULT", "Russian") == 0, "French fallback EN");
        Check(LanguagePolicy.Resolve("it-DEFAULT", "German") == 0, "Italian fallback EN");
        Check(LanguagePolicy.Resolve("es-DEFAULT", "Russian") == 0, "Spanish fallback EN");
        Check(LanguagePolicy.Resolve("custom/ru.txt", "Russian") == 0, "unknown explicit path fallback EN");
        Check(LanguagePolicy.Resolve(null, "Russian") == 1, "null path native OS RU");
        Check(LanguagePolicy.Resolve("", "German") == 2, "empty path native OS DE");
        Check(LanguagePolicy.Resolve(" ", "English") == 0, "whitespace path OS EN");
        Check(LanguagePolicy.Resolve("", "Japanese") == 0, "unsupported OS fallback EN");
        Check(LanguagePolicy.Resolve(null, null) == 0, "unavailable fallback EN");
        Check(LanguagePolicy.Resolve("not-ru-DEFAULT", "Russian") == 0, "no substring matching");
        Check(LanguagePolicy.Translate(0, "RU", "EN", "DE") == "EN", "translate EN");
        Check(LanguagePolicy.Translate(1, "RU", "EN", "DE") == "RU", "translate RU");
        Check(LanguagePolicy.Translate(2, "RU", "EN", "DE") == "DE", "translate DE");
        Check(LanguagePolicy.Translate(-1, "RU", "EN", "DE") == "EN", "invalid language fallback");
        Console.WriteLine("LANGUAGE_POLICY_PASS=" + passed);
    }
}
