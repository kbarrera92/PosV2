using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Pos.Audit;

/// <summary>
/// SHA-256 of the previous hash followed by the canonical form of an entry. The form is frozen:
/// changing a byte of it breaks every chain already written, so a new one needs a new version.
/// It does not depend on how <c>jsonb</c> rearranges what it stores.
/// </summary>
internal static class AuditHash
{
    public const int Length = SHA256.HashSizeInBytes;

    // Explicit because the escaping is part of the frozen form.
    private static readonly JsonWriterOptions Format = new() { Encoder = JavaScriptEncoder.Default };

    public static byte[] Compute(AuditEntry entry)
    {
        var buffer = new ArrayBufferWriter<byte>();
        buffer.Write(entry.PrevHash);

        using (var writer = new Utf8JsonWriter(buffer, Format))
        {
            writer.WriteStartObject();
            writer.WriteNumber("v", 1);
            writer.WriteString("id", entry.Id);
            writer.WriteString("business_date", entry.BusinessDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            writer.WriteString(
                "occurred_at",
                entry.OccurredAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture));
            writer.WriteString("node_id", entry.NodeId);
            writer.WriteNumber("seq", entry.Seq);
            WriteId(writer, "user_id", entry.UserId);
            WriteId(writer, "authorized_by", entry.AuthorizedBy);
            writer.WriteString("action", entry.Action);
            writer.WriteString("entity_type", entry.EntityType);
            WriteId(writer, "entity_id", entry.EntityId);
            WriteDocument(writer, "before", entry.Before);
            WriteDocument(writer, "after", entry.After);
            writer.WriteString("reason", entry.Reason);
            WriteId(writer, "device", entry.Device);
            writer.WriteEndObject();
        }

        return SHA256.HashData(buffer.WrittenSpan);
    }

    private static void WriteId(Utf8JsonWriter writer, string name, Guid? id)
    {
        if (id is { } value)
        {
            writer.WriteString(name, value);
        }
        else
        {
            writer.WriteNull(name);
        }
    }

    private static void WriteDocument(Utf8JsonWriter writer, string name, string? json)
    {
        writer.WritePropertyName(name);

        if (json is null)
        {
            writer.WriteNullValue();
            return;
        }

        using var document = JsonDocument.Parse(json);
        WriteValue(writer, document.RootElement);
    }

    private static void WriteValue(Utf8JsonWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                // As jsonb does, the last of two equal keys wins.
                var properties = new SortedDictionary<string, JsonElement>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    properties[property.Name] = property.Value;
                }

                writer.WriteStartObject();
                foreach (var (name, value) in properties)
                {
                    writer.WritePropertyName(name);
                    WriteValue(writer, value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteValue(writer, item);
                }

                writer.WriteEndArray();
                break;

            case JsonValueKind.Number:
                writer.WriteRawValue(Normalize(element.GetRawText()));
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    // One spelling per value, without going through a type that could lose digits: significant
    // digits and a power of ten, so 1.50 and 15e-1 are both "15e-1".
    private static string Normalize(string number)
    {
        var parts = number.Split('e', 'E');
        var mantissa = parts[0].TrimStart('-');
        var exponent = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 0;

        var point = mantissa.IndexOf('.', StringComparison.Ordinal);
        if (point >= 0)
        {
            exponent -= mantissa.Length - point - 1;
            mantissa = mantissa.Remove(point, 1);
        }

        var digits = mantissa.TrimStart('0');
        var significant = digits.TrimEnd('0');
        if (significant.Length == 0)
        {
            return "0";
        }

        exponent += digits.Length - significant.Length;
        var sign = number.StartsWith('-') ? "-" : string.Empty;
        var power = exponent == 0 ? string.Empty : "e" + exponent.ToString(CultureInfo.InvariantCulture);
        return sign + significant + power;
    }
}
