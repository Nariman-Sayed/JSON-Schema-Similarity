using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace JsonSchemaSimilarity.Core.Algorithms;

/// <summary>
/// Deterministic JSON serialization used by the compact fingerprint. It follows
/// section 2 of COMPACT_FINGERPRINT_SPEC.md: sorted object keys, no whitespace,
/// minimal escaping, and raw UTF-8 for non-ASCII characters.
/// </summary>
internal static class CanonicalJson
{
    public static string ToJsonString(JsonElement element)
    {
        var builder = new StringBuilder();
        WriteValue(builder, element);
        return builder.ToString();
    }

    public static byte[] ToUtf8Bytes(JsonElement element)
    {
        return Encoding.UTF8.GetBytes(ToJsonString(element));
    }

    /// <summary>
    /// Formats a JSON number the way the Python reference implementation does.
    /// Integer literals are kept as arbitrary-precision integers; literals with
    /// a fraction or exponent are formatted as the shortest round-trip double.
    /// </summary>
    public static string FormatNumber(JsonElement element)
    {
        string raw = element.GetRawText();
        if (raw.IndexOfAny(['.', 'e', 'E']) < 0)
        {
            if (BigInteger.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out BigInteger integer))
            {
                return integer.ToString(CultureInfo.InvariantCulture);
            }
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
            !double.IsFinite(value))
        {
            throw new JsonException($"The JSON number '{raw}' is not a finite double.");
        }

        return FormatDouble(value);
    }

    private static void WriteValue(StringBuilder builder, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null:
                builder.Append("null");
                break;
            case JsonValueKind.True:
                builder.Append("true");
                break;
            case JsonValueKind.False:
                builder.Append("false");
                break;
            case JsonValueKind.Number:
                builder.Append(FormatNumber(value));
                break;
            case JsonValueKind.String:
                WriteString(builder, value.GetString()!);
                break;
            case JsonValueKind.Array:
                builder.Append('[');
                bool firstItem = true;
                foreach (JsonElement item in value.EnumerateArray())
                {
                    if (!firstItem)
                    {
                        builder.Append(',');
                    }

                    firstItem = false;
                    WriteValue(builder, item);
                }

                builder.Append(']');
                break;
            case JsonValueKind.Object:
                WriteObject(builder, value);
                break;
            default:
                throw new JsonException($"Unsupported JSON value kind: {value.ValueKind}.");
        }
    }

    private static void WriteObject(StringBuilder builder, JsonElement value)
    {
        var members = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (JsonProperty property in value.EnumerateObject())
        {
            // Python's json parser keeps the last value for a duplicate key.
            members[property.Name] = property.Value;
        }

        var names = new List<string>(members.Keys);
        names.Sort(CompareCodePoints);

        builder.Append('{');
        for (int index = 0; index < names.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            string name = names[index];
            WriteString(builder, name);
            builder.Append(':');
            WriteValue(builder, members[name]);
        }

        builder.Append('}');
    }

    private static void WriteString(StringBuilder builder, string value)
    {
        builder.Append('"');
        foreach (char character in value)
        {
            switch (character)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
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
                    if (character < 0x20)
                    {
                        builder.Append("\\u");
                        builder.Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
    }

    private static int CompareCodePoints(string left, string right)
    {
        int leftIndex = 0;
        int rightIndex = 0;
        while (leftIndex < left.Length && rightIndex < right.Length)
        {
            int leftPoint = CodePointAt(left, ref leftIndex);
            int rightPoint = CodePointAt(right, ref rightIndex);
            if (leftPoint != rightPoint)
            {
                return leftPoint < rightPoint ? -1 : 1;
            }
        }

        return (left.Length - leftIndex).CompareTo(right.Length - rightIndex);
    }

    private static int CodePointAt(string text, ref int index)
    {
        char current = text[index];
        if (char.IsHighSurrogate(current) &&
            index + 1 < text.Length &&
            char.IsLowSurrogate(text[index + 1]))
        {
            int point = char.ConvertToUtf32(current, text[index + 1]);
            index += 2;
            return point;
        }

        index++;
        return current;
    }

    private static string FormatDouble(double value)
    {
        if (value == 0.0)
        {
            return "0";
        }

        bool negative = value < 0;
        if (negative)
        {
            value = -value;
        }

        if (value < 9_007_199_254_740_992d && Math.Floor(value) == value)
        {
            string integer = ((long)value).ToString(CultureInfo.InvariantCulture);
            return negative ? "-" + integer : integer;
        }

        string text = value.ToString("R", CultureInfo.InvariantCulture);

        string mantissa = text;
        int exponent = 0;
        int exponentIndex = text.IndexOfAny(['E', 'e']);
        if (exponentIndex >= 0)
        {
            mantissa = text[..exponentIndex];
            exponent = int.Parse(text[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        int dotIndex = mantissa.IndexOf('.');
        string digits;
        int decimalPosition;
        if (dotIndex >= 0)
        {
            digits = mantissa.Remove(dotIndex, 1);
            decimalPosition = dotIndex;
        }
        else
        {
            digits = mantissa;
            decimalPosition = mantissa.Length;
        }

        int leadingZeros = 0;
        while (leadingZeros < digits.Length - 1 && digits[leadingZeros] == '0')
        {
            leadingZeros++;
        }

        digits = digits[leadingZeros..];
        decimalPosition -= leadingZeros;

        int trailingZeros = 0;
        while (trailingZeros < digits.Length - 1 && digits[digits.Length - 1 - trailingZeros] == '0')
        {
            trailingZeros++;
        }

        if (trailingZeros > 0)
        {
            digits = digits[..^trailingZeros];
        }

        int scientificExponent = decimalPosition + exponent - 1;

        string result;
        if (scientificExponent >= -4 && scientificExponent < 16)
        {
            result = FormatFixed(digits, scientificExponent);
        }
        else
        {
            result = FormatScientific(digits, scientificExponent);
        }

        return negative ? "-" + result : result;
    }

    private static string FormatFixed(string digits, int exponent)
    {
        if (exponent >= 0)
        {
            int integerDigits = exponent + 1;
            if (digits.Length <= integerDigits)
            {
                return digits + new string('0', integerDigits - digits.Length) + ".0";
            }

            return digits[..integerDigits] + "." + digits[integerDigits..];
        }

        return "0." + new string('0', -exponent - 1) + digits;
    }

    private static string FormatScientific(string digits, int exponent)
    {
        string mantissa = digits.Length == 1
            ? digits
            : digits[..1] + "." + digits[1..];

        string sign = exponent < 0 ? "-" : "+";
        string magnitude = Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
        return mantissa + "e" + sign + magnitude;
    }
}
