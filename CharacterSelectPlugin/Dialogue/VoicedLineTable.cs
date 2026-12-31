using System;
using System.Collections.Generic;
using System.Text;
using Lumina.Data;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;
using Lumina.Text;
using Lumina.Text.Expressions;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;

namespace CharacterSelectPlugin.Dialogue
{
    // voiced cutscene lines ship as one row per sex instead of a flag
    public sealed class VoicedLineTable
    {
        private readonly Dictionary<string, byte[]> lines = new(StringComparer.Ordinal);
        private readonly HashSet<ulong> hashes = new();

        private const int MinLength = 12;
        private const int MaxLength = 400;
        private const int Reach = 4;

        public int Count => lines.Count;

        public static VoicedLineTable Build(ExcelModule excel)
        {
            var table = new VoicedLineTable();
            foreach (var name in excel.SheetNames)
            {
                if (!name.StartsWith("cut_scene/", StringComparison.Ordinal)) continue;
                try
                {
                    table.ScanSheet(excel, name);
                }
                catch
                {
                }
            }
            return table;
        }

        public bool TryGet(ReadOnlySpan<byte> raw, out byte[] synthetic)
        {
            synthetic = Array.Empty<byte>();
            if (raw.Length < MinLength || raw.Length > MaxLength || hashes.Count == 0) return false;
            if (!hashes.Contains(Fnv(raw))) return false;
            return lines.TryGetValue(Encoding.UTF8.GetString(raw), out synthetic!);
        }

        private void ScanSheet(ExcelModule excel, string name)
        {
            RawExcelSheet raw;
            try { raw = excel.GetRawSheet(name, Language.English); }
            catch { return; }
            var columns = new List<int>();
            for (int i = 0; i < raw.Columns.Count; i++)
                if (raw.Columns[i].Type == ExcelColumnDataType.String) columns.Add(i);
            if (columns.Count == 0) return;
            var sheet = excel.GetSheet<RawRow>(raw.Language, name);

            foreach (var column in columns)
            {
                var rows = new List<(uint id, string text)>();
                foreach (var row in sheet)
                {
                    var s = row.ReadStringColumn(column);
                    if (s.IsEmpty || HasMacro(s)) continue;
                    var text = s.ExtractText();
                    if (text.Length < MinLength || text.Length > MaxLength) continue;
                    rows.Add((row.RowId, text));
                }
                for (int i = 0; i < rows.Count; i++)
                    for (int j = i + 1; j < rows.Count && rows[j].id <= rows[i].id + Reach; j++)
                        TryAddPair(rows[i].text, rows[j].text);
            }
        }

        private void TryAddPair(string a, string b)
        {
            if (a == b) return;
            var wa = a.Split(' ');
            var wb = b.Split(' ');
            if (wa.Length != wb.Length) return;

            var diffs = new List<int>();
            for (int k = 0; k < wa.Length; k++)
            {
                if (wa[k] == wb[k]) continue;
                if (diffs.Count == 3) return;
                diffs.Add(k);
            }
            if (diffs.Count == 0) return;

            var probe = new DialogueRewriteOptions { Pronouns = PronounParser.Parse("they/them") };
            bool? aIsFemale = null;
            foreach (var k in diffs)
            {
                Split(wa[k], out var leadA, out var coreA, out var tailA);
                Split(wb[k], out var leadB, out var coreB, out var tailB);
                if (leadA != leadB || tailA != tailB || coreA.Length == 0 || coreB.Length == 0) return;
                if (!GenderPairTable.HasGenderedWord(coreA) && !GenderPairTable.HasGenderedWord(coreB)) return;
                if (!GenderPairTable.TryResolve(coreA, coreB, probe, new StringBuilder(), out _, out _)) return;
                bool femaleFirst = GenderPairTable.IsFemaleFirst(coreA, coreB);
                if (aIsFemale == null) aIsFemale = femaleFirst;
                else if (aIsFemale != femaleFirst) return;
            }

            var sb = new SeStringBuilder();
            for (int k = 0; k < wa.Length; k++)
            {
                if (k > 0) sb.Append(" ");
                if (!diffs.Contains(k))
                {
                    sb.Append(wa[k]);
                    continue;
                }
                Split(wa[k], out var lead, out var coreA, out var tail);
                Split(wb[k], out _, out var coreB, out _);
                var female = aIsFemale == true ? coreA : coreB;
                var male = aIsFemale == true ? coreB : coreA;
                if (lead.Length > 0) sb.Append(lead);
                sb.BeginMacro(MacroCode.If);
                sb.BeginUnaryExpression(ExpressionType.PlayerParameter);
                sb.AppendIntExpression(PlayerSexConditional.SexParameter);
                sb.EndExpression();
                sb.AppendStringExpression(female);
                sb.AppendStringExpression(male);
                sb.EndMacro();
                if (tail.Length > 0) sb.Append(tail);
            }
            var synthetic = sb.GetViewAsSpan().ToArray();
            if (PlayerSexConditional.Rewrite(synthetic, probe) == null) return;

            Add(a, synthetic);
            Add(b, synthetic);
        }

        private void Add(string text, byte[] synthetic)
        {
            if (lines.TryAdd(text, synthetic))
                hashes.Add(Fnv(Encoding.UTF8.GetBytes(text)));
        }

        private static void Split(string word, out string lead, out string core, out string tail)
        {
            int start = 0, end = word.Length;
            while (start < end && !char.IsLetter(word[start]) && word[start] != '\'') start++;
            while (end > start && !char.IsLetter(word[end - 1]) && word[end - 1] != '\'') end--;
            lead = word[..start];
            core = word[start..end];
            tail = word[end..];
        }

        private static bool HasMacro(ReadOnlySeString s)
        {
            foreach (var p in s)
                if (p.Type == ReadOnlySePayloadType.Macro) return true;
            return false;
        }

        private static ulong Fnv(ReadOnlySpan<byte> data)
        {
            ulong h = 14695981039346656037UL;
            foreach (var b in data)
            {
                h ^= b;
                h *= 1099511628211UL;
            }
            return h;
        }
    }
}
