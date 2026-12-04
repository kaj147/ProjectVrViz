using Godot;

[GlobalClass]
public abstract partial class BasePlayer : CharacterBody3D
{
    public enum State { Moving, PickingUp, Throwing, Slashing, Kicking, Blocking, Hurt, Dying }

    [Export] public float Gravity { get; set; } = 20.0f;
    [Export] public float Acceleration { get; set; } = 30.0f;
    [Export] public float JumpForce { get; set; } = 12.0f;
    [Export] public float RunSpeed { get; set; } = 5.0f;
    [Export] public float WalkSpeed { get; set; } = 3.0f;

    public HealthComponent Health { get; protected set; }
    public EquipmentComponent Equipment { get; protected set; }
    public RayCast3D SelectRaycast { get; protected set; }
    public RayCast3D WeaponReachRaycast { get; protected set; }
    public RayCast3D KickRaycast { get; protected set; }
    public AudioStreamPlayer3D ActionAudioStreamPlayer { get; protected set; }
    public AudioStreamPlayer3D FootstepAudioStreamPlayer { get; protected set; }
    public AudioStreamPlayer3D VocalAudioStreamPlayer { get; protected set; }
    public AnimationPlayer AnimationPlayer { get; protected set; }
    public Camera3D Camera { get; protected set; }
    public State CurrentState { get; protected set; }
    public PlayerState StateNode { get; protected set; }
    public PickableItem CurrentPickableFocusedItem { get; protected set; }
    public Vector3 PushbackForce;

    protected void RegisterPlayer()
    {
        GameState.Instance.RegisterPlayer(this);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerSpawned, this);
    }

    public virtual void ProcessMovement(double delta, float speedMultiplier = 1.0f)
    {
    }

    public virtual void SwitchState(State state, PlayerStateData data = null)
    {
    }

    public virtual bool CanPickupObject()
    {
        return false;
    }

    public virtual void TryReceiveHit(Enemy source, int damage)
    {
        if (Health != null)
        {
            Health.TakeDamage(damage);
            GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerHurt, this);
        }
    }

    public virtual void TakeAcidDamage()
    {
    }

    public virtual void TakeSpikeDamage(SpikesTrap trap)
    {
    }
}
