using Godot;

// VR-speler: gebruikt de headsetrichting voor bewegen en een raycast vanaf de rechterhand
// om voorwerpen aan te wijzen. OpenXR zelf wordt centraal door BaseLevel gestart.
[GlobalClass]
public partial class VrPlayer : BasePlayer
{
    // Hoek per snap turn en minimale stickuitslag die als invoer telt.
    [Export] public float SnapTurnAngle { get; set; } = 45.0f;
    [Export] public float StickDeadzone { get; set; } = 0.25f;

    // Verwijzingen naar XR-nodes uit VRPlayer.tscn; zo hoeven ze niet elke frame opgezocht te worden.
    [Export] private XROrigin3D origin;
    [Export] private XRCamera3D camera;
    [Export] private XRController3D leftHand;
    [Export] private XRController3D rightHand;
    [Export] private RayCast3D selectRaycast;
    [Export]    private RayCast3D weaponReachRaycast;

    // Voorkomt herhaald draaien zolang de speler de stick ingedrukt houdt.
    private bool snapTurnConsumed;

    // Eén timer wordt gedeeld door beide stick-logs om de uitvoer te beperken.
    private ulong lastControllerLog;

    public override void _Ready()
    {
        // De XR-nodes worden gecachet en de raycasts worden beschikbaar gemaakt aan BasePlayer.
        // BaseLevel kiest al de VR-speler, initialiseert OpenXR en zet Viewport.UseXR aan.
        GetViewport().UseXR = true;
        // origin = GetNode<XROrigin3D>("XROrigin3D");
        // camera = origin.GetNode<XRCamera3D>("XRCamera3D");
        // leftHand = origin.GetNode<XRController3D>("LeftHand");
        // rightHand = origin.GetNode<XRController3D>("RightHand");
        // selectRaycast = rightHand.GetNode<RayCast3D>("SelectRaycast");
        // weaponReachRaycast = rightHand.GetNode<RayCast3D>("WeaponReachRaycast");

        // Handig bij het controleren of de controllers aan hun verwachte trackers gekoppeld zijn.
        GD.Print($"VR controllers configured - left tracker: {leftHand.Tracker}, right tracker: {rightHand.Tracker}");

        // Registreert deze speler bij de globale spelstatus en meldt de spawn aan andere systemen.
        RegisterPlayer();
    }

    public override void _PhysicsProcess(double delta)
    {
        // Gravity wordt hier toegepast; MoveAndSlide verwerkt daarna botsingen en verplaatsing.
        if (!IsOnFloor())
            Velocity -= Vector3.Up * Gravity * (float)delta;

        // Eerst snelheid/invoer bijwerken, dan bewegen en tenslotte het object onder de raycast bepalen.
        ProcessMovement(delta);
        MoveAndSlide();
        CheckSelection();
    }

    public override void ProcessMovement(double delta, float speedMultiplier = 1.0f)
    {
        Vector2 movement = GetMovementInput();

        // Kleine stickafwijkingen negeren zodat de speler niet onbedoeld langzaam blijft bewegen.
        if (movement.Length() < StickDeadzone)
            movement = Vector2.Zero;

        // Voorkom dat een diagonale stickuitslag meer snelheid oplevert dan een rechte uitslag.
        movement = movement.LimitLength();

        // Bewegen volgt de horizontale kijkrichting van de headset, niet de vaste wereldassen.
        Vector3 forward = -camera.GlobalBasis.Z;
        Vector3 right = camera.GlobalBasis.X;
        forward.Y = 0;
        right.Y = 0;
        forward = forward.Normalized();
        right = right.Normalized();

        // Zet de 2D-stick om naar snelheid op het grondvlak en pas eventuele externe snelheidsfactor toe.
        Vector3 desiredVelocity = (right * movement.X + forward * movement.Y) * WalkSpeed * speedMultiplier;
        Vector3 velocity = Velocity;
        velocity.X = Mathf.MoveToward(velocity.X, desiredVelocity.X, Acceleration * (float)delta);
        velocity.Z = Mathf.MoveToward(velocity.Z, desiredVelocity.Z, Acceleration * (float)delta);
        Velocity = velocity;

        ProcessSnapTurn();
    }

