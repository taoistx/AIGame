using Godot;

public partial class DialogueUi : CanvasLayer
{
    private Panel _panel = null!;
    private Label _nameLabel = null!;
    private Label _textLabel = null!;

    public override void _Ready()
    {
        _panel = GetNode<Panel>("Panel");
        _nameLabel = GetNode<Label>("Panel/NameLabel");
        _textLabel = GetNode<Label>("Panel/TextLabel");
    }

    public void UpdateDialogue(string npcName, string text)
    {
        _nameLabel.Text = npcName;
        _textLabel.Text = text;
    }

    public void Open()
    {
        _panel.Show();
    }

    public void Close()
    {
        _panel.Hide();
    }
}
