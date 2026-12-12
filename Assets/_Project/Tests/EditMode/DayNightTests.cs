using System;
using Beacon.World;
using NUnit.Framework;
using UnityEngine;

namespace Beacon.Tests
{
    public sealed class DayNightTests
    {
        // Östersund (63.18° N, 14.64° E, CET) by the NOAA approximation: 07:45-15:44 on 4 November, 09:39-14:18 on 20 December 2019.
        [TestCase(2019, 11, 4, 7.75f, 15.73f)]
        [TestCase(2019, 12, 20, 9.65f, 14.3f)]
        public void SunTimesMatchOstersund(int year, int month, int day, float rise, float set)
        {
            var (actualRise, actualSet) = DayNightCycle.SunTimes(new DateTime(year, month, day));
            Assert.AreEqual(rise, actualRise, 0.1f);
            Assert.AreEqual(set, actualSet, 0.1f);
        }

        [Test]
        public void DaysShrinkTowardsChristmas()
        {
            float last = float.MaxValue;
            for (int day = 0; day < 47; day++)
            {
                var (rise, set) = DayNightCycle.SunTimes(DayNightCycle.FirstDay.AddDays(day));
                Assert.Less(set - rise, last);
                last = set - rise;
            }
        }

        [Test]
        public void SunriseAndSunsetLandOnTheGradientKeys()
        {
            var (rise, set) = DayNightCycle.SunTimes(new DateTime(2019, 12, 20));
            Assert.AreEqual(DayNightCycle.Sunrise * 24f, DayNightCycle.SolarHour(rise, rise, set), 0.001f);
            Assert.AreEqual(DayNightCycle.Sunset * 24f, DayNightCycle.SolarHour(set, rise, set), 0.001f);
            Assert.AreEqual(0f, DayNightCycle.SolarHour(0f, rise, set), 0.001f);
            Assert.AreEqual(24f, DayNightCycle.SolarHour(24f, rise, set), 0.001f);

            float previous = -1f;
            for (float hour = 0f; hour <= 24f; hour += 0.05f)
            {
                float solar = DayNightCycle.SolarHour(hour, rise, set);
                Assert.Greater(solar, previous, $"not rising at {hour}");
                previous = solar;
            }
        }

        [Test]
        public void TheDateTurnsAtMidnight()
        {
            var cycle = new GameObject("Clock").AddComponent<DayNightCycle>();
            try
            {
                cycle.SetTime(0, 23.9f);
                cycle.Advance(0.2f);
                Assert.AreEqual(1, cycle.Day);
                Assert.AreEqual(0.1f, cycle.Hour, 0.001f);
                Assert.AreEqual(new DateTime(2019, 11, 5), cycle.Date);
                Assert.AreEqual("TUE 5 NOV", DayNightCycle.FormatDate(cycle.Date));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cycle.gameObject);
            }
        }

        [TestCase(6.9f, 7.1f, 7f, true)]
        [TestCase(7f, 7.2f, 7f, false)]
        [TestCase(6.8f, 7f, 7f, true)]
        [TestCase(23.9f, 0.1f, 0f, true)]
        [TestCase(23.9f, 0.1f, 7f, false)]
        [TestCase(7.1f, 7.1f, 7f, false)]
        public void AlarmGoesOffOnceAsTheClockPassesIt(float from, float to, float alarm, bool expected) =>
            Assert.AreEqual(expected, AlarmClock.Passed(from, to, alarm));
    }
}
