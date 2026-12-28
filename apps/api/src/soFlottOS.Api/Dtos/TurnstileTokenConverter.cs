using System.Text.Json;
using System.Text.Json.Serialization;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Dtos;

public sealed class TurnstileTokenConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return reader.GetString();
        throw new MalformedTurnstileTokenException();
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
