using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the online race's smoothing buffer and grid order (no network needed).</summary>
    public class OnlineTests
    {
        static BikeNetState At(float time, float x, float vx = 10f) => new BikeNetState
        {
            time = time,
            position = new Vector3(x, 0f, 0f),
            rotation = Quaternion.identity,
            velocity = new Vector3(vx, 0f, 0f),
            progress = x / 1000f,
        };

        [Test]
        public void Buffer_BlendsBetweenTwoStates()
        {
            var buffer = new SnapshotBuffer();
            // Owner clock 10.0 / 10.1, arriving 0.05 s later on our clock (100.05 / 100.15): offset 90.05
            buffer.Add(At(10.0f, 0f), 100.05f);
            buffer.Add(At(10.1f, 1f), 100.15f);
            // Show 0.1 s in the past at our 100.2 -> owner time 10.05, halfway
            Assert.That(buffer.Sample(100.2f, 0.1f, out BikeNetState s), Is.True);
            Assert.That(s.position.x, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(s.progress, Is.EqualTo(0.0005f).Within(1e-5f));
        }

        [Test]
        public void Buffer_ExtrapolatesShortlyThenWaits()
        {
            var buffer = new SnapshotBuffer();
            buffer.Add(At(10.0f, 0f), 100f);
            buffer.Add(At(10.1f, 1f), 100.1f);
            buffer.Sample(100.2f, 0f, out BikeNetState s); // 0.1 s after the last state: guess ahead at 10 m/s
            Assert.That(s.position.x, Is.EqualTo(2f).Within(0.01f));
            buffer.Sample(105f, 0f, out s); // updates stopped long ago: never further than the limit
            Assert.That(s.position.x, Is.EqualTo(1f + 10f * SnapshotBuffer.MaxExtrapolation).Within(0.01f));
        }

        [Test]
        public void Buffer_IgnoresOldAndRepeatedStates()
        {
            var buffer = new SnapshotBuffer();
            buffer.Add(At(10.0f, 0f), 100f);
            buffer.Add(At(10.1f, 1f), 100.1f);
            buffer.Add(At(10.1f, 5f), 100.12f); // same time again
            buffer.Add(At(10.05f, 9f), 100.13f); // late packet
            Assert.That(buffer.Count, Is.EqualTo(2));
            Assert.That(buffer.Latest.position.x, Is.EqualTo(1f));
        }

        [Test]
        public void Buffer_BeforeFirstState_ShowsTheFirst()
        {
            var buffer = new SnapshotBuffer();
            Assert.That(buffer.Sample(0f, 0.1f, out _), Is.False, "nothing arrived yet");
            buffer.Add(At(10.0f, 3f), 100f);
            Assert.That(buffer.Sample(100f, 0.15f, out BikeNetState s), Is.True);
            Assert.That(s.position.x, Is.EqualTo(3f));
        }

        [Test]
        public void Hermite_HitsBothEnds()
        {
            Vector3 a = new Vector3(1f, 2f, 3f), b = new Vector3(4f, 5f, 6f);
            Assert.That(SnapshotBuffer.Hermite(a, Vector3.one, b, Vector3.one, 0f), Is.EqualTo(a));
            Assert.That(Vector3.Distance(SnapshotBuffer.Hermite(a, Vector3.one, b, Vector3.one, 1f), b), Is.LessThan(1e-5f));
        }

        [Test]
        public void LastPlace_IsNeverBravo()
        {
            Assert.That(RaceResult.IsBravo(2, 2, bravoMaxPosition: 3), Is.False, "two racers: the loser gets Pfui");
            Assert.That(RaceResult.IsBravo(4, 4, bravoMaxPosition: 4), Is.False);
            Assert.That(RaceResult.IsBravo(1, 2), Is.True);
        }

        [Test]
        public void OnlineComments_HaveTheirOwnKeys()
        {
            Assert.That(RaceResult.CommentKey(1, 2, true, online: true), Is.EqualTo("result.online.win"));
            Assert.That(RaceResult.CommentKey(2, 2, false, online: true), Is.EqualTo("result.online.last"));
            Assert.That(RaceResult.CommentKey(2, 4, true, online: true), Is.EqualTo("result.online.good"));
            Assert.That(RaceResult.CommentKey(3, 4, false, online: true), Is.EqualTo("result.online.bad"));
        }

        [Test]
        public void GridSlot_IsTheSameOnEveryDevice()
        {
            var ids = new List<int> { 7, 2, 5 };
            Assert.That(OnlineGrid.SlotOf(2, ids), Is.EqualTo(0));
            Assert.That(OnlineGrid.SlotOf(5, ids), Is.EqualTo(1));
            Assert.That(OnlineGrid.SlotOf(7, ids), Is.EqualTo(2));
        }

        // ---- Lobby rules ----

        static PlayerRecord P(int id, int stamp = 0, int track = 0, int laps = 4) => new PlayerRecord
        {
            id = id, phase = OnlinePhase.Lobby, settingsStamp = stamp, trackIndex = track, laps = laps, goTime = -1f,
        };

        static PlayerRecord Ready(PlayerRecord r, int stamp)
        {
            r.ready = true;
            r.readyStamp = stamp;
            return r;
        }

        [Test]
        public void Settings_NewestChangeWins_ElseFirstPlayer()
        {
            var all = new List<PlayerRecord> { P(3, 0, 5), P(1, 0, 2), P(2, 0, 7) };
            Assert.That(OnlineLobbyRules.Current(all).trackIndex, Is.EqualTo(2), "nobody changed anything: the first player's choice");
            all[2] = P(2, 12500, 7, 6);
            OnlineLobbyRules.Settings s = OnlineLobbyRules.Current(all);
            Assert.That(s.trackIndex, Is.EqualTo(7));
            Assert.That(s.laps, Is.EqualTo(6));
            Assert.That(s.stamp, Is.EqualTo(12500));
        }

        [Test]
        public void Ready_IsGoneAfterAnyChange()
        {
            var all = new List<PlayerRecord> { Ready(P(1), 0), Ready(P(2), 0) };
            Assert.That(OnlineLobbyRules.AllReady(all, OnlineLobbyRules.Current(all).stamp, 2), Is.True);
            all[1] = Ready(P(2, 3000, 1), 0); // player 2 changes the track (their old READY was for stamp 0)
            float stamp = OnlineLobbyRules.Current(all).stamp;
            Assert.That(OnlineLobbyRules.IsReady(all[0], stamp), Is.False);
            Assert.That(OnlineLobbyRules.AllReady(all, stamp, 2), Is.False);
        }

        [Test]
        public void AllReady_NeedsTwoPlayersAndEverybodyBack()
        {
            var alone = new List<PlayerRecord> { Ready(P(1), 0) };
            Assert.That(OnlineLobbyRules.AllReady(alone, 0, 2), Is.False, "alone");
            PlayerRecord atResults = P(2);
            atResults.phase = OnlinePhase.Results;
            var all = new List<PlayerRecord> { Ready(P(1), 0), atResults };
            Assert.That(OnlineLobbyRules.AllReady(all, 0, 2), Is.False, "someone still looks at the results");
        }

        [Test]
        public void Round_StarterLoadingAndGo()
        {
            PlayerRecord a = P(4), b = P(2), c = P(9);
            a.round = b.round = 3;
            a.phase = b.phase = OnlinePhase.Loading;
            c.round = 2; // stayed in the lobby
            var all = new List<PlayerRecord> { a, b, c };
            Assert.That(OnlineLobbyRules.StarterOf(all, 3), Is.EqualTo(2));
            Assert.That(OnlineLobbyRules.AllLoaded(all, 3), Is.False);
            a.loadedRound = 3;
            b.loadedRound = 3;
            all = new List<PlayerRecord> { a, b, c };
            Assert.That(OnlineLobbyRules.AllLoaded(all, 3), Is.True, "the player in the lobby does not count");
            Assert.That(OnlineLobbyRules.GoTime(all, 3), Is.LessThan(0f));
            b.goRound = 3;
            b.goTime = 42f;
            all = new List<PlayerRecord> { a, b, c };
            Assert.That(OnlineLobbyRules.GoTime(all, 3), Is.EqualTo(42f));
        }

        [Test]
        public void NewHost_CountsOnFromTheNewestRound()
        {
            PlayerRecord a = P(1), b = P(2);
            a.round = 5;
            b.isHost = true;
            b.hostRound = 4;
            var all = new List<PlayerRecord> { a, b };
            Assert.That(OnlineLobbyRules.NewestRound(all), Is.EqualTo(5));
            Assert.That(OnlineLobbyRules.HostRound(all), Is.EqualTo(4));
        }

        [TestCase("  hanjo  ", "HANJO")]
        [TestCase("Jürg Müller", "JRG MLLER")]
        [TestCase("a  b", "A B")]
        [TestCase("ABCDEFGHIJKLMNOP", "ABCDEFGHIJKL")]
        [TestCase("!!!", "")]
        public void PlayerName_IsCleaned(string raw, string expected)
        {
            Assert.That(PlayerName.Clean(raw), Is.EqualTo(expected));
        }
    }
}
