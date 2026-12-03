using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Picks the background music of this scene (menu or track). Put it on any object in the scene;
    /// when the scene loads, the music fades over to this clip. Without it the <see cref="SoundProfile"/>
    /// decides (menu music on the title screen, race music on tracks).
    /// </summary>
    public class SceneMusic : MonoBehaviour
    {
        [Tooltip("Music for this scene (empty = the Sound Profile's menu or race music)")]
        public AudioClip music;
        [Tooltip("Volume of this track relative to the music volume in the options (to even out loud and quiet files)")]
        [Range(0f, 1f)] public float volume = 1f;
    }
}
