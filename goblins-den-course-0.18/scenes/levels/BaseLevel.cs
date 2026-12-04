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
        bool useVr = xrInterface != null;

        if (useVr && !xrInterface.IsInitialized())
            useVr = xrInterface.Initialize();

        GD.Print(useVr ? "OpenXR initialized for VR player" : "OpenXR unavailable; using desktop player");

        if (useVr)
        {
            GetViewport().UseXR = true;

            var vrScene = GD.Load<PackedScene>(
                "res://scenes/characters/player/VR/VRPlayer.tscn"
            );

            Node vrNode = vrScene.Instantiate();

            if (vrNode is not VRPlayer)
            {
                var vrScript = GD.Load<CSharpScript>(
                    "res://scenes/characters/player/VR/VrPlayer.cs"
                );

                if (vrScript != null)
                    vrNode.SetScript(vrScript);
            }

            if (vrNode is VRPlayer vrPlayer)
            {
                AddChild(vrPlayer);
                vrPlayer.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
                GD.Print("VR player spawned");
            }
            else
            {
                AddChild(vrNode);
                if (vrNode is Node3D vrNode3D)
                    vrNode3D.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
                GD.PushError("VR root was loaded, but VrPlayer.cs could not be attached. Restart Godot after rebuilding C#.");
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
