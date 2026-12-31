using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Lumina.Text;
using Lumina.Text.Expressions;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;

namespace CharacterSelectPlugin.Dialogue
{
    public sealed class DialogueRewriteOptions
    {
        public PronounSet Pronouns { get; set; } = new();
        public string NeutralTitle { get; set; } = "friend";
        public bool NeutralTerms { get; set; } = true;
    }

    public readonly record struct RewriteNote(string Female, string Male, string? Result, string Kind);

    // Rewrites the game's If(PlayerParameter(4)) macros, nothing else
    public static class PlayerSexConditional
    {
        public const int SexParameter = 4;

        // 02 08 <len> E9 05
        public static bool ContainsSexConditional(ReadOnlySpan<byte> raw)
        {
            for (int i = 0; i + 4 < raw.Length; i++)
            {
                if (raw[i] != 0x02 || raw[i + 1] != 0x08) continue;
                int p = i + 2;
                if (!SkipIntExpression(raw, ref p)) continue;
                if (p + 1 < raw.Length && raw[p] == 0xE9 && raw[p + 1] == 0x05) return true;
            }
            return false;
        }

        private static bool SkipIntExpression(ReadOnlySpan<byte> raw, ref int p)
        {
            if (p >= raw.Length) return false;
            byte b = raw[p];
            if (b >= 0x01 && b <= 0xCF) { p += 1; return true; }
            if (b >= 0xF0 && b <= 0xFE) { p += 1 + BitOperations.PopCount((uint)((b + 1) & 0xF)); return p <= raw.Length; }
            return false;
        }

        public static byte[]? Rewrite(ReadOnlySpan<byte> raw, DialogueRewriteOptions options, List<RewriteNote>? notes = null)
        {
            var source = new ReadOnlySeString(raw.ToArray());
            var sb = new SeStringBuilder();
            var writer = new Writer(sb, options, notes);
            writer.WriteString(source);
            writer.Flush();
            return writer.Changed && !writer.Invalid ? sb.GetViewAsSpan().ToArray() : null;
        }

        public static bool IsSexConditional(in ReadOnlySePayload p, out ReadOnlySeString female, out ReadOnlySeString male)
        {
            female = default;
            male = default;
            if (p.Type != ReadOnlySePayloadType.Macro || p.MacroCode != MacroCode.If || p.ExpressionCount != 3) return false;
            if (!p.TryGetExpression(out var cond, out var e1, out var e2)) return false;
            if (!cond.TryGetParameterExpression(out var et, out var operand) || et != (byte)ExpressionType.PlayerParameter) return false;
            if (!operand.TryGetInt(out var index) || index != SexParameter) return false;
            return e1.TryGetString(out female) && e2.TryGetString(out male);
        }

        private static bool HasSexConditional(ReadOnlySeString s)
        {
            foreach (var p in s)
            {
                if (p.Type != ReadOnlySePayloadType.Macro) continue;
                if (IsSexConditional(p, out _, out _)) return true;
                foreach (var e in p)
                    if (e.TryGetString(out var inner) && HasSexConditional(inner)) return true;
            }
            return false;
        }

        private static bool HasMacro(ReadOnlySeString s)
        {
            foreach (var p in s)
                if (p.Type == ReadOnlySePayloadType.Macro) return true;
            return false;
        }

        private sealed class Writer
        {
            private readonly SeStringBuilder sb;
            private readonly DialogueRewriteOptions o;
            private readonly List<RewriteNote>? notes;
            private readonly StringBuilder pending = new();
            private bool agreementDue;
            private bool contractionDue;
            private int auxiliaryStart = -1;

            public bool Changed;
            public bool Invalid;

            public Writer(SeStringBuilder sb, DialogueRewriteOptions o, List<RewriteNote>? notes)
            {
                this.sb = sb;
                this.o = o;
                this.notes = notes;
            }

            public void WriteString(ReadOnlySeString s)
            {
                var payloads = new List<ReadOnlySePayload>();
                foreach (var p in s) payloads.Add(p);

                for (int i = 0; i < payloads.Count; i++)
                {
                    var p = payloads[i];
                    if (p.Type == ReadOnlySePayloadType.Text)
                    {
                        AppendText(Encoding.UTF8.GetString(p.Body.Span));
                        continue;
                    }
                    if (p.Type != ReadOnlySePayloadType.Macro)
                    {
                        Invalid = true;
                        return;
                    }
                    if (IsSexConditional(p, out var female, out var male))
                    {
                        HandleConditional(p, female, male);
                        continue;
                    }
                    if (p.MacroCode == MacroCode.Italic && i + 1 < payloads.Count) FixAuxiliaryBeforeItalic(payloads, i + 1);
                    Flush();
                    bool rebuilt = false;
                    foreach (var e in p)
                    {
                        if (e.TryGetString(out var inner) && HasSexConditional(inner)) { rebuilt = true; break; }
                    }
                    if (rebuilt) RebuildMacro(p);
                    else sb.Append(p);
                }
            }

            private void FixAuxiliaryBeforeItalic(List<ReadOnlySePayload> payloads, int next)
            {
                if (!o.Pronouns.IsPlural || !IsSexConditional(payloads[next], out var female, out var male)) return;
                if (!GenderPairTable.TryResolve(female.ExtractText(), male.ExtractText(), o, pending, out _, out var kind) || kind != PairKind.Subject) return;

                for (int i = next + 1; i < payloads.Count; i++)
                {
                    if (payloads[i].Type != ReadOnlySePayloadType.Text) continue;
                    if (PronounGrammar.StartsWithRelative(Encoding.UTF8.GetString(payloads[i].Body.Span))) return;
                    break;
                }
                int start = PronounGrammar.TrailingAuxiliaryStart(pending, false);
                if (start >= 0) PronounGrammar.FixTrailingAuxiliary(pending, start);
            }

