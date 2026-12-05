using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Neon line icons of the extras for the HUD and the phone buttons. They are drawn white with a baked glow
    /// and tinted with <see cref="ItemDefinition.color"/> (Image.color), so one picture works for every colour.
    /// Files: Resources/ItemIcons/&lt;ItemType&gt;.png plus Slot, Ring, Energy and the HUD symbols Speed, Power, Time, Crown, Lap, Position, Gas and Brake (drawn by Tools/Icons/HudSymbols/draw_symbols.py, the first four by Hanjo). Sources (SVG) and the render script
    /// are in Tools/Icons/ItemIcons. An <see cref="ItemDefinition.icon"/> set in the inspector wins over the built-in one.
    /// </summary>
    public static class ItemIcons
    {
        public const string Folder = "ItemIcons/";

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>Hexagon frame of the held extra.</summary>
        public static Sprite Slot => Get("Slot");
        /// <summary>Circle for the timer of a running effect (use with Image.Type.Filled, Radial360).</summary>
        public static Sprite Ring => Get("Ring");
        /// <summary>Battery with a bolt: "convert the extra to energy".</summary>
        public static Sprite Energy => Get("Energy");

        // ---- Race HUD symbols (screen layout) ----
        /// <summary>Speedometer, next to the speed.</summary>
        public static Sprite Speed => Get("Speed");
        /// <summary>Lightning bolt, next to the bike's energy.</summary>
        public static Sprite Power => Get("Power");
        /// <summary>Clock, next to the lap times.</summary>
        public static Sprite Clock => Get("Time");
        /// <summary>Crown above the clock of the best lap.</summary>
        public static Sprite Crown => Get("Crown");
        /// <summary>Chequered flag, in front of the lap counter.</summary>
        public static Sprite Lap => Get("Lap");
        /// <summary>Podium, in front of the race position.</summary>
        public static Sprite Position => Get("Position");
        /// <summary>Arrow with speed lines: the phone's GAS button.</summary>
        public static Sprite Gas => Get("Gas");
        /// <summary>Brake warning lamp: the phone's BRAKE button.</summary>
        public static Sprite Brake => Get("Brake");

        /// <summary>Icon of the extra, or null if there is none.</summary>
        public static Sprite For(ItemDefinition item)
        {
            if (item == null) return null;
            return item.icon != null ? item.icon : For(item.type);
        }

        public static Sprite For(ItemType type) => Get(type.ToString());

        /// <summary>Sprite from Resources/ItemIcons by file name (cached). Works even if the PNG was imported as a plain texture.</summary>
        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>(Folder + name);
            if (sprite == null)
            {
                var texture = Resources.Load<Texture2D>(Folder + name);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }
            cache[name] = sprite;
            return sprite;
        }
    }
}
