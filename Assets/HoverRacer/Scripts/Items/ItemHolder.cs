using UnityEngine;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// The extra slot of a bike (player and AI). A pickup pad puts one extra in; after a short moment
    /// (so a button pressed just before the pad doesn't fire it) it can be used (A) or converted into energy (B). Also runs the active effects:
    /// Turbo raises top speed and thrust, the Shield blocks collision damage, the Autopilot drives the
    /// player's bike for a few seconds (<see cref="AutopilotDriver"/>).
    /// Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class ItemHolder : MonoBehaviour
    {
        [Tooltip("Seconds after a pickup before the extra can be used")]
        public float rouletteDuration = 0.3f;
        [Tooltip("Bubble shown around the bike while the shield is on (null = no bubble)")]
        public Material shieldMaterial;
        [Tooltip("Body of the missile (an unlit material, tinted in the extra's colour; null = made at runtime)")]
        public Material effectMaterial;
        [Tooltip("Shockwave: sideways shove for hit AI bikes (m/s). The player's bike is never shoved")]
        public float shockwaveShove = 6f;
        [Tooltip("Size of the shield bubble (m)")]
        public Vector3 shieldSize = new Vector3(2.6f, 2.2f, 4.2f);

        public ItemDefinition Held { get; private set; }
        /// <summary>Time left until the held extra can be used.</summary>
        public float RouletteTimeLeft { get; private set; }
        public bool CanUse => Held != null && RouletteTimeLeft <= 0f && !IsPowerless && !(Held.needsLock && Held.type == ItemType.Missile && LockTarget == null);

        /// <summary>
        /// While a missile is held: the bike it would fly at right now (closest racer ahead within the missile's
        /// lock-on range, measured along the track), else null. The HUD shows a lock ring while it is set.
        /// </summary>
        public HoverbikeController LockTarget { get; private set; }

        public float TurboTimeLeft { get; private set; }
        public float ShieldTimeLeft { get; private set; }
        public bool ShieldActive => ShieldTimeLeft > 0f;
        public ItemDefinition ActiveTurbo { get; private set; }
        public ItemDefinition ActiveShield { get; private set; }
        public ItemDefinition ActiveAutopilot { get; private set; }
        /// <summary>Seconds the autopilot still drives (0 = off).</summary>
        // The honour-lap autopilot is not an extra: no timer badge, no beeps
        public float AutopilotTimeLeft => autopilot != null && autopilot.Engaged && !autopilot.UntilStopped ? autopilot.TimeLeft : 0f;

        public event System.Action<ItemDefinition> Picked;
        public event System.Action<ItemDefinition> Used;
        public event System.Action<ItemDefinition, float> Converted;

        HoverbikeController bike;
        BikeInput playerInput; // null for AI bikes
        Transform shieldBubble;
        AutopilotDriver autopilot;

        bool IsPowerless => (bike.input != null && (bike.input.Coasting || bike.input.RaceOver)) || (bike.Energy != null && bike.Energy.IsFailed);

        void Awake()
        {
            bike = GetComponent<HoverbikeController>();
            bike.Items = this;
        }

        void Start()
        {
            playerInput = bike.input as BikeInput;
            if (shieldMaterial != null) BuildShieldBubble();
        }

        /// <summary>Puts an extra into the empty slot. False when the slot is already taken.</summary>
        public bool TryGive(ItemDefinition item)
        {
            if (item == null || Held != null) return false;
            Held = item;
            RouletteTimeLeft = rouletteDuration;
            if (playerInput != null) Pulse(0.3f, 0.08f);
            Picked?.Invoke(item);
            return true;
        }

        /// <summary>Starts the held extra's effect (A). False when there is nothing ready.</summary>
        public bool Use()
        {
            if (!CanUse) return false;
            ItemDefinition item = Held;
            Held = null;
            switch (item.type)
            {
                case ItemType.Turbo:
                    ActiveTurbo = item;
                    TurboTimeLeft = item.duration;
                    break;
                case ItemType.Shield:
                    ActiveShield = item;
                    ShieldTimeLeft = item.duration;
                    break;
                case ItemType.Autopilot:
                    // AI bikes drive themselves anyway, so for them the extra does nothing (they convert it instead)
                    if (playerInput != null)
                    {
                        if (autopilot == null && !TryGetComponent(out autopilot)) autopilot = gameObject.AddComponent<AutopilotDriver>();
                        if (autopilot.Engage(item.duration)) ActiveAutopilot = item;
                    }
                    break;
                case ItemType.Missile:
                    FireMissile(item);
                    break;
                case ItemType.Shockwave:
                    ShockwaveFx.Fire(bike, item, Race, shieldMaterial, shockwaveShove);
                    break;
                default:
                    Debug.LogWarning($"Extra '{item.type}' has no effect yet.", this);
                    break;
            }
            if (playerInput != null) Pulse(0.5f, 0.12f);
            Used?.Invoke(item);
            return true;
        }

        /// <summary>Turns the held extra into energy (B). False when nothing is ready or the energy is already full.</summary>
        public bool Convert()
        {
            if (!CanUse || bike.Energy == null || bike.Energy.Energy >= bike.Energy.MaxEnergy) return false;
            ItemDefinition item = Held;
            float gained = bike.Energy.Restore(item.energyValue);
            Held = null;
            if (playerInput != null) Pulse(0.3f, 0.15f);
            Converted?.Invoke(item, gained);
            return true;
        }

        RaceManager race;
        RaceManager Race => race != null ? race : (race = FindFirstObjectByType<RaceManager>());
        Material missileBody;

        void FireMissile(ItemDefinition item)
        {
            RaceManager r = Race;
            if (r == null || r.track == null) return;
            if (missileBody == null)
            {
                Material template = effectMaterial;
                if (template == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                    template = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                }
                missileBody = new Material(template);
                missileBody.SetColor("_BaseColor", item.color);
            }
            // Without a lock it still flies: along the track, until its lifetime runs out
            HoverbikeController target = r.FindTargetAhead(bike, item.range);
            LockTarget = null;
            SeekerMissile.Launch(bike, target, r.track, item, missileBody, shieldMaterial);
        }

        /// <summary>Ends the shield at once (a weapon hit uses it up).</summary>
        public void BreakShield() => ShieldTimeLeft = 0f;

        float lockTimer;

        /// <summary>Looks for a lock-on target 10x per second while a missile is held.</summary>
        void UpdateLock()
        {
            if (Held == null || Held.type != ItemType.Missile || RouletteTimeLeft > 0f || IsPowerless)
            {
                LockTarget = null;
                return;
            }
            lockTimer -= Time.deltaTime;
            if (lockTimer > 0f) return;
            lockTimer = 0.1f;
            RaceManager r = Race;
            HoverbikeController found = r != null ? r.FindTargetAhead(bike, Held.range) : null;
            if (found != null && found != LockTarget && playerInput != null)
                Pulse(0.2f, 0.05f); // a short tick in the hand: "locked on"
            LockTarget = found;
        }

        void Update()
        {
            UpdateLock();
            if (playerInput != null)
            {
                if (playerInput.ConsumeUseItemRequest()) Use();
                if (playerInput.ConsumeConvertItemRequest()) Convert();
            }

            if (shieldBubble != null)
            {
                bool on = ShieldActive;
                if (shieldBubble.gameObject.activeSelf != on) shieldBubble.gameObject.SetActive(on);
                if (on)
                {
                    // Gentle "breathing", and a flicker in the last second so the end doesn't come as a surprise
                    float s = 1f + 0.04f * Mathf.Sin(Time.time * 5f);
                    shieldBubble.localScale = shieldSize * s;
                    if (ShieldTimeLeft < 1f) shieldBubble.gameObject.SetActive(Mathf.Repeat(Time.time * 8f, 1f) < 0.6f);
                }
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (RouletteTimeLeft > 0f) RouletteTimeLeft = Mathf.Max(0f, RouletteTimeLeft - dt);
            if (TurboTimeLeft > 0f) TurboTimeLeft = Mathf.Max(0f, TurboTimeLeft - dt);
            if (ShieldTimeLeft > 0f) ShieldTimeLeft = Mathf.Max(0f, ShieldTimeLeft - dt);
            bike.BoostFactor = TurboTimeLeft > 0f && ActiveTurbo != null ? ActiveTurbo.strength : 0f;
        }

        void OnDisable()
        {
            if (bike != null) bike.BoostFactor = 0f;
        }

        void BuildShieldBubble()
        {
            // A stretched sphere around the bike. Seen from inside its faces are culled, so it never blocks the
            // rider's own view - the player sees the shield in the HUD, the others see the bubble.
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Shield Bubble";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            go.transform.localScale = shieldSize;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = shieldMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            shieldBubble = go.transform;
        }

        static void Pulse(float amplitude, float duration)
        {
            InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (right.isValid) right.SendHapticImpulse(0, amplitude, duration);
        }
    }
}