            public void Flush()
            {
                if (pending.Length == 0) return;
                sb.Append(pending.ToString());
                pending.Clear();
            }

            private void AppendText(string text)
            {
                if (agreementDue && text.Trim().Length > 0)
                {
                    if (contractionDue) text = "'s" + text;
                    if (PronounGrammar.StartsWithRelative(text))
                    {
                        if (o.Pronouns.IsPlural && !PronounGrammar.SubjectToOne(pending, o.Pronouns.Subject))
                            text = PronounGrammar.FixVerbAfterWho(text, o.Pronouns);
                    }
                    else
                    {
                        text = PronounGrammar.FixLeadingVerb(text, o.Pronouns);
                        if (auxiliaryStart >= 0) PronounGrammar.FixTrailingAuxiliary(pending, auxiliaryStart);
                    }
                    agreementDue = false;
                    contractionDue = false;
                    auxiliaryStart = -1;
                }
                pending.Append(text);
            }

            private void RebuildMacro(in ReadOnlySePayload p)
            {
                bool changedBefore = Changed;
                try
                {
                    sb.BeginMacro(p.MacroCode);
                    foreach (var e in p) CopyExpression(e);
                    sb.EndMacro();
                }
                catch (NotSupportedException)
                {
                    sb.AbortMacro();
                    Changed = changedBefore;
                    sb.Append(p);
                }
            }

            private void CopyExpression(ReadOnlySeExpression e)
            {
                if (e.TryGetString(out var s))
                {
                    if (HasSexConditional(s))
                    {
                        sb.BeginStringExpression();
                        var sub = new Writer(sb, o, notes);
                        sub.WriteString(s);
                        sub.Flush();
                        Changed |= sub.Changed;
                        Invalid |= sub.Invalid;
                        sb.EndExpression();
                    }
                    else
                    {
                        sb.AppendStringExpression(s.AsSpan());
                    }
                    return;
                }
                if (e.TryGetUInt(out var u))
                {
                    sb.AppendUIntExpression(u);
                    return;
                }
                if (e.TryGetPlaceholderExpression(out var placeholder))
                {
                    sb.AppendNullaryExpression((ExpressionType)placeholder);
                    return;
                }
                if (e.TryGetParameterExpression(out var unary, out var operand))
                {
                    sb.BeginUnaryExpression((ExpressionType)unary);
                    CopyExpression(operand);
                    sb.EndExpression();
                    return;
                }
                if (e.TryGetBinaryExpression(out var binary, out var left, out var right))
                {
                    sb.BeginBinaryExpression((ExpressionType)binary);
                    CopyExpression(left);
                    CopyExpression(right);
                    sb.EndExpression();
                    return;
                }
                throw new NotSupportedException("expression");
            }

            private void HandleConditional(in ReadOnlySePayload p, ReadOnlySeString female, ReadOnlySeString male)
            {
                var set = o.Pronouns;
                string f = female.ExtractText();
                string m = male.ExtractText();

                if (set.Subject.Equals("she", StringComparison.OrdinalIgnoreCase))
                {
                    WriteBranch(female, f);
                    Note(f, m, f, "branch");
                    return;
                }
                if (set.Subject.Equals("he", StringComparison.OrdinalIgnoreCase))
                {
                    WriteBranch(male, m);
                    Note(f, m, m, "branch");
                    return;
                }

                if (GenderPairTable.TryResolve(f, m, o, pending, out var replacement, out var kind)
                    && (o.NeutralTerms || kind is PairKind.Subject or PairKind.Pronoun or PairKind.Contraction))
                {
                    bool leadingSpace = replacement.Length > 0 && char.IsWhiteSpace(replacement[0]);
                    if (PronounGrammar.NeedsAn(replacement.TrimStart())) PronounGrammar.FixArticle(pending, leadingSpace);
                    if (kind == PairKind.Subject && o.Pronouns.IsPlural)
                        auxiliaryStart = PronounGrammar.TrailingAuxiliaryStart(pending, leadingSpace);
                    pending.Append(replacement);
                    Changed = true;
                    if (kind == PairKind.Subject) agreementDue = true;
                    if (kind == PairKind.Contraction) { agreementDue = true; contractionDue = true; }
                    Note(f, m, replacement, kind.ToString());
                    return;
                }

                bool fClean = !GenderPairTable.HasGenderedWord(f);
                bool mClean = !GenderPairTable.HasGenderedWord(m);
                if (fClean != mClean)
                {
                    if (fClean) WriteBranch(female, f); else WriteBranch(male, m);
                    Note(f, m, fClean ? f : m, "neutral-branch");
                    return;
                }

                Flush();
                sb.Append(p);
                Note(f, m, null, "unknown");
            }

            private void WriteBranch(ReadOnlySeString branch, string text)
            {
                Changed = true;
                if (!HasMacro(branch))
                {
                    pending.Append(text);
                    return;
                }
                Flush();
                sb.Append(branch);
            }

            private void Note(string f, string m, string? result, string kind) =>
                notes?.Add(new RewriteNote(f, m, result, kind));
        }
    }
}
