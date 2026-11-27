
using System;
using System.Collections.Generic;

namespace ChatClient.Models;

public class ChatMessage
{
    public string Type { get; set; } = "";
    public string Nick { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime Time { get; set; }
    public List<string>? Users { get; set; }
    public string? Target { get; set; }
}
