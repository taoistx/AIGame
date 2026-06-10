using Godot;
using System;

public partial class Npc : StaticBody3D
{
    [Export]
    public string DisplayName { get; set; } = "NPC";

    [Export]
    public string[] DialogueLines { get; set; } = ["你好！", "今天天气真不错。"];

    [Export]
    public bool EnableAiBridge { get; set; } = false;

    public int CurrentLine { get; set; } = 0;
    public bool IsTalking { get; set; } = false;

    private MeshInstance3D _visual = null!;
    private Label3D _prompt = null!;

    public override void _Ready()
    {
        AddToGroup("npc");

        _visual = GetNode<MeshInstance3D>("Visual");
        _prompt = GetNode<Label3D>("InteractPrompt");
        _prompt.Visible = false;

        _SetupVisual();
    }

    private void _SetupVisual()
    {
        var mat = new StandardMaterial3D();
        mat.AlbedoColor = new Color(1.0f, 0.5f, 0.2f, 1.0f);
        mat.Metallic = 0.2f;
        mat.Roughness = 0.7f;
        _visual.MaterialOverride = mat;
    }

    public void SetPromptVisible(bool visible)
    {
        _prompt.Visible = visible;
    }

    public string AdvanceDialogue()
    {
        CurrentLine++;
        if (CurrentLine >= DialogueLines.Length)
            return "";

        string line = DialogueLines[CurrentLine];
        if (EnableAiBridge)
            CallAiBridge(line);

        return line;
    }

    internal void CallAiBridge(string text)
    {
        string bridgeDll = ProjectSettings.GlobalizePath("res://AiBridge/bin/Debug/net8.0/AiBridge.dll");
        var output = new Godot.Collections.Array();
        int exitCode = OS.Execute("dotnet", ["exec", bridgeDll, "--text", text], output);

        if (exitCode == 0 && output.Count > 0)
        {
            GD.Print($"[AI Bridge] 发送: \"{text}\" → 回复: \"{output[0].AsString().StripEdges()}\"");
        }
        else
        {
            GD.Print($"[AI Bridge] 调用失败: exit={exitCode}");
        }
    }
}
