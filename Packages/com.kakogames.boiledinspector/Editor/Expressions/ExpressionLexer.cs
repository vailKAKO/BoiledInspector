using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BoiledInspector.Editor.Expressions
{
    internal enum TokenKind
    {
        End,
        Identifier,
        Variable,
        Number,
        String,
        Char,
        Symbol,
    }

    internal readonly struct Token
    {
        public readonly TokenKind Kind;
        public readonly string Text;
        public readonly object Value;
        public readonly int Position;

        public Token(TokenKind kind, string text, object value, int position)
        {
            Kind = kind;
            Text = text;
            Value = value;
            Position = position;
        }

        public bool IsSymbol(string symbol) => Kind == TokenKind.Symbol && Text == symbol;
        public bool IsIdentifier(string name) => Kind == TokenKind.Identifier && Text == name;
    }

    internal sealed class ExpressionException : Exception
    {
        public ExpressionException(string message) : base(message)
        {
        }
    }

    internal static class ExpressionLexer
    {

        static readonly string[] Symbols =
        {
            "?.", "??", "&&", "||", "==", "!=", "<=", ">=", "<<", ">>", "=>",
            "(", ")", "[", "]", "{", "}", ".", ",", "?", ":", "+", "-", "*", "/", "%", "!", "~", "<", ">", "&", "|", "^", "=",
        };

        public static List<Token> Tokenize(string source)
        {
            var tokens = new List<Token>(16);
            var i = 0;
            while (i < source.Length)
            {
                var c = source[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    var start = i;
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                    tokens.Add(new Token(TokenKind.Identifier, source.Substring(start, i - start), null, start));
                    continue;
                }

                if (c == '$')
                {
                    var start = i++;
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                    tokens.Add(new Token(TokenKind.Variable, source.Substring(start + 1, i - start - 1), null, start));
                    continue;
                }

                if (char.IsDigit(c) || (c == '.' && i + 1 < source.Length && char.IsDigit(source[i + 1])))
                {
                    tokens.Add(ReadNumber(source, ref i));
                    continue;
                }

                if (c == '"')
                {
                    tokens.Add(ReadString(source, ref i));
                    continue;
                }

                if (c == '\'')
                {
                    tokens.Add(ReadChar(source, ref i));
                    continue;
                }

                var matched = false;
                foreach (var symbol in Symbols)
                {
                    if (string.CompareOrdinal(source, i, symbol, 0, symbol.Length) != 0) continue;
                    tokens.Add(new Token(TokenKind.Symbol, symbol, null, i));
                    i += symbol.Length;
                    matched = true;
                    break;
                }

                if (!matched) throw new ExpressionException($"Unexpected character '{c}' at {i}");
            }

            tokens.Add(new Token(TokenKind.End, string.Empty, null, source.Length));
            return tokens;
        }

        static Token ReadNumber(string source, ref int i)
        {
            var start = i;
            if (source[i] == '0' && i + 1 < source.Length && (source[i + 1] == 'x' || source[i + 1] == 'X'))
            {
                i += 2;
                var hexStart = i;
                while (i < source.Length && Uri.IsHexDigit(source[i])) i++;
                var hex = long.Parse(source.Substring(hexStart, i - hexStart), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return new Token(TokenKind.Number, source.Substring(start, i - start), hex <= int.MaxValue ? (int)hex : (object)hex, start);
            }

            var isReal = false;
            while (i < source.Length && char.IsDigit(source[i])) i++;

            if (i + 1 < source.Length && source[i] == '.' && char.IsDigit(source[i + 1]))
            {
                isReal = true;
                i++;
                while (i < source.Length && char.IsDigit(source[i])) i++;
            }

            if (i < source.Length && (source[i] == 'e' || source[i] == 'E'))
            {
                var next = i + 1;
                if (next < source.Length && (source[next] == '+' || source[next] == '-')) next++;
                if (next < source.Length && char.IsDigit(source[next]))
                {
                    isReal = true;
                    i = next;
                    while (i < source.Length && char.IsDigit(source[i])) i++;
                }
            }

            var digits = source.Substring(start, i - start);
            object value;
            var suffix = i < source.Length ? char.ToLowerInvariant(source[i]) : '\0';
            switch (suffix)
            {
                case 'f':
                    i++;
                    value = float.Parse(digits, CultureInfo.InvariantCulture);
                    break;
                case 'd':
                    i++;
                    value = double.Parse(digits, CultureInfo.InvariantCulture);
                    break;
                case 'm':
                    i++;
                    value = decimal.Parse(digits, CultureInfo.InvariantCulture);
                    break;
                case 'l' when !isReal:
                    i++;
                    value = long.Parse(digits, CultureInfo.InvariantCulture);
                    break;
                case 'u' when !isReal:
                    i++;
                    if (i < source.Length && char.ToLowerInvariant(source[i]) == 'l')
                    {
                        i++;
                        value = ulong.Parse(digits, CultureInfo.InvariantCulture);
                    }
                    else value = uint.Parse(digits, CultureInfo.InvariantCulture);

                    break;
                default:
                    if (isReal) value = double.Parse(digits, CultureInfo.InvariantCulture);
                    else
                    {
                        var integer = long.Parse(digits, CultureInfo.InvariantCulture);
                        value = integer <= int.MaxValue ? (int)integer : (object)integer;
                    }

                    break;
            }

            return new Token(TokenKind.Number, source.Substring(start, i - start), value, start);
        }

        static Token ReadString(string source, ref int i)
        {
            var start = i++;
            var builder = new StringBuilder();
            while (true)
            {
                if (i >= source.Length) throw new ExpressionException($"Unterminated string starting at {start}");
                var c = source[i++];
                if (c == '"') break;
                builder.Append(c == '\\' ? ReadEscape(source, ref i) : c);
            }

            return new Token(TokenKind.String, source.Substring(start, i - start), builder.ToString(), start);
        }

        static Token ReadChar(string source, ref int i)
        {
            var start = i++;
            if (i >= source.Length) throw new ExpressionException($"Unterminated character literal at {start}");
            var c = source[i++];
            if (c == '\\') c = ReadEscape(source, ref i);
            if (i >= source.Length || source[i] != '\'') throw new ExpressionException($"Unterminated character literal at {start}");
            i++;
            return new Token(TokenKind.Char, source.Substring(start, i - start), c, start);
        }

        static char ReadEscape(string source, ref int i)
        {
            if (i >= source.Length) throw new ExpressionException("Unterminated escape sequence");
            var c = source[i++];
            switch (c)
            {
                case 'n': return '\n';
                case 't': return '\t';
                case 'r': return '\r';
                case '0': return '\0';
                case 'u':
                    if (i + 4 > source.Length) throw new ExpressionException("Incomplete \\u escape");
                    var code = int.Parse(source.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    i += 4;
                    return (char)code;
                default: return c;
            }
        }
    }
}
