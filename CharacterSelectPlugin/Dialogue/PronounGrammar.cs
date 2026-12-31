using System;
using System.Collections.Generic;
using System.Text;

namespace CharacterSelectPlugin.Dialogue
{
    public static class PronounGrammar
    {
        private static readonly Dictionary<string, string> Irregular = new(StringComparer.OrdinalIgnoreCase)
        {
            ["is"] = "are",
            ["was"] = "were",
            ["has"] = "have",
            ["does"] = "do",
            ["isn't"] = "aren't",
            ["wasn't"] = "weren't",
            ["hasn't"] = "haven't",
            ["doesn't"] = "don't",
        };

        // never third-person verbs
        private static readonly HashSet<string> NotVerbs = new(StringComparer.OrdinalIgnoreCase)
        {
            "this", "thus", "yes", "us", "his", "its", "hers", "as", "was", "has", "is", "does", "always",
            "perhaps", "sometimes", "besides", "unless", "towards", "upwards", "lest", "whilst", "amidst",
            "plus", "versus", "series", "species", "news", "whereas", "alas", "ours", "yours",
            "theirs", "themselves", "themself", "ourselves", "yourselves", "less", "across", "thanks",
        };

        private static readonly HashSet<string> Adverbs = new(StringComparer.OrdinalIgnoreCase)
        {
            "also", "never", "still", "always", "often", "just", "only", "even", "now", "then", "truly",
            "really", "already", "certainly", "surely", "simply", "clearly", "soon", "once", "again", "too",
            "not", "ever", "seldom", "rarely", "sure", "no", "doubtless", "likely", "probably", "perhaps",
        };

        private static readonly HashSet<string> LyVerbs = new(StringComparer.OrdinalIgnoreCase)
        {
            "apply", "comply", "imply", "multiply", "rally", "reply", "supply",
        };

        private static readonly HashSet<string> KeepTheyWhoAfter = new(StringComparer.OrdinalIgnoreCase)
        {
            "is", "was", "are", "were", "not", "'tis", "'twas", "as", "than",
        };

        private static readonly HashSet<string> Participles = new(StringComparer.OrdinalIgnoreCase)
        {
            "been", "got", "gotten", "seen", "done", "had", "made", "taken", "come", "gone", "given",
            "known", "shown", "grown", "become", "spent", "left", "lost", "met", "kept", "won", "heard",
            "told", "said", "brought", "thought", "caught", "bought", "fought", "sought", "built", "held",
            "led", "read", "run", "set", "put", "cut", "hit", "let", "felt", "dealt", "meant", "sent",
            "sold", "stood", "understood", "worn", "written", "spoken", "broken", "chosen", "driven",
            "eaten", "fallen", "forgotten", "hidden", "ridden", "risen", "stolen", "sworn", "thrown",
            "woken", "begun", "drunk", "sung", "sunk", "swum", "found", "bound", "wound", "struck",
            "slain", "beaten", "bitten", "borne", "sat", "slept", "swept", "wept", "crept", "leapt",
            "learnt", "burnt", "dreamt", "paid", "laid", "fled", "bled", "shot", "lit", "torn", "worn",
            "shaken", "proven", "gathered",
        };

        private static readonly HashSet<string> IesToIe = new(StringComparer.OrdinalIgnoreCase)
        {
            "lies", "dies", "ties", "vies", "pies",
        };

        // relative "who" follows
        public static bool StartsWithRelative(string text)
        {
            int i = 0;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            int end = WordEnd(text, i);
            if (end == i) return false;
            var word = text[i..end];
            return word.Equals("who", StringComparison.OrdinalIgnoreCase)
                || word.Equals("whom", StringComparison.OrdinalIgnoreCase)
                || word.Equals("whose", StringComparison.OrdinalIgnoreCase);
        }

        public static bool SubjectToOne(StringBuilder pending, string subject)
        {
            int start = pending.Length - subject.Length;
            if (start < 0 || !pending.ToString(start, subject.Length).Equals(subject, StringComparison.OrdinalIgnoreCase)) return false;
            if (start > 0 && char.IsLetter(pending[start - 1])) return false;

            int end = start;
            while (end > 0 && char.IsWhiteSpace(pending[end - 1])) end--;
            int word = end;
            while (word > 0 && (char.IsLetter(pending[word - 1]) || pending[word - 1] == '\'')) word--;
            if (KeepTheyWhoAfter.Contains(pending.ToString(word, end - word))) return false;

            var one = MatchCase(pending.ToString(start, subject.Length), "one");
            pending.Remove(start, subject.Length);
            pending.Append(one);
            return true;
        }

        public static string FixVerbAfterWho(string text, PronounSet set)
        {
            int i = 0;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            int end = WordEnd(text, i);
            return text[i..end].Equals("who", StringComparison.OrdinalIgnoreCase)
                ? text[..end] + FixLeadingVerb(text[end..], set)
                : text;
        }

        // auxiliary before the pronoun
        public static int TrailingAuxiliaryStart(StringBuilder pending, bool replacementHasSpace)
        {
            int end = pending.Length;
            while (end > 0 && char.IsWhiteSpace(pending[end - 1])) end--;
            if (end == 0) return -1;
            if (end == pending.Length && !replacementHasSpace) return -1;
            int start = end;
            while (start > 0 && (char.IsLetter(pending[start - 1]) || pending[start - 1] == '\'')) start--;
            if (start == end) return -1;
            if (start > 0 && !char.IsWhiteSpace(pending[start - 1])) return -1;
            var word = pending.ToString(start, end - start);
            return Irregular.ContainsKey(word) ? start : -1;
        }

