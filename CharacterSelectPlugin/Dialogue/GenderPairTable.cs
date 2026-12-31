using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CharacterSelectPlugin.Dialogue
{
    public enum PairKind
    {
        Subject,
        Pronoun,
        Contraction,
        Vocative,
        Noun,
    }

    // keyed on the game's own (female, male) branch text
    public static class GenderPairTable
    {
        private readonly record struct Entry(string Template, PairKind Kind);

        private static readonly Dictionary<(string, string), Entry> Entries = new();

        static GenderPairTable()
        {
            void Add(string f, string m, string template, PairKind kind) => Entries[(f, m)] = new Entry(template, kind);
            void Title(params string[] pairs)
            {
                for (int i = 0; i + 1 < pairs.Length; i += 2) Add(pairs[i], pairs[i + 1], "{title}", PairKind.Vocative);
            }

            // pronouns
            Add("she", "he", "{subj}", PairKind.Subject);
            Add("she", "'e", "{subj}", PairKind.Subject);
            Add("her", "his", "{poss}", PairKind.Pronoun);
            Add("'er", "'is", "{poss}", PairKind.Pronoun);
            Add("her", "him", "{obj}", PairKind.Pronoun);
            Add("'er", "'im", "'em", PairKind.Pronoun);
            Add("hers", "his", "{possp}", PairKind.Pronoun);
            Add("herself", "himself", "{refl}", PairKind.Pronoun);
            Add("'erself", "'imself", "{refl}", PairKind.Pronoun);
            Add("she's", "he's", "{subj}", PairKind.Contraction);
            Add("she's", "'e's", "{subj}", PairKind.Contraction);
            Add("she'll", "he'll", "{subj}'ll", PairKind.Pronoun);
            Add("sh-she'll", "h-he'll", "{subj}'ll", PairKind.Pronoun);
            Add("she'd", "he'd", "{subj}'d", PairKind.Pronoun);
            Add("she herself", "he himself", "{subj} {refl}", PairKind.Subject);
            Add("her, she", "him, he", "{obj}, {subj}", PairKind.Subject);
            Add("her her", "him his", "{obj} {poss}", PairKind.Pronoun);
            Add("what's-her-face", "what's-his-face", "what's-{poss}-face", PairKind.Pronoun);

            // people
            Add("woman", "man", "person", PairKind.Noun);
            Add("women", "men", "people", PairKind.Noun);
            Add("woman's", "man's", "person's", PairKind.Noun);
            Add("lady", "gentleman", "person", PairKind.Noun);
            Add("woman", "bloke", "person", PairKind.Noun);
            Add("woman", "fellow", "person", PairKind.Noun);
            Add("person", "fellow", "person", PairKind.Noun);
            Add("person", "cove", "person", PairKind.Noun);
            Add("woman herself", "man himself", "person {refl}", PairKind.Noun);
            Add("woman and her", "man and his", "person and {poss}", PairKind.Noun);
            Add("woman to her", "man to his", "person to {poss}", PairKind.Noun);
            Add("my good woman", "my good man", "my good {title}", PairKind.Vocative);
            Add("adventure-woman", "adventure-man", "adventurer", PairKind.Noun);
            Add("madwoman", "madman", "lunatic", PairKind.Noun);

            // trades
            Add("craftswoman", "craftsman", "crafter", PairKind.Noun);
            Add("craftswomen", "craftsmen", "crafters", PairKind.Noun);
            Add("tradeswoman", "tradesman", "trader", PairKind.Noun);
            Add("huntswoman", "huntsman", "hunter", PairKind.Noun);
            Add("fisherwoman", "fisherman", "fisher", PairKind.Noun);
            Add("postwoman", "postman", "courier", PairKind.Noun);
            Add("businesswoman", "businessman", "businessperson", PairKind.Noun);
            Add("guildswoman", "guildsman", "guild member", PairKind.Noun);
            Add("bondswoman", "bondsman", "bondservant", PairKind.Noun);
            Add("maidservant", "manservant", "servant", PairKind.Noun);
            Add("scullery maid", "manservant", "servant", PairKind.Noun);
            Add("piscatrix", "piscator", "angler", PairKind.Noun);
            Add("heroine", "hero", "hero", PairKind.Noun);
            Add("heroines", "heroes", "heroes", PairKind.Noun);
            Add("heiress", "heir", "heir", PairKind.Noun);
            Add("queen", "king", "monarch", PairKind.Noun);

            // family
            Add("daughter", "son", "child", PairKind.Noun);
            Add("daughters", "sons", "children", PairKind.Noun);
            Add("child", "son", "child", PairKind.Noun);
            Add("mother", "father", "parent", PairKind.Noun);
            Add("siblings", "brothers", "siblings", PairKind.Noun);
            Add("sister-in-arms", "brother-in-arms", "comrade-in-arms", PairKind.Noun);

            // forms of address, all take the configured title
            Title("madam", "sir", "miss", "sir", "lass", "lad", "milady", "milord", "lady", "lord",
                  "sister", "brother", "girl", "boy", "miss", "mister", "m'lady", "m'lord", "ma'am", "sir",
                  "lass", "son", "lady", "man", "lady", "sir", "mistress", "master", "madam", "master",
                  "lassie", "laddie", "miss", "mate", "madam", "sirrr", "milady", "sir", "lass", "mate",
                  "miss", "son", "lass", "bloke", "lady", "fellow", "girl", "lad", "lady", "mister",
                  "miss", "lad", "lass", "colt", "lass", "fellow", "missy", "sonny", "missus", "mister",
                  "girl", "man", "missy", "mate", "missus", "guv", "dear", "sir", "madame", "sir",
                  "missy", "son", "miss", "man", "lassie", "fella", "lass", "man", "lady", "master",
                  "lass", "cove", "lady", "chap", "lady", "ser", "missy", "mister", "missy", "laddie",
                  "lass", "feller", "lass", "laddie", "lass", "matey", "lass", "fella", "dove", "colt",
                  "girl", "mate", "girl", "son", "dear", "kid", "miss", "kid", "ms.", "mr.", "girl", "my lad",
                  "milady", "good sir", "milady", "fine sir", "milady", "kind sir", "my lady", "sir",
                  "young miss", "young man", "wench", "boy", "lass", "boy", "cutie", "handsome",
                  "darlin'", "feller", "girl", "guy", "gal", "guy", "gal", "fella", "chapette", "chap",
                  "missh", "mishter", "madam", "good sir", "madam", "sire", "lass", "me young colt",
                  "little lady", "big fella", "lady", "friend", "sister", "son", "lass.", "lad",
                  "lassie", "lad", "girl", "fellow", "lady", "bloke", "woman", "sir");

            Add("my lady", "my lord", "my {title}", PairKind.Vocative);
            Add("my lady", "good sir", "my {title}", PairKind.Vocative);
            Add("my lady", "my fine fellow", "my {title}", PairKind.Vocative);
            Add("my lady most gallant", "my good man", "my {title}", PairKind.Vocative);
            Add("good lady", "good sir", "good {title}", PairKind.Vocative);
            Add("old girl", "old boy", "old {title}", PairKind.Vocative);
            Add("dear lady", "good sir", "dear {title}", PairKind.Vocative);
            Add("dear lady", "good fellow", "dear {title}", PairKind.Vocative);
            Add("dear lady", "good man", "dear {title}", PairKind.Vocative);
            Add("my dear lady", "my good sir", "my dear {title}", PairKind.Vocative);
            Add("my dear lady", "good sir", "my dear {title}", PairKind.Vocative);
            Add("my good lady", "my good sir", "my good {title}", PairKind.Vocative);
            Add("my good lady", "kind sir", "my good {title}", PairKind.Vocative);
            Add("my fair lady", "my good fellow", "my {title}", PairKind.Vocative);
            Add("my dear madam", "my good sir", "my dear {title}", PairKind.Vocative);
            Add("good madam", "gentle sir", "good {title}", PairKind.Vocative);
            Add("dear madam", "good sir", "dear {title}", PairKind.Vocative);
            Add("young mistress", "young master", "young {title}", PairKind.Vocative);
            Add("young lady", "young man", "young {title}", PairKind.Vocative);
            Add("young lady", "gentleman", "young {title}", PairKind.Vocative);
            Add("madam!", "sir!", "{title}!", PairKind.Vocative);
            Add("miss, miss", "sir, sir", "{title}, {title}", PairKind.Vocative);
            Add("fair lady", "dear fellow", "dear {title}", PairKind.Vocative);
            Add("miss little helper", "mister little helper", "{title} little helper", PairKind.Vocative);
        }

        private static readonly Regex GenderedWord = new(
            @"\b(man|men|woman|women|lady|ladies|lord|lords|sir|sirs|madam|madame|ma'am|miss|missus|mister|master|mistress|milady|milord|m'lady|m'lord|boy|boys|girl|girls|lad|lads|lass|lasses|lassie|laddie|gentleman|gentlemen|gentlewoman|he|she|his|her|hers|him|himself|herself|son|sons|daughter|daughters|brother|brothers|sister|sisters|father|mother|husband|wife|king|queen|prince|princess|male|female|handsome|fellow|chap|bloke|guy|gal|mate|matey|dove|colt|maiden|maid|wench|bastard|bitch|whore|manhood|beard|bosom|hero|heroine|stallion|mare|gelding|filly|dad|da|mum|mommy|daddy|uncle|aunt|nephew|niece|kid|sonny|missy|guv|feller|fella|cove|mort|cull|bravo|sod|gent|gents|milords|miladies|harpy|matriarch|patriarch|ma|pa|mama|papa|wife|husband|widow|widower|lordship|ladyship)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool HasGenderedWord(string text) => GenderedWord.IsMatch(text);

        // female word first, as the game's own macros order them
        public static bool IsFemaleFirst(string a, string b) => Entries.ContainsKey((Normalise(a), Normalise(b)));

        private static readonly HashSet<string> VocativeLeadIns = new(StringComparer.OrdinalIgnoreCase)
        {
            "good", "dear", "young", "kind", "poor", "gentle", "fair", "old", "little", "brave", "honored", "honoured",
        };

        private static string PreviousWord(StringBuilder pending)
        {
            int end = pending.Length;
            while (end > 0 && char.IsWhiteSpace(pending[end - 1])) end--;
            int start = end;
            while (start > 0 && char.IsLetter(pending[start - 1])) start--;
            return pending.ToString(start, end - start);
        }

        public static bool TryResolve(string female, string male, DialogueRewriteOptions o, StringBuilder pending, out string replacement, out PairKind kind)
        {
            replacement = "";
            kind = PairKind.Noun;
            var f = Normalise(female);
            var m = Normalise(male);
            if (!Entries.TryGetValue((f, m), out var entry) && !Entries.TryGetValue((m, f), out entry))
                return false;

            var previous = PreviousWord(pending);
            if (entry.Kind == PairKind.Noun && entry.Template == "person" && VocativeLeadIns.Contains(previous))
                entry = new Entry("{title}", PairKind.Vocative);
            else if ((f, m) is ("girl", "boy") && previous.Equals("errand", StringComparison.OrdinalIgnoreCase))
                entry = new Entry("runner", PairKind.Noun);

            var set = o.Pronouns;
            var value = entry.Template
                .Replace("{subj}", set.Subject)
                .Replace("{obj}", set.Object)
                .Replace("{possp}", set.PossessivePronoun)
                .Replace("{poss}", set.Possessive)
                .Replace("{refl}", set.Reflexive)
                .Replace("{title}", o.NeutralTitle);

            replacement = PronounGrammar.MatchLeadingCase(female.TrimStart(), value);
            if (female.Length > 0 && char.IsWhiteSpace(female[0])) replacement = " " + replacement;
            kind = entry.Kind;
            return true;
        }

        private static string Normalise(string s)
        {
            var t = s.Trim().ToLowerInvariant();
            return t.Contains("  ") ? Regex.Replace(t, @"\s+", " ") : t;
        }
    }
}
