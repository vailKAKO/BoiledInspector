using System;
using System.Globalization;
using System.Text;

namespace BoiledInspector
{

    internal sealed class JsonWriter
    {
        readonly StringBuilder builder = new StringBuilder(256);
        bool needsComma;

        public void Clear()
        {
            builder.Clear();
            needsComma = false;
        }

        public override string ToString() => builder.ToString();

        public void BeginObject()
        {
            Separate();
            builder.Append('{');
        }

        public void EndObject()
        {
            builder.Append('}');
            needsComma = true;
        }

        public void BeginArray()
        {
            Separate();
            builder.Append('[');
        }

        public void EndArray()
        {
            builder.Append(']');
            needsComma = true;
        }

        public void Name(string name)
        {
            Separate();
            AppendQuoted(name);
            builder.Append(':');
        }

        public void Null() => Raw("null");

        public void Bool(bool value) => Raw(value ? "true" : "false");

        public void Integer(long value) => Raw(value.ToString(CultureInfo.InvariantCulture));

        public void Unsigned(ulong value) => Raw(value.ToString(CultureInfo.InvariantCulture));

        public void Decimal(decimal value) => Raw(value.ToString(CultureInfo.InvariantCulture));

        public void Float(float value)
        {

            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                String(value.ToString(CultureInfo.InvariantCulture));
                return;
            }

            var text = value.ToString("R", CultureInfo.InvariantCulture);