        public static void FixTrailingAuxiliary(StringBuilder pending, int start)
        {
            int end = start;
            while (end < pending.Length && (char.IsLetter(pending[end]) || pending[end] == '\'')) end++;
            var word = pending.ToString(start, end - start);
            if (!Irregular.TryGetValue(word, out var plural)) return;
            pending.Remove(start, end - start);
            pending.Insert(start, MatchCase(word, plural));
        }

        // verb after a rewritten subject
        public static string FixLeadingVerb(string text, PronounSet set)
        {
            if (!set.IsPlural || text.Length == 0) return text;

            int i = 0;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            if (i >= text.Length) return text;

            if (text.AsSpan(i).StartsWith("'s", StringComparison.Ordinal))
            {
                int j = i + 2;
                if (j >= text.Length || !char.IsLetter(text[j]))
                {
                    string suffix = IsPerfect(text, j) ? "'ve" : "'re";
                    return string.Concat(text.AsSpan(0, i), suffix, text.AsSpan(j));
                }
            }

            int start = i;
            int end = WordEnd(text, start);
            if (end == start) return text;
            string word = text[start..end];

            if (IsAdverb(word))
            {
                int s2 = end;
                while (s2 < text.Length && char.IsWhiteSpace(text[s2])) s2++;
                int e2 = WordEnd(text, s2);
                if (e2 > s2)
                {
                    string w2 = text[s2..e2];
                    var fixed2 = Conjugate(w2);
                    if (fixed2 != null)
                        return string.Concat(text.AsSpan(0, s2), fixed2, text.AsSpan(e2));
                }
                return text;
            }

            var fixedWord = Conjugate(word);
            return fixedWord == null ? text : string.Concat(text.AsSpan(0, start), fixedWord, text.AsSpan(end));
        }

        private static bool IsAdverb(string word) =>
            Adverbs.Contains(word)
            || (word.Length > 4 && word.EndsWith("ly", StringComparison.OrdinalIgnoreCase) && !LyVerbs.Contains(word));

        private static string? Conjugate(string word)
        {
            if (Irregular.TryGetValue(word, out var irregular))
                return MatchCase(word, irregular);
            if (word.Length < 4 || NotVerbs.Contains(word)) return null;
            if (word.Contains('\'')) return null;
            if (!char.IsLetter(word[^1]) || char.ToLowerInvariant(word[^1]) != 's') return null;
            if (char.IsUpper(word[0]) && word.Length > 1 && !char.IsUpper(word[1])) return null;
            var lower = word.ToLowerInvariant();
            string stem;
            if (lower.EndsWith("ss") || lower.EndsWith("us") || lower.EndsWith("is")) return null;
            if (IesToIe.Contains(lower)) stem = lower[..^1];
            else if (lower.EndsWith("ies") && lower.Length > 4) stem = lower[..^3] + "y";
            else if (lower.EndsWith("sses") || lower.EndsWith("shes") || lower.EndsWith("ches") || lower.EndsWith("xes") || lower.EndsWith("zes") || lower.EndsWith("oes"))
                stem = lower[..^2];
            else stem = lower[..^1];
            return MatchCase(word, stem);
        }

        // 's + participle = has, except passives ("made of")
        private static bool IsPerfect(string text, int from)
        {
            var word = NextWord(text, ref from);
            if (word != null && Adverbs.Contains(word)) word = NextWord(text, ref from);
            if (string.IsNullOrEmpty(word)) return false;
            bool participle = Participles.Contains(word);
            if (!participle)
            {
                var lower = word.ToLowerInvariant();
                participle = lower.Length > 4 && (lower.EndsWith("ed") || lower.EndsWith("en"));
            }
            if (!participle) return false;
            var after = NextWord(text, ref from);
            return !(after is not null && (after.Equals("of", StringComparison.OrdinalIgnoreCase) || after.Equals("by", StringComparison.OrdinalIgnoreCase)));
        }

        private static string? NextWord(string text, ref int from)
        {
            while (from < text.Length && !char.IsLetter(text[from])) from++;
            int end = WordEnd(text, from);
            if (end == from) return null;
            var word = text[from..end];
            from = end;
            return word;
        }

        private static int WordEnd(string text, int start)
        {
            int end = start;
            while (end < text.Length && (char.IsLetter(text[end]) || text[end] == '\''))
                end++;
            return end;
        }

        private static string MatchCase(string source, string value)
        {
            if (value.Length == 0) return value;
            if (source.Length > 0 && char.IsUpper(source[0]))
                return char.ToUpperInvariant(value[0]) + value[1..];
            return value;
        }

        public static string MatchLeadingCase(string source, string value)
        {
            if (value.Length == 0 || source.Length == 0) return value;
            if (char.IsUpper(source[0]) && !char.IsUpper(value[0]))
                return char.ToUpperInvariant(value[0]) + value[1..];
            return value;
        }

        public static bool NeedsAn(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            return "aeiouAEIOU".IndexOf(word[0]) >= 0;
        }

        // "a " at the end of the pending text becomes "an "
        public static void FixArticle(StringBuilder pending, bool replacementHasSpace)
        {
            int n = pending.Length;
            int i = n;
            while (i > 0 && pending[i - 1] == ' ') i--;
            if (i == 0) return;
            if (i == n && !replacementHasSpace) return;
            if (pending[i - 1] != 'a' && pending[i - 1] != 'A') return;
            if (i >= 2 && !char.IsWhiteSpace(pending[i - 2])) return;
            pending.Insert(i, 'n');
        }
    }
}
