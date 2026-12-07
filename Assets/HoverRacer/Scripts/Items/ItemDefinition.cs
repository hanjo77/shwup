using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>All extras a pickup pad can hand out.</summary>
    public enum ItemType { Turbo, Shield, Autopilot, Missile, Shockwave }

    /// <summary>
    /// One extra (power-up) with all its tuning values. Create more via Assets > Create > HoverRacer > Item Definition
    /// and list them under "Items" in the Content Catalog. With an empty list the race uses
    /// <see cref="CreateDefaults"/>, so pads work without any setup.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Item Definition", fileName = "NewItem")]
    public class ItemDefinition : ScriptableObject
    {
        public ItemType type;
        [Tooltip("Colour of the pads that hold this extra and of its icon in the cockpit HUD")]
        public Color color = Color.cyan;
        [Tooltip("Icon in the cockpit HUD and on the phone button, drawn white (tinted with the colour above). " +
                 "Empty = built-in icon from Resources/ItemIcons")]
        public Sprite icon;
        [Tooltip("How long the effect lasts (s). Weapons: how long a hit bike has no thrust")]
        [Min(0f)] public float duration = 3f;
        [Tooltip("Turbo: extra top speed and thrust (0.35 = +35 %). Weapons: energy a hit costs")]
        [Min(0f)] public float strength = 0.35f;
        [Tooltip("Missile: lock-on range, how far ahead (along the track) a bike gets locked on (m). Shockwave: radius (m)")]
        [Min(0f)] public float range = 0f;
        [Tooltip("Missile only: true = it can only be fired while a bike is locked on (the button is dimmed otherwise). " +
                 "False = it can always be fired; without a lock it flies along the track and fizzles out")]
        public bool needsLock = false;
        [Tooltip("Energy gained when the extra is converted with B instead of used")]
        [Min(0f)] public float energyValue = 20f;
        [Tooltip("Chance (relative to the other extras) when a pad without a set extra is filled at random")]
        [Min(0f)] public float randomWeight = 1f;

        /// <summary>StringTable key of the name, e.g. "item.turbo".</summary>
        public string NameKey => "item." + type.ToString().ToLowerInvariant();

        /// <summary>True for the extras that already have an effect.</summary>
        public bool IsImplemented => IsImplementedType(type);

        /// <summary>The extras that already work; pads can only hold these.</summary>
        public static readonly ItemType[] ImplementedTypes =
            { ItemType.Turbo, ItemType.Shield, ItemType.Autopilot, ItemType.Missile, ItemType.Shockwave };

        public static bool IsImplementedType(ItemType t) => System.Array.IndexOf(ImplementedTypes, t) >= 0;

        /// <summary>Colour of the built-in extra (also used for the pad gizmos in the editor).</summary>
        public static Color DefaultColor(ItemType t) => t switch
        {
            ItemType.Turbo => new Color(1f, 0.55f, 0.05f),
            ItemType.Shield => new Color(0.2f, 0.75f, 1f),
            ItemType.Autopilot => new Color(0.2f, 1f, 0.35f),
            ItemType.Missile => new Color(1f, 0.1f, 0.2f),
            _ => new Color(1f, 0.15f, 0.9f),
        };

        /// <summary>Built-in extras used when the Content Catalog lists none (created in memory, not saved).</summary>
        public static List<ItemDefinition> CreateDefaults()
        {
            return new List<ItemDefinition>
            {
                Make(ItemType.Turbo, DefaultColor(ItemType.Turbo), 2.5f, 0.35f, 20f, 1f),
                Make(ItemType.Shield, DefaultColor(ItemType.Shield), 6f, 0f, 25f, 1f),
                Make(ItemType.Autopilot, DefaultColor(ItemType.Autopilot), 5f, 0f, 25f, 0.7f),
                Make(ItemType.Missile, DefaultColor(ItemType.Missile), 1.2f, 25f, 20f, 0.8f, 300f),
                Make(ItemType.Shockwave, DefaultColor(ItemType.Shockwave), 0.8f, 15f, 20f, 0.8f, 25f),
            };
        }

        public static ItemDefinition Make(ItemType type, Color color, float duration, float strength, float energyValue,
                                          float randomWeight, float range = 0f)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = type.ToString();
            item.type = type;
            item.color = color;
            item.duration = duration;
            item.strength = strength;
            item.energyValue = energyValue;
            item.randomWeight = randomWeight;
            item.range = range;
            return item;
        }
    }
}
