using Godot;

[GlobalClass]
public partial class VrPlayer : BasePlayer
{
    [Export] public float SnapTurnAngle { get; set; } = 45.0f;
    [Export] public float StickDeadzone { get; set; } = 0.25f;

    private XROrigin3D origin;
    private XRCamera3D camera;
    private XRController3D leftHand;
    private XRController3D rightHand;
    private RayCast3D selectRaycast;
    private RayCast3D weaponReachRaycast;
    private PickableItem currentPickableFocusedItem;
    private bool snapTurnConsumed;
    private ulong lastControllerLog;

    public override void _Ready()
    {
        GetViewport().UseXR = true;
        
        origin = GetNode<XROrigin3D>("XROrigin3D");
        camera = origin.GetNode<XRCamera3D>("XRCamera3D");
        leftHand = origin.GetNode<XRController3D>("LeftHand");
        rightHand = origin.GetNode<XRController3D>("RightHand");
        selectRaycast = rightHand.GetNode<RayCast3D>("SelectRaycast");
        weaponReachRaycast = rightHand.GetNode<RayCast3D>("WeaponReachRaycast");

        SelectRaycast = selectRaycast;
        WeaponReachRaycast = weaponReachRaycast;

        EnableOpenXR();
        GD.Print($"VR controllers configured - left tracker: {leftHand.Tracker}, right tracker: {rightHand.Tracker}");
        RegisterPlayer();
    }

    private void EnableOpenXR()
    {
        XRInterface xrInterface = XRServer.FindInterface("OpenXR");

        if (xrInterface != null && xrInterface.IsInitialized())
        {
            GetViewport().UseXR = true;
            return;
        }

        if (xrInterface != null && xrInterface.Initialize())
            GetViewport().UseXR = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsOnFloor())
            Velocity -= Vector3.Up * Gravity * (float)delta;

        ProcessMovement(delta);
        MoveAndSlide();
        CheckSelection();
    }

    public override void ProcessMovement(double delta, float speedMultiplier = 1.0f)
    {
        Vector2 movement = GetMovementInput();

        if (movement.Length() < StickDeadzone)
            movement = Vector2.Zero;

        Vector3 forward = -camera.GlobalBasis.Z;
        Vector3 right = camera.GlobalBasis.X;
        forward.Y = 0;
        right.Y = 0;
        forward = forward.Normalized();
        right = right.Normalized();

        Vector3 desiredVelocity = (right * movement.X - forward * movement.Y) * WalkSpeed;
        Vector3 velocity = Velocity;
        velocity.X = Mathf.MoveToward(velocity.X, desiredVelocity.X, Acceleration * (float)delta);
        velocity.Z = Mathf.MoveToward(velocity.Z, desiredVelocity.Z, Acceleration * (float)delta);
        Velocity = velocity;

        ProcessSnapTurn();
    }

    private Vector2 GetMovementInput()
    {
        if (leftHand != null)
        {
            Vector2 stick = leftHand.GetVector2("primary");
            if (stick.Length() == 0.0f)
                stick = leftHand.GetVector2("secondary");

            if (stick.Length() > StickDeadzone)
            {
                ulong now = Time.GetTicksMsec();
                if (now - lastControllerLog > 1000)
                {
                    lastControllerLog = now;
                    GD.Print($"VR movement stick: {stick}");
                }
                return stick;
            }
        }

        return Input.GetVector(
            "VrMoveLeft",
            "VrMoveRight",
            "VrMoveBack",
            "VrMoveForward"
        );
    }

    private void ProcessSnapTurn()
    {
        float turnInput = 0.0f;

        if (rightHand != null)
        {
            Vector2 stick = rightHand.GetVector2("primary");
            if (stick.Length() == 0.0f)
                stick = rightHand.GetVector2("secondary");

            if (stick.Length() > StickDeadzone)
            {
                ulong now = Time.GetTicksMsec();
                if (now - lastControllerLog > 1000)
                {
                    lastControllerLog = now;
                    GD.Print($"VR snap turn stick: {stick}");
                }
                turnInput = Mathf.Sign(stick.X);
            }
        }

        if (turnInput == 0.0f)
        {
            turnInput = Input.GetActionStrength("VrTurnRight") -
                       Input.GetActionStrength("VrTurnLeft");
        }

        if (turnInput != 0.0f && !snapTurnConsumed)
        {
            RotateY(-turnInput * Mathf.DegToRad(SnapTurnAngle));
            snapTurnConsumed = true;
        }
        else if (turnInput == 0.0f)
        {
            snapTurnConsumed = false;
        }
    }

    private void CheckSelection()
    {
        PickableItem target = null;

        if (selectRaycast != null && selectRaycast.IsColliding())
            target = selectRaycast.GetCollider() as PickableItem;

        if (target == currentPickableFocusedItem)
            return;

        if (IsInstanceValid(currentPickableFocusedItem) && !currentPickableFocusedItem.IsQueuedForDeletion())
            currentPickableFocusedItem.Unhighlight();

        currentPickableFocusedItem = target;

        if (IsInstanceValid(target))
            target.Highlight();
    }

    public override bool CanPickupObject()
    {
        return IsInstanceValid(currentPickableFocusedItem) &&
               !currentPickableFocusedItem.IsQueuedForDeletion();
    }

    public PickableItem GetFocusedPickableItem()
    {
        return CanPickupObject() ? currentPickableFocusedItem : null;
    }
}
