using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ClassicCity.Game
{
    public enum Language { Spanish, English }

    /// <summary>
    /// Game languages. The Spanish (rioplatense) text is written in the code and is the key; every other
    /// language is a table from that text to its translation (gettext style), in <see cref="LocTables"/>.
    /// Widgets translate what they show, so most code just writes Spanish; texts with numbers go through
    /// <see cref="F"/> with {0}-style holes. The first run follows the phone's language (Spanish for any
    /// Spanish-speaking setting, English otherwise); the menu can change it and the choice is kept.
    /// </summary>
    public static class Loc
    {
        const string Pref = "lang";
        static bool loaded;
        static Language current;

        public static readonly Language[] All = { Language.Spanish, Language.English };

        /// <summary>Raised after the language changes; skins rebuild their HUD.</summary>
        public static event Action Changed;

        public static Language Current
        {
            get
            {
                if (!loaded) Load();
                return current;
            }
        }

        /// <summary>Name of a language in that language.</summary>
        public static string NativeName(Language l) => l == Language.Spanish ? "Español" : "English";

        static void Load()
        {
            loaded = true;
            int saved = PlayerPrefs.GetInt(Pref, -1);
            if (saved >= 0 && saved < All.Length) { current = (Language)saved; return; }
            var sys = Application.systemLanguage;
            current = sys == SystemLanguage.Spanish || sys == SystemLanguage.Catalan || sys == SystemLanguage.Basque
                ? Language.Spanish : Language.English;
        }

        public static void Set(Language l)
        {
            if (!loaded) Load();
            if (l == current) return;
            current = l;
            PlayerPrefs.SetInt(Pref, (int)l);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>For tests and tools: switch without saving the player's choice.</summary>
        public static void SetForSession(Language l)
        {
            loaded = true;
            if (l == current) return;
            current = l;
            Changed?.Invoke();
        }

        /// <summary>Spanish text → the current language. Unknown texts (names, numbers) come back as they are.</summary>
        public static string T(string es)
        {
            if (string.IsNullOrEmpty(es) || Current == Language.Spanish) return es;
            var table = LocTables.For(current);
            if (table != null && table.TryGetValue(es, out var t)) return t;
            if (HasLetters(es)) Missing.Add(es);
            return es;
        }

        /// <summary>
        /// Same Spanish word, different meaning by place: <c>TC("map", "Bomberos")</c> is the fire coverage map,
        /// while plain "Bomberos" is the fire station. Looks up "context|text" first.
        /// </summary>
        public static string TC(string context, string es)
        {
            if (string.IsNullOrEmpty(es) || Current == Language.Spanish) return es;
            var table = LocTables.For(current);
            if (table != null && table.TryGetValue(context + "|" + es, out var t)) return t;
            return T(es);
        }

        /// <summary>Translated format: <c>Loc.F("Impuestos: {0}%", tax)</c>.</summary>
        public static string F(string es, params object[] args) => string.Format(CultureInfo.InvariantCulture, T(es), args);

        /// <summary>Texts shown in a non-Spanish language without a translation (the tests check it stays empty).</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();

        static bool HasLetters(string s)
        {
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        /// <summary>Thousands separator: 1.234.567 in Spanish, 1,234,567 in English.</summary>
        public static char ThousandsSeparator => Current == Language.Spanish ? '.' : ',';
    }
}
