using Godot;
using System;

public partial class GameEvents : Node
{
    public static GameEvents Instance { get; private set; }
    public enum ImpactIntensity { Low, Medium, High }
    [Signal] public delegate void ImpactFeltEventHandler(ImpactIntensity intensity);
    [Signal] public delegate void CurrentKeysChangedEventHandler(Door.KeyColor color);
    [Signal] public delegate void LevelRestartedEventHandler();
    [Signal] public delegate void PlayerDeadEventHandler();
    [Signal] public delegate void PlayerHurtEventHandler(BasePlayer player);
    [Signal] public delegate void PlayerSpawnedEventHandler(BasePlayer player);
    [Signal] public delegate void PossibleActionChangedEventHandler(string action);
    [Signal] public delegate void ShieldChangedEventHandler(ShieldData shieldData);
    [Signal] public delegate void WeaponChangedEventHandler(WeaponData weaponData);
    public override void _EnterTree() => Instance = this;
}
