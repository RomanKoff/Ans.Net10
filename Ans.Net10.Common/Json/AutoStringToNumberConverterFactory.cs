// rev 2026-12-28

using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ans.Net10.Common.Json
{

    /// <summary>
    /// Фабрика конвертеров для автоматического преобразования
    /// строковых значений из JSON в числовые типы данных.
    /// </summary>
    public class AutoStringToNumberConverterFactory
        : JsonConverterFactory
    {

        /* functions */


        /// <inheritdoc />
        public override bool CanConvert(
            Type typeToConvert)
        {
            return Type.GetTypeCode(typeToConvert) switch
            {
                TypeCode.Byte or
                TypeCode.SByte or
                TypeCode.UInt16 or
                TypeCode.UInt32 or
                TypeCode.UInt64 or
                TypeCode.Int16 or
                TypeCode.Int32 or
                TypeCode.Int64 or
                TypeCode.Decimal or
                TypeCode.Double or
                TypeCode.Single => true,
                _ => false,
            };
        }


        /// <inheritdoc />
        public override JsonConverter CreateConverter(
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            var converterType1 = typeof(AutoStringToNumberConverter<>)
                .MakeGenericType(typeToConvert);
            return (JsonConverter)Activator
                .CreateInstance(converterType1)!;
        }


        /* nested classes */


        private sealed class AutoStringToNumberConverter<T>
            : JsonConverter<T>
            where T : struct, INumber<T>
        {

            /* functions */


            public override T Read(
                ref Utf8JsonReader reader,
                Type typeToConvert,
                JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.Number)
                {
                    if (typeof(T) == typeof(decimal) && reader.TryGetDecimal(out decimal m1))
                        return (T)(object)m1;
                    if (typeof(T) == typeof(long) && reader.TryGetInt64(out long l1))
                        return (T)(object)l1;
                    if (typeof(T) == typeof(ulong) && reader.TryGetUInt64(out ulong ul1))
                        return (T)(object)ul1;
                    if (typeof(T) == typeof(int) && reader.TryGetInt32(out int i1))
                        return (T)(object)i1;
                    return T.CreateChecked(reader.GetDouble());
                }
                if (reader.TokenType == JsonTokenType.String)
                {
                    var s1 = reader.GetString();
                    if (T.TryParse(s1, NumberStyles.Any, CultureInfo.InvariantCulture, out T result1))
                        return result1;
                }
                throw new JsonException(
                    $"[Ans.Net10.Common] Failed to convert the value of type {reader.TokenType} to the numeric type {typeof(T).Name}");
            }


            /* methods */


            public override void Write(
                Utf8JsonWriter writer,
                T value,
                JsonSerializerOptions options)
            {
                switch (value)
                {
                    case decimal m1:
                        writer.WriteNumberValue(m1);
                        break;
                    case long l1:
                        writer.WriteNumberValue(l1);
                        break;
                    case ulong ul1:
                        writer.WriteNumberValue(ul1);
                        break;
                    case int i1:
                        writer.WriteNumberValue(i1);
                        break;
                    case uint ui1:
                        writer.WriteNumberValue(ui1);
                        break;
                    case short s1:
                        writer.WriteNumberValue(s1);
                        break;
                    case ushort us1:
                        writer.WriteNumberValue(us1);
                        break;
                    case byte b1:
                        writer.WriteNumberValue(b1);
                        break;
                    case sbyte sb1:
                        writer.WriteNumberValue(sb1);
                        break;
                    case float f1:
                        writer.WriteNumberValue(f1);
                        break;
                    case double d1:
                        writer.WriteNumberValue(d1);
                        break;
                    default:
                        writer.WriteNumberValue(double.CreateChecked(value));
                        break;
                }
            }

        }

    }

}
