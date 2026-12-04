using Godot;

[GlobalClass]
public abstract partial class BasePlayer : CharacterBody3D
{
    [Export] public float Gravity { get; set; } = 20.0f;

    public HealthComponent Health { get; protected set; }
    public EquipmentComponent Equipment { get; protected set; }
    public RayCast3D SelectRaycast { get; protected set; }
    public RayCast3D WeaponReachRaycast { get; protected set; }

    protected void RegisterPlayer()
    {
        GameState.Instance.RegisterPlayer(this);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerSpawned, this);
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
