using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BoiledInspector.Editor
{

    internal sealed class WindowDataJson
    {
        readonly string source;
        int index;

        WindowDataJson(string source) => this.source = source;

        internal static Dictionary<string, string> ReadObject(string source)
        {
            var reader = new WindowDataJson(source);
            var members = new Dictionary<string, string>(StringComparer.Ordinal);
            reader.Object(members, 0);
            reader.Space();
            if (reader.index != source.Length) throw new FormatException("Trailing JSON content.");
            return members;
        }

        internal static string WriteObject(Dictionary<string, string> members)
        {
            var result = new StringBuilder("{");
            foreach (var member in members)
            {
                if (result.Length > 1) result.Append(',');
                result.Append('"').Append(member.Key).Append("\":").Append(member.Value);
            }
            return result.Append('}').ToString();
        }

        void Space()
        {
            while (index < source.Length && (source[index] == ' ' || source[index] == '\t' || source[index] == '\r' || source[index] == '\n')) index++;
        }

        bool Take(char token)
        {
            Space();
            if (index >= source.Length || source[index] != token) return false;
            index++;
            return true;
        }

        void Require(char token)
        {
            if (!Take(token)) throw new FormatException("Invalid window JSON.");
        }

        void Object(Dictionary<string, string> members, int depth)
        {
            Require('{');
            if (Take('}')) return;
            do
            {
                Space();
                var name = String();
                Require(':');
                Space();
                var start = index;
                Value(depth + 1);
                if (members != null) members.Add(name, source.Substring(start, index - start));
                if (Take('}')) return;
                Require(',');
            } while (true);
        }

        string String()
        {
            Require('"');
            var result = new StringBuilder();
            while (index < source.Length)
            {
                var character = source[index++];
                if (character == '"') return result.ToString();
                if (character < ' ') throw new FormatException("Invalid JSON string.");
                if (character != '\\') { result.Append(character); continue; }
                if (index >= source.Length) break;
                switch (source[index++])
                {
                    case '"': result.Append('"'); break;
                    case '\\': result.Append('\\'); break;
                    case '/': result.Append('/'); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;
                    case 'u':
                        if (index + 4 > source.Length) throw new FormatException("Invalid Unicode escape.");
                        var code = 0;
                        for (var i = 0; i < 4; i++)
                        {
                            var digit = source[index++];
                            if (!Uri.IsHexDigit(digit)) throw new FormatException("Invalid Unicode escape.");
                            code = code * 16 + Uri.FromHex(digit);
                        }
                        result.Append((char)code);
                        break;
                    default: throw new FormatException("Invalid JSON escape.");
                }
            }
            throw new FormatException("Unterminated JSON string.");
        }

        void Value(int depth)
        {
            Space();
            if (depth > 128 || index >= source.Length) throw new FormatException("Invalid JSON value.");
            switch (source[index])
            {
                case '{': Object(null, depth); return;
                case '[':
                    index++;
                    if (Take(']')) return;
                    do
                    {
                        Value(depth + 1);
                        if (Take(']')) return;
                        Require(',');
                    } while (true);
                case '"': String(); return;
                case 't': Literal("true"); return;
                case 'f': Literal("false"); return;
                case 'n': Literal("null"); return;

                case 'N': Literal("NaN"); return;
                case 'I': Literal("Infinity"); return;
                default: Number(); return;
            }
        }

        void Literal(string value)
        {
            if (index + value.Length > source.Length || string.CompareOrdinal(source, index, value, 0, value.Length) != 0)
                throw new FormatException("Invalid JSON literal.");
            index += value.Length;
        }

        void Number()
        {
            if (source[index] == '-')
            {
                index++;
                if (index < source.Length && source[index] == 'I') { Literal("Infinity"); return; }
            }
            if (index < source.Length && source[index] == '0') index++;
            else Digits();
            if (index < source.Length && source[index] == '.') { index++; Digits(); }
            if (index < source.Length && (source[index] == 'e' || source[index] == 'E'))
            {
                index++;
                if (index < source.Length && (source[index] == '+' || source[index] == '-')) index++;
                Digits();
            }
        }

        void Digits()
        {
            var start = index;
            while (index < source.Length && source[index] >= '0' && source[index] <= '9') index++;
            if (start == index) throw new FormatException("Invalid JSON number.");
        }
    }
}
