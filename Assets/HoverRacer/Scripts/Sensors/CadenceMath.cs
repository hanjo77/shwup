using System;

namespace HoverRacer
{
    /// <summary>One decoded "CSC Measurement" (Bluetooth characteristic 0x2A5B).</summary>
    public struct CscMeasurement
    {
        public bool HasWheel;
        /// <summary>Cumulative wheel revolutions (uint32, wraps around).</summary>
        public uint WheelRevolutions;
        /// <summary>Time of the last wheel event in 1/1024 s (uint16, wraps every 64 s).</summary>
        public ushort WheelEventTime;

        public bool HasCrank;
        /// <summary>Cumulative crank revolutions (uint16, wraps around).</summary>
        public ushort CrankRevolutions;
        /// <summary>Time of the last crank event in 1/1024 s (uint16, wraps every 64 s).</summary>
        public ushort CrankEventTime;
    }

    /// <summary>
    /// Decodes the standard Bluetooth "Cycling Speed and Cadence" measurement.
    /// The sensor does not send the cadence itself, only a revolution counter and the time of the
    /// last revolution. Cadence = revolutions between two packets / time between them.
    /// Layout (little endian): flags (1 byte: bit 0 = wheel data, bit 1 = crank data),
    /// [wheel revs uint32, wheel time uint16], [crank revs uint16, crank time uint16].
    /// </summary>
    public static class CscParser
    {
        public static bool TryParse(byte[] data, out CscMeasurement m)
        {
            m = default;
            if (data == null || data.Length < 1) return false;
            byte flags = data[0];
            int i = 1;
            if ((flags & 0x01) != 0)
            {
                if (data.Length < i + 6) return false;
                m.HasWheel = true;
                m.WheelRevolutions = (uint)(data[i] | data[i + 1] << 8 | data[i + 2] << 16 | data[i + 3] << 24);
                m.WheelEventTime = (ushort)(data[i + 4] | data[i + 5] << 8);
                i += 6;
            }
            if ((flags & 0x02) != 0)
            {
                if (data.Length < i + 4) return false;
                m.HasCrank = true;
                m.CrankRevolutions = (ushort)(data[i] | data[i + 1] << 8);
                m.CrankEventTime = (ushort)(data[i + 2] | data[i + 3] << 8);
            }
            return m.HasWheel || m.HasCrank;
        }

        /// <summary>Hex string as sent by the Android plugin ("0203001a2b") to bytes.</summary>
        public static bool TryParseHex(string hex, out CscMeasurement m)
        {
            m = default;
            if (string.IsNullOrEmpty(hex) || hex.Length % 2 != 0) return false;
            var bytes = new byte[hex.Length / 2];
            for (int b = 0; b < bytes.Length; b++)
            {
                int hi = HexDigit(hex[b * 2]), lo = HexDigit(hex[b * 2 + 1]);
                if (hi < 0 || lo < 0) return false;
                bytes[b] = (byte)(hi << 4 | lo);
            }
            return TryParse(bytes, out m);
        }

        static int HexDigit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }
    }

    /// <summary>
    /// Turns a stream of (revolution counter, event time) pairs into revolutions per minute.
    /// Handles counter wrap-around, repeated packets (sensors re-send the last values about once
    /// per second even when nothing happened) and stopping (no new revolution for a while = 0 rpm).
    /// Pure C#, so it can be tested without a sensor.
    /// </summary>
    public class CadenceCalculator
    {
        /// <summary>No new revolution for this long (s) = standing still.</summary>
        public float StopTimeout = 2.5f;
        /// <summary>Readings above this are treated as glitches and ignored.</summary>
        public float MaxRpm = 250f;

        public float Rpm { get; private set; }

        readonly ulong counterMask;
        bool hasLast;
        bool resync;
        ulong lastRevs;
        ushort lastTime;
        float lastEventAt;

        /// <param name="counterBits">16 for crank counters, 32 for wheel counters.</param>
        public CadenceCalculator(int counterBits = 16)
        {
            counterMask = counterBits >= 64 ? ulong.MaxValue : (1UL << counterBits) - 1;
        }

        public void Reset()
        {
            hasLast = false;
            resync = false;
            Rpm = 0f;
        }

        /// <param name="revolutions">Cumulative counter from the sensor.</param>
        /// <param name="eventTime">Time of the last revolution, 1/1024 s.</param>
        /// <param name="now">Local time in seconds (e.g. Time.unscaledTime).</param>
        public void Add(ulong revolutions, ushort eventTime, float now)
        {
            if (!hasLast)
            {
                Remember(revolutions, eventTime, now);
                return;
            }

            ulong dRevs = (revolutions - lastRevs) & counterMask;
            int dTicks = (eventTime - lastTime) & 0xFFFF;

            if (dRevs == 0 || dTicks == 0)
            {
                // Same values as before: nothing new happened
                Tick(now);
                return;
            }

            if (resync)
            {
                // First revolution after a stop: the gap since the last one is a pause, not a cadence
                resync = false;
                Remember(revolutions, eventTime, now);
                return;
            }

            float rpm = dRevs * 60f * 1024f / dTicks;
            if (rpm <= MaxRpm) Rpm = rpm;
            Remember(revolutions, eventTime, now);
        }

        /// <summary>Call regularly (also without new packets), so the cadence drops to 0 when the rider stops.</summary>
        public void Tick(float now)
        {
            if (hasLast && !resync && now - lastEventAt > StopTimeout)
            {
                Rpm = 0f;
                resync = true;
            }
        }

        void Remember(ulong revolutions, ushort eventTime, float now)
        {
            lastRevs = revolutions;
            lastTime = eventTime;
            lastEventAt = now;
            hasLast = true;
        }
    }
}
