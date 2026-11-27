using Godot;
using System;

[GlobalClass]
public partial class Player : CharacterBody3D
{
    [Export] public float Acceleration { get; set; }
    [Export] public float JumpForce { get; set; }
    [Export] public float Gravity { get; set; }
    [Export] public float MouseSensitivity { get; set; }
    [Export] public float RunSpeed { get; set; }
    [Export] public float WalkSpeed { get; set; }
    public AudioStreamPlayer3D ActionAudioStreamPlayer { get; private set; }
    public AnimationPlayer AnimationPlayer { get; private set; }
    public Camera3D Camera { get; private set; }
    public AudioStreamPlayer3D FootstepAudioStreamPlayer { get; private set; }
    public RayCast3D KickRaycast { get; private set; }
    public EquipmentComponent Equipment { get; private set; }
    public HealthComponent Health { get; private set; }
    public RayCast3D SelectRaycast { get; private set; }
    public AudioStreamPlayer3D VocalAudioStreamPlayer { get; private set; }
    public RayCast3D WeaponReachRaycast { get; private set; }
    public enum State { Moving, PickingUp, Throwing, Slashing, Kicking, Blocking, Hurt, Dying }
    public State CurrentState { get; private set; }
    public PlayerState StateNode { get; private set; }
    public PickableItem CurrentPickableFocusedItem { get; private set; }
    public Vector3 PushbackForce;
    private Vector2 _inputDir;
    private string _currentPossibleAction = "";
    public override void _Ready()
    {
        ActionAudioStreamPlayer = GetNode<AudioStreamPlayer3D>("%ActionAudioStreamPlayer");
        AnimationPlayer = GetNode<AnimationPlayer>("character/AnimationPlayer");
        Camera = GetNode<Camera3D>("%MainCamera");
        FootstepAudioStreamPlayer = GetNode<AudioStreamPlayer3D>("%FootstepAudioStreamPlayer");
        KickRaycast = GetNode<RayCast3D>("%KickRaycast");
        Equipment = GetNode<EquipmentComponent>("%EquipmentComponent");
        Health = GetNode<HealthComponent>("%HealthComponent");
        SelectRaycast = GetNode<RayCast3D>("%SelectRaycast");
        VocalAudioStreamPlayer = GetNode<AudioStreamPlayer3D>("%VocalAudioStreamPlayer");
        WeaponReachRaycast = GetNode<RayCast3D>("%WeaponReachRaycast");
        Input.MouseMode = Input.MouseModeEnum.Captured;
        GameState.Instance.RegisterPlayer(this);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerSpawned, this);
        GameEvents.Instance.CurrentKeysChanged += OnCurrentKeysChanged;
        SwitchState(State.Moving);
    }
    public override void _ExitTree() => GameEvents.Instance.CurrentKeysChanged -= OnCurrentKeysChanged;
    public override void _Process(double delta) => _inputDir = Input.GetVector("strafe_left", "strafe_right", "backward", "forward");
    public override void _PhysicsProcess(double delta)
    {
        if (!IsOnFloor()) Velocity -= new Vector3(0, Gravity, 0);
        PushbackForce = PushbackForce.MoveToward(Vector3.Zero, (float)delta * 15);
        Velocity += PushbackForce;
        MoveAndSlide();
        CheckForSelection();
        string action = SelectRaycast.IsColliding() ? "[E] Pick Up" : KickRaycast.IsColliding() && KickRaycast.GetCollider() is Door ? "[F] Open" : "";
        if (action != _currentPossibleAction) GameEvents.Instance.EmitSignal(GameEvents.SignalName.PossibleActionChanged, action);
        _currentPossibleAction = action;
    }
    public void ProcessMovement(double delta, float speedMultiplier = 1)
    {
        var input = new Vector3(_inputDir.X, 0, -_inputDir.Y);
        float speed = (Input.IsActionPressed("run") ? RunSpeed : WalkSpeed) * speedMultiplier;
        var desired = Transform.Basis * input * speed;
        var velocity = Velocity;
        velocity.X = Mathf.MoveToward(velocity.X, desired.X, Acceleration * (float)delta);
        velocity.Z = Mathf.MoveToward(velocity.Z, desired.Z, Acceleration * (float)delta);
        Velocity = velocity;
    }
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouseMotion motion || Camera == null) return;
        RotateY(-motion.Relative.X * MouseSensitivity);
        Camera.RotateX(-motion.Relative.Y * MouseSensitivity);
        var rotation = Camera.Rotation;
        rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-70), Mathf.DegToRad(70));
        Camera.Rotation = rotation;
    }
    public void SwitchState(State state, PlayerStateData data = null)
    {
        if (StateNode != null)
        {
            StateNode.Deactivate();
            RemoveChild(StateNode);
            StateNode.QueueFree();
        }
        data ??= new PlayerStateData();
        StateNode = state switch
        {
            State.Moving => new PlayerStateMoving(), State.PickingUp => new PlayerStatePickingUp(),
            State.Throwing => new PlayerStateThrowing(), State.Slashing => new PlayerStateSlashing(),
            State.Kicking => new PlayerStateKicking(), State.Blocking => new PlayerStateBlocking(),
            State.Hurt => new PlayerStateHurt(), State.Dying => new PlayerStateDying(),
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };
        StateNode.Initialize(this, data);
        StateNode.Name = "State: " + state;
        CurrentState = state;
        AddChild(StateNode);
    }
    private void CheckForSelection()
    {
        var target = SelectRaycast.IsColliding() ? SelectRaycast.GetCollider() as PickableItem : null;
        if (target == CurrentPickableFocusedItem) return;
        if (IsInstanceValid(CurrentPickableFocusedItem) && !CurrentPickableFocusedItem.IsQueuedForDeletion()) CurrentPickableFocusedItem.Unhighlight();
        CurrentPickableFocusedItem = target;
        if (IsInstanceValid(target)) target.Highlight();
    }
    public void TryReceiveHit(Enemy source, int damage)
    {
        if (StateNode.CanGetHurt())
        {
            var data = new PlayerStateData().SetDamage(damage).SetImpactDirection(source.GlobalPosition.DirectionTo(GlobalPosition));
            AudioManager.Instance.Play("slash-hit", ActionAudioStreamPlayer);
            SwitchState(State.Hurt, data);
        }
        else if (CurrentState == State.Blocking)
        {
            AudioManager.Instance.Play("block", ActionAudioStreamPlayer);
            Equipment.ApplyShieldDamage(damage);
            source.TryStun();
        }
    }
    public bool CanPickupObject() => IsInstanceValid(CurrentPickableFocusedItem) && !CurrentPickableFocusedItem.IsQueuedForDeletion();
    public void TakeAcidDamage() { if (StateNode.CanDie()) SwitchState(State.Dying); }
    public void TakeSpikeDamage(SpikesTrap trap)
    {
        SwitchState(State.Hurt, new PlayerStateData().SetDamage(5).SetImpactDirection(trap.GlobalPosition.DirectionTo(GlobalPosition)));
    }
    private void OnCurrentKeysChanged(Door.KeyColor color) => AudioManager.Instance.Play(GameState.Instance.HasKey(color) ? "key-pickup" : "door-locked", VocalAudioStreamPlayer);
}
