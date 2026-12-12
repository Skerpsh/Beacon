using System;
using System.Linq;
using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class DispatchTests
    {
        static readonly string[] Sites = Enumerable.Range(1, 10).Select(i => $"T-{i:00}").ToArray();

        [Test]
        public void FreeDaysComeEveryThreeToSixDays()
        {
            var free = Enumerable.Range(0, 47).Where(Dispatcher.IsFreeDay).ToArray();
            Assert.That(free.Length, Is.InRange(8, 12), "about one day in four or five");
            Assert.That(free[0], Is.InRange(2, 5), "never on the two scripted first days");
            for (int i = 1; i < free.Length; i++) Assert.That(free[i] - free[i - 1], Is.InRange(3, 6));
        }

        [Test]
        public void NightsBreakOneToThreeTowersTheSameInEveryGame()
        {
            for (int day = 2; day < 47; day++)
            {
                var faults = Dispatcher.Faults(day, Sites);
                Assert.That(faults, Is.EqualTo(Dispatcher.Faults(day, Sites)));
                if (Dispatcher.IsFreeDay(day))
                {
                    Assert.That(faults, Is.Empty);
                    continue;
                }
                Assert.That(faults.Length, Is.InRange(1, 3));
                Assert.That(faults, Is.Unique);
                Assert.That(Sites, Is.SupersetOf(faults));
            }
            int busy = Enumerable.Range(2, 45).First(day => !Dispatcher.IsFreeDay(day));
            Assert.That(Dispatcher.Faults(busy, Array.Empty<string>()), Is.Empty);
            Assert.That(Dispatcher.Faults(busy, new[] { "T-05" }), Is.EqualTo(new[] { "T-05" }));
        }

        [Test]
        public void DispatchReadsOverdueOrdersFirst()
        {
            var orders = new[]
            {
                new WorkOrder { ticket = 4420, site = "T-07", issued = 3, due = 4 },
                new WorkOrder { ticket = 4421, site = "T-09", issued = 4, due = 5 },
                new WorkOrder { ticket = 4418, site = "T-02", issued = 1, due = 2 },
            };
            string line = Dispatcher.Brief(null, orders, 4);
            Assert.That(line, Does.StartWith("Dispatch, District 7."));
            Assert.That(line.IndexOf("4418", StringComparison.Ordinal), Is.LessThan(line.IndexOf("4420", StringComparison.Ordinal)));
            Assert.That(line.IndexOf("4420", StringComparison.Ordinal), Is.LessThan(line.IndexOf("4421", StringComparison.Ordinal)));
            StringAssert.Contains("Site T-02, lamp fault. Overdue since Wednesday.", line); // day 2 is Wednesday 6 November
            StringAssert.Contains("Site T-07, lamp fault. Due today.", line);
            StringAssert.Contains("Site T-09, lamp fault. Due tomorrow.", line);
        }
    }
}
