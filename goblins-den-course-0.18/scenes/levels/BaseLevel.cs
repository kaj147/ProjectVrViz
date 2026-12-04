using Godot;
using System;

[GlobalClass]
public partial class BaseLevel : Node3D
{
    public override void _Ready()
    {
        // var player = GD.Load<PackedScene>("res://scenes/characters/player/player.tscn").Instantiate<Player>();
        // AddChild(player);
        // player.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;

        XRInterface xrInterface = XRServer.FindInterface("OpenXR");
        bool useVr = xrInterface != null &&
                     (xrInterface.IsInitialized() || xrInterface.Initialize());

        if (useVr)
        {
            GetViewport().UseXR = true;

            var vrPlayer = GD.Load<PackedScene>(
                "res://scenes/characters/player/VR/VRPlayer.tscn"
            ).Instantiate<VRPlayer>();

            AddChild(vrPlayer);
            vrPlayer.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
            GD.Print("VR player spawned");
        }
        else
        {
            var player = GD.Load<PackedScene>(
                "res://scenes/characters/player/player.tscn"
            ).Instantiate<Player>();

            AddChild(player);
            player.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
            GD.Print("Desktop player spawned");
        }
    }
}
