using System;
using System.Collections.Generic;
using System.Text;

namespace CharacterSelectPlugin.Dialogue
{
    // Swaps the game's player name macros for text, at any nesting depth
    public static class PlayerNameMacros
    {
        private static readonly byte[] Full = { 0x02, 0x29, 0x03, 0xEB, 0x02, 0x03 };
        private static readonly byte[] First = { 0x02, 0x2C, 0x0D, 0xFF, 0x07, 0x02, 0x29, 0x03, 0xEB, 0x02, 0x03, 0xFF, 0x02, 0x20, 0x02, 0x03 };
        private static readonly byte[] Last = { 0x02, 0x2C, 0x0D, 0xFF, 0x07, 0x02, 0x29, 0x03, 0xEB, 0x02, 0x03, 0xFF, 0x02, 0x20, 0x03, 0x03 };

        // null when there is no name in it, or it could not be read
        public static byte[]? Rewrite(ReadOnlySpan<byte> raw, string fullName, string firstName, string lastName)
        {
            if (raw.IndexOf(Full) < 0) return null;
            var names = (Encoding.UTF8.GetBytes(fullName), Encoding.UTF8.GetBytes(firstName), Encoding.UTF8.GetBytes(lastName));
            var output = new List<byte>(raw.Length + 32);
            return WriteString(raw, names, output) ? output.ToArray() : null;
        }

        private static bool WriteString(ReadOnlySpan<byte> s, (byte[] Full, byte[] First, byte[] Last) names, List<byte> output)
        {
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] != 0x02) { output.Add(s[i++]); continue; }

                int p = i + 2;
                if (!ReadInt(s, ref p, out var length) || length > s.Length || p + (int)length >= s.Length) return false;
                int end = p + (int)length;
                if (s[end] != 0x03) return false;
                var macro = s.Slice(i, end + 1 - i);

                if (macro.SequenceEqual(First)) output.AddRange(names.First);
                else if (macro.SequenceEqual(Last)) output.AddRange(names.Last);
                else if (macro.SequenceEqual(Full)) output.AddRange(names.Full);
                else if (macro.IndexOf(Full) < 0) output.AddRange(macro);
                else
                {
                    var body = new List<byte>();
                    var source = s.Slice(p, (int)length);
                    int q = 0;
                    while (q < source.Length)
                        if (!WriteExpression(source, ref q, names, body)) return false;
                    output.Add(0x02);
                    output.Add(s[i + 1]);
                    WriteInt((uint)body.Count, output);
                    output.AddRange(body);
                    output.Add(0x03);
                }
                i = end + 1;
            }
            return true;
        }

        private static bool WriteExpression(ReadOnlySpan<byte> s, ref int i, (byte[] Full, byte[] First, byte[] Last) names, List<byte> output)
        {
            if (i >= s.Length) return false;
            byte type = s[i];

            if (type == 0xFF)
            {
                i++;
                if (!ReadInt(s, ref i, out var length) || length > s.Length - i) return false;
                var inner = new List<byte>();
                if (!WriteString(s.Slice(i, (int)length), names, inner)) return false;
                output.Add(0xFF);
                WriteInt((uint)inner.Count, output);
                output.AddRange(inner);
                i += (int)length;
                return true;
            }

            int operands = type is >= 0xE0 and <= 0xE5 ? 2 : type is >= 0xE8 and <= 0xEB ? 1 : 0;
            if (operands > 0)
            {
                output.Add(type);
                i++;
                for (int n = 0; n < operands; n++)
                    if (!WriteExpression(s, ref i, names, output)) return false;
                return true;
            }

            if (type is >= 0xD0 and <= 0xDF or 0xEC)
            {
                output.Add(type);
                i++;
                return true;
            }

            int start = i;
            if (!ReadInt(s, ref i, out _)) return false;
            output.AddRange(s.Slice(start, i - start));
            return true;
        }

        private static bool ReadInt(ReadOnlySpan<byte> s, ref int i, out uint value)
        {
            value = 0;
            if (i >= s.Length) return false;
            byte type = s[i++];
            if (type is >= 0x01 and <= 0xCF) { value = (uint)type - 1; return true; }
            if (type is < 0xF0 or 0xFF) return false;
            int mask = (type + 1) & 0xF;
            for (int k = 3; k >= 0; k--)
            {
                if ((mask & (1 << k)) == 0) continue;
                if (i >= s.Length) return false;
                value |= (uint)s[i++] << (8 * k);
            }
            return true;
        }

        private static void WriteInt(uint value, List<byte> output)
        {
            if (value < 0xCF) { output.Add((byte)(value + 1)); return; }
            int mask = 0;
            for (int k = 0; k < 4; k++)
                if (((value >> (8 * k)) & 0xFF) != 0) mask |= 1 << k;
            output.Add((byte)(0xF0 | (mask - 1)));
            for (int k = 3; k >= 0; k--)
                if ((mask & (1 << k)) != 0) output.Add((byte)(value >> (8 * k)));
        }
    }
}
