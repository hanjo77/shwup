using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// A recorded lap: the bike model's pose about 10 times per second, plus the lap time.
    /// Playback blends between two samples (Lerp for the position, Slerp for the rotation), so 10 Hz looks smooth.
    /// Plain C# class without scene objects, so it can be tested in EditMode tests.
    ///
    /// Binary file layout (little endian, version 1):
    ///   "HRGH" magic, int32 version, string trackHash, string bikeId, float lapTime, int32 sampleCount,
    ///   then per sample: float time, 3 x float position, 4 x int16 rotation (x, y, z, w scaled by 32767).
    ///   = 24 bytes per sample, about 29 KB for a two-minute lap.
    /// </summary>
    public class GhostData
    {
        public const int FileVersion = 1;
        static readonly byte[] Magic = { (byte)'H', (byte)'R', (byte)'G', (byte)'H' };

        public struct Sample
        {
            public float time;
            public Vector3 position;
            public Quaternion rotation;
        }

        /// <summary><see cref="TrackJson.ComputeHash"/> of the track it was driven on. A changed track invalidates the ghost.</summary>
        public string trackHash = "";
        public string bikeId = "";
        /// <summary>Lap time in seconds.</summary>
        public float lapTime;
        public readonly List<Sample> samples = new List<Sample>();

        public float Duration => samples.Count > 0 ? samples[samples.Count - 1].time : 0f;

        public void Add(float time, Vector3 position, Quaternion rotation) =>
            samples.Add(new Sample { time = time, position = position, rotation = rotation });

        /// <summary>
        /// Pose at <paramref name="time"/> seconds after the lap start. Before the first / after the last sample
        /// the first / last pose is returned. False when there are no samples.
        /// </summary>
        public bool Evaluate(float time, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            int n = samples.Count;
            if (n == 0) return false;
            if (time <= samples[0].time) { position = samples[0].position; rotation = samples[0].rotation; return true; }
            if (time >= samples[n - 1].time) { position = samples[n - 1].position; rotation = samples[n - 1].rotation; return true; }

            // Binary search for the last sample at or before "time"
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (samples[mid].time <= time) lo = mid; else hi = mid;
            }
            Sample a = samples[lo], b = samples[hi];
            float span = b.time - a.time;
            float k = span > 1e-6f ? (time - a.time) / span : 0f;
            position = Vector3.Lerp(a.position, b.position, k);
            rotation = Quaternion.Slerp(a.rotation, b.rotation, k);
            return true;
        }

        // ---------------------------------------------------------------- Binary

        public byte[] ToBytes()
        {
            using (var stream = new MemoryStream(64 + samples.Count * 24))
            using (var w = new BinaryWriter(stream))
            {
                w.Write(Magic);
                w.Write(FileVersion);
                w.Write(trackHash ?? "");
                w.Write(bikeId ?? "");
                w.Write(lapTime);
                w.Write(samples.Count);
                foreach (Sample s in samples)
                {
                    w.Write(s.time);
                    w.Write(s.position.x); w.Write(s.position.y); w.Write(s.position.z);
                    Quaternion q = Normalize(s.rotation);
                    w.Write(Pack(q.x)); w.Write(Pack(q.y)); w.Write(Pack(q.z)); w.Write(Pack(q.w));
                }
                w.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>Reads a ghost file. Throws <see cref="FormatException"/> for files that aren't ghosts or are too new.</summary>
        public static GhostData FromBytes(byte[] bytes)
        {
            try
            {
                using (var r = new BinaryReader(new MemoryStream(bytes)))
                {
                    byte[] magic = r.ReadBytes(4);
                    if (magic.Length != Magic.Length) throw new FormatException("Not a ghost file");
                    for (int i = 0; i < Magic.Length; i++)
                        if (magic[i] != Magic[i]) throw new FormatException("Not a ghost file");
                    int version = r.ReadInt32();
                    if (version > FileVersion) throw new FormatException($"Ghost version {version} is newer than this game");

                    var ghost = new GhostData
                    {
                        trackHash = r.ReadString(),
                        bikeId = r.ReadString(),
                        lapTime = r.ReadSingle()
                    };
                    int count = r.ReadInt32();
                    if (count < 0 || count > 1_000_000) throw new FormatException("Broken ghost file");
                    for (int i = 0; i < count; i++)
                    {
                        float time = r.ReadSingle();
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        var q = new Quaternion(Unpack(r.ReadInt16()), Unpack(r.ReadInt16()), Unpack(r.ReadInt16()), Unpack(r.ReadInt16()));
                        ghost.Add(time, p, Normalize(q));
                    }
                    return ghost;
                }
            }
            catch (EndOfStreamException)
            {
                throw new FormatException("Ghost file is cut off");
            }
        }

        static short Pack(float v) => (short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * short.MaxValue);
        static float Unpack(short v) => v / (float)short.MaxValue;

        static Quaternion Normalize(Quaternion q)
        {
            float len = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return len > 1e-6f ? new Quaternion(q.x / len, q.y / len, q.z / len, q.w / len) : Quaternion.identity;
        }
    }
}
