using Godot;

public partial class Player : CharacterBody3D
{
    [Export]
    public float Speed { get; set; } = 5.0f;

    public Node? NearbyNpc { get; set; } = null;
    public bool IsTalking { get; set; } = false;

    private MeshInstance3D _visual = null!;
    private Camera3D _camera = null!;
    private DialogueUi? _dialogueUi;

    public override void _Ready()
    {
        _visual = GetNode<MeshInstance3D>("Visual");
        _camera = GetNode<Camera3D>("Camera3D");
        _dialogueUi = GetNode<DialogueUi>("../DialogueUI");

        _SetupInputActions();
        _SetupVisual();
        _SetupCamera();

        // Connect interaction area signals programmatically
        var interactionArea = GetNode<Area3D>("InteractionArea");
        interactionArea.BodyEntered += OnInteractionAreaBodyEntered;
        interactionArea.BodyExited += OnInteractionAreaBodyExited;
    }

    private void _SetupInputActions()
    {
        var actions = new System.Collections.Generic.Dictionary<string, Key>
        {
            { "move_left", Key.A },
            { "move_right", Key.D },
            { "move_forward", Key.W },
            { "move_back", Key.S },
            { "interact", Key.Enter },
        };

        foreach (var kvp in actions)
        {
            if (!InputMap.HasAction(kvp.Key))
            {
                InputMap.AddAction(kvp.Key);
                var evt = new InputEventKey();
                evt.Keycode = kvp.Value;
                InputMap.ActionAddEvent(kvp.Key, evt);
            }
        }
    }

    private void _SetupVisual()
    {
        var mat = new StandardMaterial3D();
        mat.AlbedoColor = new Color(0.2f, 0.5f, 1.0f);
        mat.Metallic = 0.3f;
        mat.Roughness = 0.6f;
        _visual.MaterialOverride = mat;
    }

    private void _SetupCamera()
    {
        _camera.Current = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsTalking)
        {
            Velocity = Vector3.Zero;
            MoveAndSlide();
            return;
        }

        Vector2 inputDir = Input.GetVector(
            "move_left", "move_right", "move_forward", "move_back"
        );

        Camera3D cam = GetViewport().GetCamera3D();
        Vector3 forward = -cam.GlobalTransform.Basis.Z;
        forward.Y = 0;
        forward = forward.Normalized();
        Vector3 right = cam.GlobalTransform.Basis.X;
        right.Y = 0;
        right = right.Normalized();

        Vector3 direction = forward * -inputDir.Y + right * inputDir.X;
        if (direction.Length() > 0)
            direction = direction.Normalized();

        if (direction.Length() > 0)
        {
            Velocity = new Vector3(direction.X * Speed, Velocity.Y, direction.Z * Speed);
        }
        else
        {
            float decel = Speed * 10.0f * (float)delta;
            Velocity = new Vector3(
                Mathf.MoveToward(Velocity.X, 0.0f, decel),
                Velocity.Y,
                Mathf.MoveToward(Velocity.Z, 0.0f, decel)
            );
        }

        MoveAndSlide();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("interact"))
        {
            if (IsTalking && NearbyNpc is Npc npc)
            {
                string line = npc.AdvanceDialogue();
                if (string.IsNullOrEmpty(line))
                {
                    _EndDialogue();
                }
                else
                {
                    _dialogueUi?.UpdateDialogue(npc.DisplayName, line);
                }
            }
            else if (NearbyNpc is Npc nearby)
            {
                _StartDialogue(nearby);
            }

            GetViewport().SetInputAsHandled();
        }
    }

    private void _StartDialogue(Npc npc)
    {
        if (npc.DialogueLines.Length == 0)
            return;

        IsTalking = true;
        npc.IsTalking = true;
        npc.CurrentLine = 0;

        _dialogueUi?.Open();
        string firstLine = npc.DialogueLines[0];
        _dialogueUi?.UpdateDialogue(npc.DisplayName, firstLine);
        GD.Print("对话开始");

        if (npc.EnableAiBridge)
            npc.CallAiBridge(firstLine);
    }

    private void _EndDialogue()
    {
        IsTalking = false;
        if (NearbyNpc is Npc npc)
        {
            npc.IsTalking = false;
            npc.CurrentLine = 0;
        }

        GD.Print("对话结束");
        _dialogueUi?.Close();
    }

    private void OnInteractionAreaBodyEntered(Node body)
    {
        if (body.IsInGroup("npc") && body is Npc npc)
        {
            NearbyNpc = npc;
            npc.SetPromptVisible(true);
        }
    }

    private void OnInteractionAreaBodyExited(Node body)
    {
        if (body == NearbyNpc && NearbyNpc is Npc npc)
        {
            npc.SetPromptVisible(false);
            NearbyNpc = null;
        }
    }
}
