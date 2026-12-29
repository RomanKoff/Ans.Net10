// rev 2026-12-28

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ans.Net10.Common.Json
{

    /// <summary>
    /// Конвертер для гибкого чтения логических значений (bool)
    /// из различных типов JSON-токенов (True, False, String, Number).
    /// </summary>
    public class BoolConverter
        : JsonConverter<bool>
    {

        /* functions */


        /// <inheritdoc />
        public override bool Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.True:
                    return true;
                case JsonTokenType.False:
                    return false;
                case JsonTokenType.String:
                    var s1 = reader.GetString();
                    if (bool.TryParse(s1, out var b1))
                        return b1;
                    if (int.TryParse(s1, CultureInfo.InvariantCulture, out var i1))
                        return i1 != 0;
                    return false;
                case JsonTokenType.Number:
                    return reader.TryGetInt64(out long l1)
                        ? l1 != 0 : reader.TryGetDouble(out double d1) && d1 != 0;
                default:
                    throw new JsonException(
                        $"[Ans.Net10.Common] Unsupported token for conversion to a Boolean value: {reader.TokenType}");
            }
        }


        /* methods */


        /// <inheritdoc />
        public override void Write(
            Utf8JsonWriter writer,
            bool value,
            JsonSerializerOptions options)
        {
            writer.WriteBooleanValue(value);
        }

    }

}
