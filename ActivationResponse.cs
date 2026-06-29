using System.Collections.Generic;

namespace BJlauncherdemo.Models;

public class ActivationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<Mod> Mods { get; set; } = new();
}