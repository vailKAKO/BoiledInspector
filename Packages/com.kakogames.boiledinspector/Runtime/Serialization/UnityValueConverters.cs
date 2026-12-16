using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BoiledInspector
{

    internal static class UnityValueConverters
    {
        static readonly Dictionary<Type, Converter> Known = new Dictionary<Type, Converter>
        {
            { typeof(Vector2), new Floats<Vector2>(2, (v, f) => { f[0] = v.x; f[1] = v.y; }, f => new Vector2(f[0], f[1])) },
            { typeof(Vector3), new Floats<Vector3>(3, (v, f) => { f[0] = v.x; f[1] = v.y; f[2] = v.z; }, f => new Vector3(f[0], f[1], f[2])) },
            { typeof(Vector4), new Floats<Vector4>(4, (v, f) => { f[0] = v.x; f[1] = v.y; f[2] = v.z; f[3] = v.w; }, f => new Vector4(f[0], f[1], f[2], f[3])) },
            { typeof(Quaternion), new Floats<Quaternion>(4, (v, f) => { f[0] = v.x; f[1] = v.y; f[2] = v.z; f[3] = v.w; }, f => new Quaternion(f[0], f[1], f[2], f[3])) },
            { typeof(Color), new Floats<Color>(4, (v, f) => { f[0] = v.r; f[1] = v.g; f[2] = v.b; f[3] = v.a; }, f => new Color(f[0], f[1], f[2], f[3])) },
            { typeof(Rect), new Floats<Rect>(4, (v, f) => { f[0] = v.x; f[1] = v.y; f[2] = v.width; f[3] = v.height; }, f => new Rect(f[0], f[1], f[2], f[3])) },
            {
                typeof(Bounds), new Floats<Bounds>(6, (v, f) =>
                {
                    var center = v.center;
                    var size = v.size;
                    f[0] = center.x;
                    f[1] = center.y;
                    f[2] = center.z;
                    f[3] = size.x;
                    f[4] = size.y;
                    f[5] = size.z;
                }, f => new Bounds(new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5])))
            },
            {
                typeof(Matrix4x4), new Floats<Matrix4x4>(16, (v, f) =>
                {
                    for (var i = 0; i < 16; i++) f[i] = v[i];
                }, f =>
                {
                    var matrix = new Matrix4x4();
                    for (var i = 0; i < 16; i++) matrix[i] = f[i];
                    return matrix;
                })
            },
            { typeof(Vector2Int), new Integers<Vector2Int>(2, (v, n) => { n[0] = v.x; n[1] = v.y; }, n => new Vector2Int(n[0], n[1])) },
            { typeof(Vector3Int), new Integers<Vector3Int>(3, (v, n) => { n[0] = v.x; n[1] = v.y; n[2] = v.z; }, n => new Vector3Int(n[0], n[1], n[2])) },
            { typeof(Color32), new Integers<Color32>(4, (v, n) => { n[0] = v.r; n[1] = v.g; n[2] = v.b; n[3] = v.a; }, n => new Color32((byte)n[0], (byte)n[1], (byte)n[2], (byte)n[3])) },
            { typeof(RectInt), new Integers<RectInt>(4, (v, n) => { n[0] = v.x; n[1] = v.y; n[2] = v.width; n[3] = v.height; }, n => new RectInt(n[0], n[1], n[2], n[3])) },
            {
                typeof(BoundsInt), new Integers<BoundsInt>(6, (v, n) =>
                {
                    var position = v.position;
                    var size = v.size;
                    n[0] = position.x;
                    n[1] = position.y;
                    n[2] = position.z;
                    n[3] = size.x;
                    n[4] = size.y;
                    n[5] = size.z;
                }, n => new BoundsInt(n[0], n[1], n[2], n[3], n[4], n[5]))
            },
            { typeof(LayerMask), new Integers<LayerMask>(1, (v, n) => n[0] = v.value, n => (LayerMask)n[0]) },
            { typeof(AnimationCurve), new CurveConverter() },
            { typeof(Gradient), new GradientConverter() },
        };

        public static Converter Find(Type type) => Known.TryGetValue(type, out var converter) ? converter : null;

        static bool TryReadNumbers(JsonReader reader, double[] numbers, int count)
        {
            if (reader.Peek() != JsonToken.BeginArray)
            {
                reader.Skip();
                return false;
            }

            Array.Clear(numbers, 0, count);
            reader.BeginArray();
            for (var i = 0; reader.NextElement(); i++)
            {
                var token = reader.Peek();
                if (i >= count || token != JsonToken.Number && token != JsonToken.String)
                {
                    reader.Skip();
                    continue;
                }

                var text = token == JsonToken.Number ? reader.ReadNumber() : reader.ReadString();
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]);
            }

            return true;
        }

        static bool TryReadKeyNumbers(JsonReader reader, double[] numbers, int count, int firstInteger, SerializationContext context)
        {
            if (!context.IsReadingPrefab) return TryReadNumbers(reader, numbers, count);
            if (reader.Peek() != JsonToken.BeginArray) throw new FormatException("A curve or gradient key must be an array.");

            var invariant = CultureInfo.InvariantCulture;
            reader.BeginArray();
            for (var i = 0; i < count; i++)
            {
                if (!reader.NextElement()) throw new FormatException("A curve or gradient key has too few items.");
                var token = reader.Peek();
                if (i >= firstInteger)
                {
                    if (token != JsonToken.Number || !int.TryParse(reader.ReadNumber(), NumberStyles.Integer, invariant, out var integer))
                        throw new FormatException("A curve key mode is not an integer.");
                    numbers[i] = integer;
                }
                else if (token == JsonToken.Number)
                {
                    if (!double.TryParse(reader.ReadNumber(), NumberStyles.Float, invariant, out numbers[i]) ||
                        float.IsInfinity((float)numbers[i]) || double.IsNaN(numbers[i]))
                        throw new FormatException("A curve or gradient key contains an invalid number.");
                }
                else if (token == JsonToken.String)
                {

                    var special = reader.ReadString();
                    var format = invariant.NumberFormat;
                    if (special == format.PositiveInfinitySymbol) numbers[i] = double.PositiveInfinity;
                    else if (special == format.NegativeInfinitySymbol) numbers[i] = double.NegativeInfinity;
                    else if (special == format.NaNSymbol) numbers[i] = double.NaN;
                    else throw new FormatException("A curve or gradient key contains an invalid number string.");
                }
                else throw new FormatException("A curve or gradient key contains a non-numeric item.");
            }
            if (reader.NextElement()) throw new FormatException("A curve or gradient key has too many items.");
            return true;
        }

        static bool TryBeginKeyArray(JsonReader reader, SerializationContext context)
        {
            if (reader.Peek() != JsonToken.BeginArray)
            {
                if (context.IsReadingPrefab) throw new FormatException("Curve or gradient keys must be stored as an array.");
                reader.Skip();
                return false;
            }
            reader.BeginArray();
            return true;
        }

        sealed class Floats<T> : Converter where T : struct
        {
            readonly int count;
            readonly Action<T, float[]> split;
            readonly Func<float[], T> join;

            public Floats(int count, Action<T, float[]> split, Func<float[], T> join)
            {
                this.count = count;
                this.split = split;
                this.join = join;
            }

            public override void Write(JsonWriter writer, object value, SerializationContext context)
            {
                var parts = new float[count];
                split((T)value, parts);
                writer.BeginArray();
                foreach (var part in parts) writer.Float(part);
                writer.EndArray();
            }

            public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
            {
                var numbers = new double[count];
                if (!TryReadNumbers(reader, numbers, count))
                {
                    value = null;
                    return false;
                }

                var parts = new float[count];
                for (var i = 0; i < count; i++) parts[i] = (float)numbers[i];
                value = join(parts);
                return true;
            }
        }

        sealed class Integers<T> : Converter where T : struct
        {
            readonly int count;
            readonly Action<T, int[]> split;
            readonly Func<int[], T> join;

            public Integers(int count, Action<T, int[]> split, Func<int[], T> join)
            {
                this.count = count;
                this.split = split;
                this.join = join;
            }

            public override void Write(JsonWriter writer, object value, SerializationContext context)
            {
                var parts = new int[count];
                split((T)value, parts);
                writer.BeginArray();
                foreach (var part in parts) writer.Integer(part);
                writer.EndArray();
            }

            public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
            {
                var numbers = new double[count];
                if (!TryReadNumbers(reader, numbers, count))
                {
                    value = null;
                    return false;
                }

                var parts = new int[count];
                for (var i = 0; i < count; i++) parts[i] = (int)numbers[i];
                value = join(parts);
                return true;
            }
        }

        sealed class CurveConverter : Converter
        {
            const int KeyNumbers = 8;

            public override void Write(JsonWriter writer, object value, SerializationContext context)
            {
                if (value == null)
                {
                    writer.Null();
                    return;
                }

                var curve = (AnimationCurve)value;
                writer.BeginObject();
                writer.Name("keys");
                writer.BeginArray();
                foreach (var key in curve.keys)
                {
                    writer.BeginArray();
                    writer.Float(key.time);
                    writer.Float(key.value);
                    writer.Float(key.inTangent);
                    writer.Float(key.outTangent);
                    writer.Float(key.inWeight);
                    writer.Float(key.outWeight);
                    writer.Integer((int)key.weightedMode);
                    writer.Integer(TangentModeOf(key));
                    writer.EndArray();
                }

                writer.EndArray();
                writer.Name("pre");
                writer.Integer((int)curve.preWrapMode);
                writer.Name("post");
                writer.Integer((int)curve.postWrapMode);
                writer.EndObject();
            }

            public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
            {
                var token = reader.Peek();
                if (token == JsonToken.Null)
                {
                    reader.ReadNull();
                    value = null;
                    return true;
                }

                if (token != JsonToken.BeginObject) return Fail(reader, out value);

                var keys = new List<Keyframe>();
                var pre = WrapMode.ClampForever;
                var post = WrapMode.ClampForever;
                var numbers = new double[KeyNumbers];
                reader.BeginObject();
                while (reader.NextProperty(out var name))
                {
                    switch (name)
                    {
                        case "keys":
                            if (!TryBeginKeyArray(reader, context)) break;
                            while (reader.NextElement())
                            {
                                if (!TryReadKeyNumbers(reader, numbers, KeyNumbers, 6, context)) continue;
                                var key = new Keyframe((float)numbers[0], (float)numbers[1], (float)numbers[2], (float)numbers[3], (float)numbers[4], (float)numbers[5])
                                {
                                    weightedMode = (WeightedMode)(int)numbers[6],
                                };
                                SetTangentMode(ref key, (int)numbers[7]);
                                keys.Add(key);
                            }

                            break;
                        case "pre" when reader.Peek() == JsonToken.Number:
                            pre = (WrapMode)ReadInteger(reader);
                            break;
                        case "post" when reader.Peek() == JsonToken.Number:
                            post = (WrapMode)ReadInteger(reader);
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }

                var curve = existing as AnimationCurve ?? new AnimationCurve();
                curve.keys = keys.ToArray();
                curve.preWrapMode = pre;
                curve.postWrapMode = post;
                value = curve;
                return true;
            }



#pragma warning disable CS0618
            static int TangentModeOf(Keyframe key) => key.tangentMode;

            static void SetTangentMode(ref Keyframe key, int mode) => key.tangentMode = mode;
#pragma warning restore CS0618
        }

        sealed class GradientConverter : Converter
        {
            public override void Write(JsonWriter writer, object value, SerializationContext context)
            {
                if (value == null)
                {
                    writer.Null();
                    return;
                }

                var gradient = (Gradient)value;
                writer.BeginObject();
                writer.Name("mode");
                writer.Integer((int)gradient.mode);
                writer.Name("space");
                writer.Integer((int)gradient.colorSpace);
                writer.Name("colors");
                writer.BeginArray();
                foreach (var key in gradient.colorKeys)
                {
                    writer.BeginArray();
                    writer.Float(key.color.r);
                    writer.Float(key.color.g);
                    writer.Float(key.color.b);
                    writer.Float(key.time);
                    writer.EndArray();
                }

                writer.EndArray();
                writer.Name("alphas");
                writer.BeginArray();
                foreach (var key in gradient.alphaKeys)
                {
                    writer.BeginArray();
                    writer.Float(key.alpha);
                    writer.Float(key.time);
                    writer.EndArray();
                }

                writer.EndArray();
                writer.EndObject();
            }

            public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
            {
                var token = reader.Peek();
                if (token == JsonToken.Null)
                {
                    reader.ReadNull();
                    value = null;
                    return true;
                }

                if (token != JsonToken.BeginObject) return Fail(reader, out value);

                var mode = GradientMode.Blend;
                var space = ColorSpace.Uninitialized;
                var colors = new List<GradientColorKey>();
                var alphas = new List<GradientAlphaKey>();
                var numbers = new double[4];
                reader.BeginObject();
                while (reader.NextProperty(out var name))
                {
                    switch (name)
                    {
                        case "mode" when reader.Peek() == JsonToken.Number:
                            mode = (GradientMode)ReadInteger(reader);
                            break;
                        case "space" when reader.Peek() == JsonToken.Number:
                            space = (ColorSpace)ReadInteger(reader);
                            break;
                        case "colors":
                            if (!TryBeginKeyArray(reader, context)) break;
                            while (reader.NextElement())
                            {
                                if (TryReadKeyNumbers(reader, numbers, 4, 4, context))
                                    colors.Add(new GradientColorKey(new Color((float)numbers[0], (float)numbers[1], (float)numbers[2]), (float)numbers[3]));
                            }

                            break;
                        case "alphas":
                            if (!TryBeginKeyArray(reader, context)) break;
                            while (reader.NextElement())
                            {
                                if (TryReadKeyNumbers(reader, numbers, 2, 2, context))
                                    alphas.Add(new GradientAlphaKey((float)numbers[0], (float)numbers[1]));
                            }

                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }

                var gradient = existing as Gradient ?? new Gradient();
                gradient.mode = mode;
                gradient.colorSpace = space;
                gradient.SetKeys(colors.ToArray(), alphas.ToArray());
                value = gradient;
                return true;
            }
        }

        static int ReadInteger(JsonReader reader)
        {
            double.TryParse(reader.ReadNumber(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number);
            return (int)number;
        }
    }
}
