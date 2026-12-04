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

            var vrScene = GD.Load<PackedScene>(
                "res://scenes/characters/player/VR/VRPlayer.tscn"
            );

            Node vrNode = vrScene.Instantiate();

            if (vrNode is VRPlayer vrPlayer)
            {
                AddChild(vrPlayer);
                vrPlayer.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
                GD.Print("VR player spawned");
            }
            else
            {
                vrNode.QueueFree();
                GD.PushError("VRPlayer scene root is not using VrPlayer.cs. Spawning desktop player instead.");

                var player = GD.Load<PackedScene>(
                    "res://scenes/characters/player/player.tscn"
                ).Instantiate<Player>();

                AddChild(player);
                player.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
            }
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
