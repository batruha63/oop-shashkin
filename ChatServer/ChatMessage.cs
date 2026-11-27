
using System.Text.Json;

namespace ChatServer;

public record ChatMessage(
    string Type,
    string Nick,
    string Text,
    DateTime Time,
    List<string>? Users = null,
    string? Target = null
)
{
    public string ToJson()
    {
        return JsonSerializer.Serialize(this);
    }

    public static ChatMessage FromJson(string json)
    {
        return JsonSerializer.Deserialize<ChatMessage>(json)
            ?? throw new InvalidOperationException("Invalid message");
    }
}
