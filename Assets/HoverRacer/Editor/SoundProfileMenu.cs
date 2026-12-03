using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// HoverRacer > Sound Profile: opens the game's Sound Profile (Resources/SoundProfile), or creates one
    /// with the sound files of the same name from the Resources folders already filled in.
    /// </summary>
    public static class SoundProfileMenu
    {
        const string NewPath = "Assets/HoverRacer/Resources/SoundProfile.asset";

        [MenuItem("HoverRacer/Sound Profile")]
        static void Open()
        {
            SoundProfile profile = Resources.Load<SoundProfile>(SoundProfile.ResourcePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<SoundProfile>();
                profile.menuMusic = Resources.Load<AudioClip>(GameAudio.Music);
                profile.raceMusic = Resources.Load<AudioClip>(GameAudio.RaceMusic);
                profile.engine = Resources.Load<AudioClip>(GameAudio.Engine);
                profile.jingle = Resources.Load<AudioClip>(GameAudio.Jingle);
                profile.beep = Resources.Load<AudioClip>(GameAudio.Beep);
                profile.rocket = Resources.Load<AudioClip>(GameAudio.Rocket);
                profile.boom = Resources.Load<AudioClip>(GameAudio.Boom);
                profile.scratch = Resources.Load<AudioClip>(GameAudio.Scratch);
                Directory.CreateDirectory(Path.GetDirectoryName(NewPath));
                AssetDatabase.CreateAsset(profile, NewPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[HoverRacer] Created {NewPath}");
            }
            Selection.activeObject = profile;
            EditorGUIUtility.PingObject(profile);
        }
    }
}
