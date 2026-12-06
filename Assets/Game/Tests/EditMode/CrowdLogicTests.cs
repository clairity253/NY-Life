using NUnit.Framework;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class CrowdLogicTests
    {
        [Test]
        public void GroupTurns_PassTheTalkRound_NeverToTheSamePersonTwice()
        {
            var turns = new GroupTurns(3, 7);
            int last = turns.Speaker, changes = 0;
            float since = 0f;
            for (int i = 0; i < 6000; i++)
            {
                since += 0.01f;
                if (!turns.Advance(0.01f)) continue;
                Assert.AreNotEqual(last, turns.Speaker);
                Assert.That(turns.Speaker, Is.InRange(0, 2));
                Assert.LessOrEqual(since, GroupTurns.MaxTurn + 0.02f);
                last = turns.Speaker;
                since = 0f;
                changes++;
            }
            Assert.Greater(changes, 6);
        }

        [Test]
        public void GroupTurns_AreRepeatable_AndALoneMemberJustListens()
        {
            var a = new GroupTurns(4, 11);
            var b = new GroupTurns(4, 11);
            for (int i = 0; i < 1000; i++) { a.Advance(0.05f); b.Advance(0.05f); Assert.AreEqual(a.Speaker, b.Speaker); }
            var one = new GroupTurns(1, 3);
            Assert.IsFalse(one.Advance(100f));
        }

        static readonly Vector2[] Square = { new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 4), new Vector2(0, 4) };

        [Test]
        public void LoopWalk_GoesRoundTheLoop_AndPausesWhereTold()
        {
            var walk = new LoopWalk(Square, new[] { 0f, 2f, 0f, 0f }, 1.2f);
            float paused = 0f;
            bool reachedFar = false;
            for (int i = 0; i < 3000; i++)
            {
                walk.Step(0.01f, false);
                if (!walk.Moving) paused += 0.01f;
                if (Vector2.Distance(walk.Position, Square[2]) < 0.05f) reachedFar = true;
                Assert.That(walk.Position.x, Is.InRange(-0.01f, 4.01f));
                Assert.That(walk.Position.y, Is.InRange(-0.01f, 4.01f));
            }
            Assert.IsTrue(reachedFar);
            Assert.GreaterOrEqual(paused, 2f, "waits at the second corner");
        }

        [Test]
        public void LoopWalk_StopsForThePlayerInFront_NotBesideOrBehind()
        {
            var walk = new LoopWalk(Square, new[] { 0f, 0f, 0f, 0f }, 1.2f);
            walk.Step(0.5f, false);
            var at = walk.Position;
            Assert.IsTrue(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(0.6f, 0f)));
            Assert.IsFalse(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(-0.6f, 0f)), "behind");
            Assert.IsFalse(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(0.4f, 1f)), "beside");
            walk.Step(1f, true);
            Assert.AreEqual(at, walk.Position);
            Assert.IsFalse(walk.Moving);
        }

        [Test]
        public void LoopWalk_TreatsMissingPausesAsNone()
        {
            var walk = new LoopWalk(Square, new[] { 0f, 1f }, 1.2f);
            float paused = 0f;
            for (int i = 0; i < 1200; i++)
            {
                walk.Step(0.01f, false);
                if (!walk.Moving) paused += 0.01f;
            }
            Assert.GreaterOrEqual(paused, 1f, "still waits where told");
            Assert.Less(paused, 2f, "no wait at corners without a pause");
        }

        [Test]
        public void HeadTurn_LooksAtNearbyPeople_WithinItsNeck()
        {
            Assert.AreEqual(Vector2.zero, HeadTurn.Angles(new Vector3(0f, 0f, 3f)), "too far");
            Assert.AreEqual(Vector2.zero, HeadTurn.Angles(new Vector3(0f, 0f, -1.5f)), "behind");
            var right = HeadTurn.Angles(new Vector3(1f, 0f, 1f));
            Assert.AreEqual(45f, right.y, 0.5f);
            var side = HeadTurn.Angles(new Vector3(1.5f, 0f, 0.1f));
            Assert.AreEqual(HeadTurn.MaxYaw, side.y, 0.01f);
            Assert.Less(HeadTurn.Angles(new Vector3(0f, 0.6f, 1f)).x, 0f, "looks up at someone taller");
        }
    }
}
