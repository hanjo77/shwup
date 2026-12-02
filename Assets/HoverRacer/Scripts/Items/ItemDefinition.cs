using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>All extras a pickup pad can hand out. Only Turbo and Shield work so far; the others follow in later steps.</summary>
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
        [Tooltip("Colour of the name in the cockpit HUD")]
        public Color color = Color.cyan;
        [Tooltip("How long the effect lasts (s)")]
        [Min(0f)] public float duration = 3f;
        [Tooltip("Turbo: extra top speed and thrust (0.35 = +35 %)")]
        [Min(0f)] public float strength = 0.35f;
        [Tooltip("Energy gained when the extra is converted with B instead of used")]
        [Min(0f)] public float energyValue = 20f;
        [Tooltip("Chance weight for the leader (relative to the other extras)")]
        [Min(0f)] public float weightFirst = 1f;
        [Tooltip("Chance weight for the last bike. Positions in between are blended")]
        [Min(0f)] public float weightLast = 1f;

        /// <summary>StringTable key of the name, e.g. "item.turbo".</summary>
        public string NameKey => "item." + type.ToString().ToLowerInvariant();

        /// <summary>True for the extras that already have an effect.</summary>
        public bool IsImplemented => type == ItemType.Turbo || type == ItemType.Shield;

        /// <summary>Built-in extras used when the Content Catalog lists none (created in memory, not saved).</summary>
        public static List<ItemDefinition> CreateDefaults()
        {
            return new List<ItemDefinition>
            {
                Make(ItemType.Turbo, new Color(1f, 0.55f, 0.05f), 2.5f, 0.35f, 20f, 1f, 1.6f),
                Make(ItemType.Shield, new Color(0.2f, 0.75f, 1f), 6f, 0f, 25f, 1.4f, 0.7f),
            };
        }

        public static ItemDefinition Make(ItemType type, Color color, float duration, float strength, float energyValue,
                                          float weightFirst, float weightLast)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = type.ToString();
            item.type = type;
            item.color = color;
            item.duration = duration;
            item.strength = strength;
            item.energyValue = energyValue;
            item.weightFirst = weightFirst;
            item.weightLast = weightLast;
            return item;
        }
    }
}
