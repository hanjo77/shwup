using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer
{
    /// <summary>
    /// A whole track as plain data: spline knots + one <see cref="TrackSection"/> per knot, pickup pad rows,
    /// start position and laps. Saved as JSON (see <see cref="TrackJson"/>), so tracks can be exported,
    /// re-imported and later built at runtime (track editor, sharing).
    /// Field names are part of the file format - rename only together with a new <see cref="TrackJson.Version"/>.
    /// </summary>
    [Serializable]
    public class TrackData
    {
        public string format = TrackJson.FormatName;
        public int version = TrackJson.Version;
        public string id;
        public string name;
        [Tooltip("0 = use the laps from the options menu")]
        public int laps;
        public bool closed = true;
        [Tooltip("Grid position along the spline (0..1). Laps are counted where the spline starts (t = 0)")]
        public float startT;

        [Header("Transform of the track object")]
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public float scale = 1f;

        [Header("Mesh settings")]
        public float segmentLength = 2f;
        public int crossSegments = 24;
        public float uvLength = 8f;

        public List<TrackKnotData> knots = new List<TrackKnotData>();
        public List<PadRowData> pads = new List<PadRowData>();
    }

    /// <summary>One Bezier knot of the track spline (local space of the track object) plus its road settings.</summary>
    [Serializable]
    public class TrackKnotData
    {
        public Vector3 position;
        public Vector3 tangentIn;
        public Vector3 tangentOut;
        public Quaternion rotation = Quaternion.identity;
        [Tooltip("Unity.Splines TangentMode: 0 AutoSmooth, 1 Linear, 2 Mirrored, 3 Continuous, 4 Broken")]
        public int tangentMode;
        public float tension = 0.5f;

        public float width = 14f;
        public float bank;
        public float arc;
        public float wallHeight = 1.2f;
        public bool gap;
    }

    /// <summary>One row of pickup pads; extras by name (e.g. "Turbo") so the file stays readable.</summary>
    [Serializable]
    public class PadRowData
    {
        public float t;
        public int count = 3;
        public float lateral;
        public List<string> items = new List<string>();
    }

    /// <summary>Converts tracks between the scene components and <see cref="TrackData"/> / JSON text.</summary>
    public static class TrackJson
    {
        public const string FormatName = "hoverracer.track";
        public const int Version = 1;
        /// <summary>File extension of exported tracks (Unity imports *.json as TextAsset).</summary>
        public const string Extension = ".track.json";

        // ---------------------------------------------------------------- Scene -> data

        /// <summary>Reads a track from the scene. <paramref name="pads"/> may be null.</summary>
        public static TrackData Capture(TrackGenerator track, PickupPadTrack pads, float startT, string id, string name, int laps)
        {
            var data = new TrackData { id = id, name = name, laps = laps, startT = startT };
            Transform tr = track.transform;
            data.position = tr.position;
            data.rotation = tr.rotation;
            data.scale = tr.lossyScale.x;
            data.segmentLength = track.segmentLength;
            data.crossSegments = track.crossSegments;
            data.uvLength = track.uvLength;

            Spline spline = track.Spline;
            if (spline != null)
            {
                track.SyncSections();
                data.closed = spline.Closed;
                for (int i = 0; i < spline.Count; i++)
                {
                    BezierKnot k = spline[i];
                    TrackSection s = track.sections[i];
                    data.knots.Add(new TrackKnotData
                    {
                        position = k.Position,
                        tangentIn = k.TangentIn,
                        tangentOut = k.TangentOut,
                        rotation = k.Rotation,
                        tangentMode = (int)spline.GetTangentMode(i),
                        tension = spline.GetAutoSmoothTension(i),
                        width = s.width,
                        bank = s.bank,
                        arc = s.arc,
                        wallHeight = s.wallHeight,
                        gap = s.gap
                    });
                }
            }

            if (pads != null)
                foreach (PadRow row in pads.rows)
                {
                    var r = new PadRowData { t = row.t, count = row.count, lateral = row.lateral };
                    foreach (ItemType item in row.items) r.items.Add(item.ToString());
                    data.pads.Add(r);
                }
            return data;
        }

        // ---------------------------------------------------------------- Data -> scene

        /// <summary>
        /// Builds the track from data: transform, spline knots, sections and mesh settings.
        /// Pads and the race start are applied when the components are given (may be null).
        /// </summary>
        public static void Apply(TrackData data, TrackGenerator track, PickupPadTrack pads, RaceManager race)
        {
            Transform tr = track.transform;
            tr.SetPositionAndRotation(data.position, data.rotation);
            tr.localScale = Vector3.one * (data.scale > 0f ? data.scale : 1f);
            track.segmentLength = data.segmentLength;
            track.crossSegments = data.crossSegments;
            track.uvLength = data.uvLength;

            Spline spline = track.Spline;
            spline.Clear();
            // Broken first = the stored tangents are kept exactly; the real mode is set afterwards
            foreach (TrackKnotData k in data.knots)
                spline.Add(new BezierKnot((float3)k.position, (float3)k.tangentIn, (float3)k.tangentOut, (quaternion)k.rotation), TangentMode.Broken);
            spline.Closed = data.closed;
            for (int i = 0; i < data.knots.Count; i++)
            {
                spline.SetAutoSmoothTension(i, data.knots[i].tension);
                spline.SetTangentMode(i, (TangentMode)data.knots[i].tangentMode);
            }

            track.sections.Clear();
            foreach (TrackKnotData k in data.knots)
                track.sections.Add(new TrackSection { width = k.width, bank = k.bank, arc = k.arc, wallHeight = k.wallHeight, gap = k.gap });

            if (pads != null)
            {
                pads.rows.Clear();
                foreach (PadRowData r in data.pads)
                {
                    var row = new PadRow { t = r.t, count = r.count, lateral = r.lateral };
                    foreach (string name in r.items)
                        if (Enum.TryParse(name, out ItemType type)) row.items.Add(type);
                    pads.rows.Add(row);
                }
            }

            if (race != null) race.startT = data.startT;
            track.Rebuild();
        }

        // ---------------------------------------------------------------- Text

        public static string ToJson(TrackData data) => JsonUtility.ToJson(data, true);

        /// <summary>Parses a track file. Throws <see cref="FormatException"/> when it is not a Hover Racer track.</summary>
        public static TrackData FromJson(string json)
        {
            TrackData data = JsonUtility.FromJson<TrackData>(json);
            if (data == null || data.format != FormatName)
                throw new FormatException("Not a Hover Racer track file");
            if (data.version > Version)
                throw new FormatException($"Track file version {data.version} is newer than this game ({Version})");
            return data;
        }

        // ---------------------------------------------------------------- Hash

        /// <summary>
        /// Fingerprint of the driving surface (knots, sections, pads, closed, transform) as 64 hex characters.
        /// Name, id and laps are left out, so renaming a track keeps its best-lap ghost; moving a knot does not.
        /// Values are rounded to millimetres, so tiny float noise from saving and loading doesn't change it.
        /// </summary>
        public static string ComputeHash(TrackData data)
        {
            var sb = new StringBuilder(4096);
            sb.Append(data.closed ? 'C' : 'O').Append('|');
            Append(sb, data.position); Append(sb, data.rotation); Append(sb, data.scale);
            foreach (TrackKnotData k in data.knots)
            {
                sb.Append("K|");
                Append(sb, k.position); Append(sb, k.tangentIn); Append(sb, k.tangentOut); Append(sb, k.rotation);
                Append(sb, k.width); Append(sb, k.bank); Append(sb, k.arc); Append(sb, k.wallHeight);
                if (k.gap) sb.Append("G;"); // only when set, so tracks without gaps keep their old hash (and ghosts)
            }
            foreach (PadRowData r in data.pads)
            {
                sb.Append("P|");
                Append(sb, r.t); Append(sb, r.count); Append(sb, r.lateral);
                foreach (string item in r.items) sb.Append(item).Append(',');
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder(64);
                foreach (byte b in hash) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        static void Append(StringBuilder sb, float v)
        {
            float rounded = Mathf.Round(v * 1000f) / 1000f;
            if (rounded == 0f) rounded = 0f; // no "-0"
            sb.Append(rounded.ToString("F3", CultureInfo.InvariantCulture)).Append(';');
        }

        static void Append(StringBuilder sb, Vector3 v) { Append(sb, v.x); Append(sb, v.y); Append(sb, v.z); }

        static void Append(StringBuilder sb, Quaternion q)
        {
            // q and -q are the same rotation: make w positive so both give the same hash
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            Append(sb, q.x); Append(sb, q.y); Append(sb, q.z); Append(sb, q.w);
        }
    }
}
