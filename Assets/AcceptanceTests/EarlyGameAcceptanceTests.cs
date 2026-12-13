using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Deadline4Sec.AcceptanceTests
{
    // Early Game Difficulty Rework (2026-12-13): the speed climbs more gently
    // through the beginner phase and joins the usual line at its end (same start,
    // same top); the optional timer grace is off unless turned on.
    public sealed class EarlyGameAcceptanceTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private static Type T(string name) => Type.GetType("Deadline4Sec." + name + ", Assembly-CSharp");

        [Test]
        public void TheSpeedClimbsGentlyThenJoinsTheUsualLine()
        {
            GameObject host = new GameObject("Run");
            try
            {
                Component run = host.AddComponent(T("RunManager"));
                Type type = run.GetType();
                float baseSpeed = (float)type.GetField("baseForwardSpeed", Hidden).GetValue(run);
                float maxSpeed = (float)type.GetField("maxForwardSpeed", Hidden).GetValue(run);
                float rate = (float)type.GetField("speedIncreasePerSecond", Hidden).GetValue(run);
                float ease = (float)type.GetField("beginnerSpeedEaseSeconds", Hidden).GetValue(run);
                Assert.AreEqual(30f, ease, "Over the beginner phase.");
                Func<float, float> at = t => (float)type.GetMethod("ForwardSpeedAt").Invoke(run, new object[] { t });
                Func<float, float> line = t => Mathf.Min(maxSpeed, baseSpeed + rate * t);

                Assert.AreEqual(baseSpeed, at(0f), 1e-4f, "The same start.");
                Assert.Less(at(10f), line(10f), "Gentler through the beginner phase.");
                Assert.Less(at(20f), line(20f));
                Assert.Greater(at(10f), baseSpeed, "Still rising.");
                Assert.AreEqual(line(ease), at(ease), 1e-4f, "On the usual line at its end.");
                Assert.AreEqual(line(45f), at(45f), 1e-4f, "And after it.");
                Assert.AreEqual(maxSpeed, at(1000f), 1e-4f, "The same top speed.");
                // Joins smoothly: no jump and no sudden change of slope at the seam.
                float before = (at(ease) - at(ease - 0.1f)) / 0.1f;
                float after = (at(ease + 0.1f) - at(ease)) / 0.1f;
                Assert.AreEqual(rate, after, 0.005f);
                Assert.AreEqual(after, before, 0.01f, "The slope carries on.");
                for (float t = 0f; t < 120f; t += 0.5f)
                    Assert.GreaterOrEqual(at(t + 0.5f), at(t) - 1e-5f, "Never slows down.");

                type.GetField("beginnerSpeedEaseSeconds", Hidden).SetValue(run, 0f);
                Assert.AreEqual(line(10f), at(10f), 1e-4f, "0: the plain line.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TheTimerGraceIsOptionalAndOff()
        {
            GameObject host = new GameObject("Timer");
            try
            {
                Component timer = host.AddComponent(T("GameTimer"));
                Type type = timer.GetType();
                Func<float, float> grace = t => (float)type.GetMethod("GraceMaximum").Invoke(timer, new object[] { t });
                Assert.IsFalse((bool)type.GetField("beginnerTimerGraceEnabled", Hidden).GetValue(timer), "Off by default.");
                Assert.AreEqual(4f, grace(0f), "4.00 from the start.");
                type.GetMethod("BeginRun", Type.EmptyTypes).Invoke(timer, null);
                Assert.AreEqual(4f, (float)type.GetProperty("RemainingTime").GetValue(timer));

                type.GetField("beginnerTimerGraceEnabled", Hidden).SetValue(timer, true);
                Assert.AreEqual(4.5f, grace(0f));
                Assert.AreEqual(4.5f, grace(9.9f));
                Assert.AreEqual(4.25f, grace(15f));
                Assert.AreEqual(4f, grace(20f), "Back to 4.00.");
                Assert.AreEqual(4f, grace(300f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
