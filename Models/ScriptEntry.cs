namespace HelpDesk_Pro_Tools.Models;

/// <summary>One entry in scripts.json.</summary>
public class ScriptEntry
{
    public string Name { get; set; } = "";

    /// <summary>Absolute, UNC or relative path (to the exe's folder), or an https:// URL.</summary>
    public string Path { get; set; } = "";

    /// <summary>Optional extra arguments. "{PC}" is replaced with the current remote PC name.</summary>
    public string? Arguments { get; set; }

    public string? Description { get; set; }
}