            if (float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) != value) text = value.ToString("G9", CultureInfo.InvariantCulture);
            Raw(text);
        }

        public void Double(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                String(value.ToString(CultureInfo.InvariantCulture));
                return;
            }

            var text = value.ToString("R", CultureInfo.InvariantCulture);
            if (double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) != value) text = value.ToString("G17", CultureInfo.InvariantCulture);
            Raw(text);
        }

        public void String(string value)
        {
            if (value == null)
            {
                Null();
                return;
            }

            Separate();
            AppendQuoted(value);
            needsComma = true;
        }

        void Raw(string text)
        {
            Separate();
            builder.Append(text);
            needsComma = true;
        }

        void Separate()
        {
            if (needsComma) builder.Append(',');
            needsComma = false;
        }

        void AppendQuoted(string value)
        {
            builder.Append('"');
            var start = 0;
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (c >= ' ' && c != '"' && c != '\\') continue;
                builder.Append(value, start, i - start);
                start = i + 1;
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        break;
                }
            }

            builder.Append(value, start, value.Length - start);
            builder.Append('"');
        }
    }

    internal enum JsonToken
    {
        End,
        BeginObject,
        EndObject,
        BeginArray,
        EndArray,
        String,
        Number,
        True,
        False,
        Null,
    }

    internal sealed class JsonReader
    {
        readonly StringBuilder unescaped = new StringBuilder();
        string text = string.Empty;

        const int MaxContainers = SerializationContext.MaxDepth * 4;
        readonly bool[] atFirst = new bool[MaxContainers];
        int position;
        int containers;

        public void Reset(string json)
        {
            text = json;
            position = 0;
            containers = 0;
        }

        public void RequireEnd()
        {
            if (containers != 0 || Peek() != JsonToken.End) throw Error("Trailing JSON content");
        }

        public JsonToken Peek()
        {
            SkipSpacing();
            if (position >= text.Length) return JsonToken.End;
            var c = text[position];
            switch (c)
            {
                case '{': return JsonToken.BeginObject;
                case '}': return JsonToken.EndObject;
                case '[': return JsonToken.BeginArray;
                case ']': return JsonToken.EndArray;
                case '"': return JsonToken.String;
                case 't': return JsonToken.True;
                case 'f': return JsonToken.False;
                case 'n': return JsonToken.Null;
                default:
                    if (c == '-' || c >= '0' && c <= '9') return JsonToken.Number;
                    throw Error("Unexpected character '" + c + "'");
            }
        }

        public void BeginObject() => BeginContainer('{');

        public void BeginArray() => BeginContainer('[');

        void BeginContainer(char open)
        {
            if (containers == MaxContainers) throw Error("JSON nesting limit exceeded");
            Expect(open);
            atFirst[containers++] = true;
        }

        bool Next(char close)
        {
            SkipSpacing();
            if (Take(close))
            {
                containers--;
                return false;
            }

            if (!atFirst[containers - 1])
            {
                Expect(',');
                SkipSpacing();
                if (position < text.Length && text[position] == close) throw Error("Unexpected trailing comma");
            }
            atFirst[containers - 1] = false;
            return true;
        }

        public bool NextProperty(out string name)
        {
            if (!Next('}'))
            {
                name = null;
                return false;
            }

            if (Peek() != JsonToken.String) throw Error("Expected a property name");
            name = ReadString();
            Expect(':');
            return true;
        }

        public bool NextElement()
        {
            if (!Next(']')) return false;
            var token = Peek();
            if (token == JsonToken.End || token == JsonToken.EndObject) throw Error("Unterminated array");
            return true;
        }

        public void SkipRestOfArray()
        {
            while (NextElement()) Skip();
        }

        public string ReadString()
        {
            Expect('"');
            var start = position;
            while (position < text.Length)
            {
                var c = text[position];
                if (c == '"')
                {
                    position++;
                    return text.Substring(start, position - 1 - start);
                }

                if (c == '\\') return ReadEscaped(start);
                if (c < ' ') throw Error("Unescaped control character");
                position++;
            }

            throw Error("Unterminated string");
        }

        string ReadEscaped(int start)
        {
            unescaped.Clear();
            unescaped.Append(text, start, position - start);
            while (position < text.Length)
            {
                var c = text[position++];
                if (c == '"') return unescaped.ToString();
                if (c != '\\')
                {
                    if (c < ' ') throw Error("Unescaped control character");
                    unescaped.Append(c);
                    continue;
                }

                if (position >= text.Length) break;
                var escape = text[position++];
                switch (escape)
                {
                    case 'n':
                        unescaped.Append('\n');
                        break;
                    case 'r':
                        unescaped.Append('\r');
                        break;
                    case 't':
                        unescaped.Append('\t');
                        break;
                    case 'b':
                        unescaped.Append('\b');
                        break;
                    case 'f':
                        unescaped.Append('\f');
                        break;
                    case 'u':
                        if (position + 4 > text.Length) throw Error("Bad Unicode escape");
                        var code = 0;
                        for (var i = 0; i < 4; i++)
                        {
                            var digit = text[position++];
                            if (!Uri.IsHexDigit(digit)) throw Error("Bad Unicode escape");
                            code = code * 16 + Uri.FromHex(digit);
                        }
                        unescaped.Append((char)code);
                        break;
                    case '"': case '\\': case '/':
                        unescaped.Append(escape);
                        break;
                    default: throw Error("Invalid escape");
                }
            }

            throw Error("Unterminated string");
        }

        public string ReadNumber()
        {
            SkipSpacing();
            var start = position;

            Take('-');
            if (!Take('0')) ReadDigits();
            if (Take('.')) ReadDigits();
            if (Take('e') || Take('E'))
            {
                if (!Take('-')) Take('+');
                ReadDigits();
            }

            if (position < text.Length)
            {
                var c = text[position];
                if (c != ',' && c != ']' && c != '}' && !IsSpacing(c)) throw Error("Invalid number");
            }

            return text.Substring(start, position - start);
        }

        bool Take(char c)
        {
            if (position >= text.Length || text[position] != c) return false;
            position++;
            return true;
        }

        void ReadDigits()
        {
            var start = position;
            while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++;
            if (start == position) throw Error("Expected a digit");
        }

        public bool ReadBool()
        {
            if (Match("true")) return true;
            if (Match("false")) return false;
            throw Error("Expected true or false");
        }

        public void ReadNull()
        {
            if (!Match("null")) throw Error("Expected null");
        }

        public void Skip()
        {
            switch (Peek())
            {
                case JsonToken.BeginObject:
                    BeginObject();
                    while (NextProperty(out _)) Skip();
                    break;
                case JsonToken.BeginArray:
                    BeginArray();
                    while (NextElement()) Skip();
                    break;
                case JsonToken.String:
                    ReadString();
                    break;
                case JsonToken.Number:
                    ReadNumber();
                    break;
                case JsonToken.True:
                case JsonToken.False:
                    ReadBool();
                    break;
                case JsonToken.Null:
                    ReadNull();
                    break;
                default:
                    throw Error("Expected a value");
            }
        }

        bool Match(string literal)
        {
            SkipSpacing();
            if (string.CompareOrdinal(text, position, literal, 0, literal.Length) != 0) return false;
            position += literal.Length;
            if (position < text.Length)
            {
                var c = text[position];
                if (c != ',' && c != ']' && c != '}' && !IsSpacing(c)) throw Error("Invalid literal");
            }
            return true;
        }

        void Expect(char c)
        {
            SkipSpacing();
            if (position >= text.Length || text[position] != c) throw Error("Expected '" + c + "'");
            position++;
        }

        static bool IsSpacing(char c) => c == ' ' || c == '\t' || c == '\r' || c == '\n';

        void SkipSpacing()
        {
            while (position < text.Length && IsSpacing(text[position])) position++;
        }

        FormatException Error(string message) => new FormatException(message + " at character " + position);
    }
}
