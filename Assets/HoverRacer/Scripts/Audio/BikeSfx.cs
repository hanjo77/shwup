using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Sound effects of one bike, from the events of its energy and extra slot. For now every effect uses the
    /// same "jingle" clip, told apart by pitch and volume (low and loud = crash, high = shield, ...).
    /// When separate sounds exist, only the clip names here need to change.
    /// The player's sounds play in 2D, other bikes' in 3D at their position.
    /// Added to every bike by the <see cref="RaceManager"/>.
    /// </summary>
    [RequireComponent(typeof(HoverbikeController))]
    public class BikeSfx : MonoBehaviour
    {
        [Tooltip("Opponents' effects relative to your own")]
        [Range(0f, 1f)] public float opponentVolume = 0.6f;
        [Tooltip("Damage that plays the crash at full volume")]
        public float loudCrashDamage = 25f;

        [Header("Pitch per event (1 = original)")]
        public float pickupPitch = 1.25f;
        public float convertPitch = 1.5f;
        public float crashPitch = 0.55f;
        public float shieldBlockPitch = 1.8f;
        public float failurePitch = 0.4f;
        public float turboPitch = 1.0f;
        public float shieldPitch = 1.2f;
        public float autopilotPitch = 1.1f;
        public float missilePitch = 0.85f;
        public float shockwavePitch = 0.6f;

        HoverbikeController bike;
        BikeEnergy energy;
        ItemHolder items;
        bool isPlayer;

        void Start()
        {
            bike = GetComponent<HoverbikeController>();
            isPlayer = bike.input is BikeInput;
            energy = bike.Energy;
            items = bike.Items;
            if (energy != null)
            {
                energy.Damaged += OnDamaged;
                energy.Blocked += OnBlocked;
                energy.FailureStarted += OnFailure;
            }
            if (items != null)
            {
                items.Picked += OnPicked;
                items.Used += OnUsed;
                items.Converted += OnConverted;
            }
        }

        void OnDestroy()
        {
            if (energy != null)
            {
                energy.Damaged -= OnDamaged;
                energy.Blocked -= OnBlocked;
                energy.FailureStarted -= OnFailure;
            }
            if (items != null)
            {
                items.Picked -= OnPicked;
                items.Used -= OnUsed;
                items.Converted -= OnConverted;
            }
        }

        void OnDamaged(float amount, Vector3 point) =>
            Play(Mathf.Lerp(0.4f, 1f, amount / Mathf.Max(1f, loudCrashDamage)), crashPitch * Random.Range(0.95f, 1.05f), point);
        void OnBlocked(float amount, Vector3 point) => Play(0.7f, shieldBlockPitch, point);
        void OnFailure() => Play(1f, failurePitch, transform.position);
        void OnPicked(ItemDefinition item) => Play(0.7f, pickupPitch, transform.position);
        void OnConverted(ItemDefinition item, float gained) => Play(0.7f, convertPitch, transform.position);

        void OnUsed(ItemDefinition item)
        {
            float p = item.type switch
            {
                ItemType.Turbo => turboPitch,
                ItemType.Shield => shieldPitch,
                ItemType.Autopilot => autopilotPitch,
                ItemType.Missile => missilePitch,
                _ => shockwavePitch,
            };
            Play(0.9f, p, transform.position);
        }

        void Play(float volume, float pitch, Vector3 position)
        {
            if (isPlayer) GameAudio.PlayEffect(GameAudio.Jingle, volume, pitch);
            else GameAudio.PlayEffect(GameAudio.Jingle, volume * opponentVolume, pitch, position);
        }
    }
}