    private Vector2 GetMovementInput()
    {
        // De linker controller is de primaire invoerbron voor locomotie.
        if (leftHand != null)
        {
            Vector2 stick = leftHand.GetVector2("primary");

            // Probeert de secondary-vector als fallback; die is alleen bruikbaar als een profiel hem bindt.
            if (stick.Length() == 0.0f)
                stick = leftHand.GetVector2("secondary");

            if (stick.Length() > StickDeadzone)
            {
                // Beperk diagnostische uitvoer tot maximaal één bericht per seconde.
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
            "VrMoveForward",
            "VrMoveBack"
        );   
    }

    private void ProcessSnapTurn()
    {
        float turnInput = 0.0f;

        // De rechter controller wordt apart gebruikt voor draaien, zodat linker stickbeweging
        // niet tegelijk een snap turn veroorzaakt.
        if (rightHand != null)
        {
            Vector2 stick = rightHand.GetVector2("primary");

            // Probeert op de rechter controller eveneens de optionele secondary-vectoractie.
            if (stick.Length() == 0.0f)
                stick = rightHand.GetVector2("secondary");

            if (stick.Length() > StickDeadzone)
            {
                // Alleen de horizontale richting bepaalt links/rechts draaien.
                ulong now = Time.GetTicksMsec();
                if (now - lastControllerLog > 1000)
                {
                    lastControllerLog = now;
                    GD.Print($"VR snap turn stick: {stick}");
                }
                turnInput = Mathf.Sign(stick.X);
            }
        }

        // Actie-input als fallback wanneer er geen bruikbare XR-stickwaarde is.
        if (turnInput == 0.0f)
        {
            turnInput = Input.GetActionStrength("VrTurnRight") -
                       Input.GetActionStrength("VrTurnLeft");
        }

        if (turnInput != 0.0f && !snapTurnConsumed)
        {
            // Draai één keer per stickdruk; anders zou de speler elke physics-frame blijven draaien.
            RotateY(-turnInput * Mathf.DegToRad(SnapTurnAngle));
            snapTurnConsumed = true;
        }
        else if (turnInput == 0.0f)
        {
            // Zodra de stick losgelaten is, mag een volgende druk weer een draai uitvoeren.
            snapTurnConsumed = false;
        }
    }

    private void CheckSelection()
    {
        PickableItem target = null;

        // Alleen een collider van het juiste type kan het huidige focusdoel worden.
        if (selectRaycast != null && selectRaycast.IsColliding())
            target = selectRaycast.GetCollider() as PickableItem;

        // Geen werk doen als de raycast nog steeds hetzelfde voorwerp raakt.
        if (target == CurrentPickableFocusedItem)
            return;

        // Haal de markering van het vorige doel af, maar alleen als het nog bestaat.
        if (IsInstanceValid(CurrentPickableFocusedItem) && !CurrentPickableFocusedItem.IsQueuedForDeletion())
            CurrentPickableFocusedItem.Unhighlight();

        // Gebruik de gedeelde BasePlayer-property zodat andere spelersystemen dezelfde focus zien.
        CurrentPickableFocusedItem = target;

        // Markeer het nieuwe doel als het een geldig Godot-object is.
        if (IsInstanceValid(target))
            target.Highlight();
    }

    public override bool CanPickupObject()
    {
        // Een doel kan tijdens dezelfde frame al verwijderd zijn; controleer daarom beide voorwaarden.
        return IsInstanceValid(CurrentPickableFocusedItem) &&
               !CurrentPickableFocusedItem.IsQueuedForDeletion();
    }

    public PickableItem GetFocusedPickableItem()
    {
        // Geef alleen een veilig, nog bestaand focusdoel terug.
        return CanPickupObject() ? CurrentPickableFocusedItem : null;
    }
}
