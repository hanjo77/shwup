using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>Decoding of Bluetooth CSC packets and the cadence maths, without a real sensor.</summary>
    public class CadenceTests
    {
        [Test]
        public void ParsesCrankOnlyPacket()
        {
            // flags 0x02, crank revs 0x0102 = 258, event time 0x0400 = 1024 (1 s)
            Assert.IsTrue(CscParser.TryParseHex("0202010004", out CscMeasurement m));
            Assert.IsTrue(m.HasCrank);
            Assert.IsFalse(m.HasWheel);
            Assert.AreEqual(258, m.CrankRevolutions);
            Assert.AreEqual(1024, m.CrankEventTime);
        }

        [Test]
        public void ParsesWheelAndCrankPacket()
        {
            // flags 0x03, wheel revs 0x00000010 = 16, wheel time 0x0800, crank revs 5, crank time 0x0200
            const string packet = "03" + "10000000" + "0008" + "0500" + "0002";
            Assert.IsFalse(CscParser.TryParseHex(packet.Substring(0, packet.Length - 2), out _), "truncated packet must fail");
            Assert.IsTrue(CscParser.TryParseHex(packet, out CscMeasurement m));
            Assert.IsTrue(m.HasWheel);
            Assert.AreEqual(16u, m.WheelRevolutions);
            Assert.AreEqual(0x0800, m.WheelEventTime);
            Assert.IsTrue(m.HasCrank);
            Assert.AreEqual(5, m.CrankRevolutions);
            Assert.AreEqual(0x0200, m.CrankEventTime);
        }

        [Test]
        public void RejectsGarbage()
        {
            Assert.IsFalse(CscParser.TryParseHex("", out _));
            Assert.IsFalse(CscParser.TryParseHex("0", out _));
            Assert.IsFalse(CscParser.TryParseHex("zz", out _));
            Assert.IsFalse(CscParser.TryParseHex("00", out _), "no data flags");
            Assert.IsFalse(CscParser.TryParseHex("0201", out _), "too short for crank data");
        }

        [Test]
        public void OneRevolutionPerSecondIs60Rpm()
        {
            var c = new CadenceCalculator();
            c.Add(10, 0, 0f);
            c.Add(11, 1024, 1f);
            Assert.AreEqual(60f, c.Rpm, 0.01f);
        }

        [Test]
        public void HandlesCounterAndTimerWrapAround()
        {
            var c = new CadenceCalculator();
            c.Add(65535, 65000, 0f);
            c.Add(1, (ushort)((65000 + 1024) & 0xFFFF), 1f); // 2 revolutions in 1 s across both wraps
            Assert.AreEqual(120f, c.Rpm, 0.01f);
        }

        [Test]
        public void RepeatedPacketsKeepCadenceUntilTimeout()
        {
            var c = new CadenceCalculator { StopTimeout = 2.5f };
            c.Add(0, 0, 0f);
            c.Add(1, 768, 1f); // 80 rpm
            c.Add(1, 768, 2f); // sensor repeats the same values
            Assert.AreEqual(80f, c.Rpm, 0.01f);
            c.Add(1, 768, 4f); // > 2.5 s without a new revolution
            Assert.AreEqual(0f, c.Rpm);
        }

        [Test]
        public void FirstRevolutionAfterStopIsNotACadence()
        {
            var c = new CadenceCalculator { StopTimeout = 2.5f };
            c.Add(0, 0, 0f);
            c.Add(1, 1024, 1f);
            c.Tick(10f); // stopped
            Assert.AreEqual(0f, c.Rpm);
            c.Add(2, 20000, 11f); // first revolution after the pause: only re-sync
            Assert.AreEqual(0f, c.Rpm);
            c.Add(3, 20000 + 1024, 12f);
            Assert.AreEqual(60f, c.Rpm, 0.01f);
        }

        [Test]
        public void IgnoresImplausibleSpikes()
        {
            var c = new CadenceCalculator { MaxRpm = 250f };
            c.Add(0, 0, 0f);
            c.Add(1, 1024, 1f);
            c.Add(50, 1024 + 10, 1.1f); // 49 revolutions in 10 ms
            Assert.AreEqual(60f, c.Rpm, 0.01f);
        }

        [Test]
        public void ThrottleRampsBetweenThresholds()
        {
            Assert.AreEqual(0f, CadenceSettings.ToThrottle(5f, 10f, 75f, 1f));
            Assert.AreEqual(0f, CadenceSettings.ToThrottle(10f, 10f, 75f, 1f));
            Assert.AreEqual(0.5f, CadenceSettings.ToThrottle(42.5f, 10f, 75f, 1f), 0.001f);
            Assert.AreEqual(0.25f, CadenceSettings.ToThrottle(42.5f, 10f, 75f, 2f), 0.001f);
            Assert.AreEqual(1f, CadenceSettings.ToThrottle(75f, 10f, 75f, 2f));
            Assert.AreEqual(1f, CadenceSettings.ToThrottle(120f, 10f, 75f, 2f));
        }
    }
}
