using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace LedVenue.Tests
{
    /// <summary>Which monitor becomes what, for monitor sets a developer's PC does not have.</summary>
    public sealed class ScreenRolesTests
    {
        static readonly Vector2Int Floor = new Vector2Int(2944, 1408);
        static readonly Vector2Int Wall = new Vector2Int(8192, 2160);
        static readonly Vector2Int Pc = new Vector2Int(1920, 1080);

        static ScreenRoles Resolve(params Vector2Int[] monitors) => ScreenRoles.Resolve(new VenueSettings(), monitors, false);

        static void AssertRoles(ScreenRoles roles, int pc, int floor, int wall) =>
            Assert.AreEqual((pc, floor, wall), (roles.Pc, roles.Floor, roles.Wall));

        [Test]
        public void VenueScreensAreFoundInAnyOrder()
        {
            AssertRoles(Resolve(Pc, Floor, Wall), 1, 2, 3);
            AssertRoles(Resolve(Pc, Wall, Floor), 1, 3, 2);
            AssertRoles(Resolve(Floor, Wall, Pc), 3, 1, 2);
            AssertRoles(Resolve(Wall, Pc, Floor), 2, 3, 1);
        }

        [Test]
        public void OnlyTheLedWindowsArePinned()
        {
            List<GameWindowSpot> pinned = Resolve(Pc, Floor, Wall).FindLedWindows();
            CollectionAssert.AreEquivalent(new[] { Floor, Wall }, pinned.Select(spot => spot.OutputMonitorSize));
            Assert.IsTrue(Resolve(Pc, Floor, Wall).AdminWindow.IsMainWindow);
        }

        [Test]
        public void SingleMonitorShowsOnlyTheAdminAndPinsNothing()
        {
            ScreenRoles roles = Resolve(Pc);
            Assert.IsTrue(roles.IsConnected(roles.Pc));
            Assert.IsFalse(roles.IsConnected(roles.Floor));
            Assert.IsFalse(roles.IsConnected(roles.Wall));
            Assert.IsEmpty(roles.FindLedWindows());
        }

        [Test]
        public void OfficeMonitorsAreNeverPinned() => Assert.IsEmpty(Resolve(Pc, Pc, Pc).FindLedWindows());

        [Test]
        public void AnUnpluggedWallNeverSharesTheFloorsDisplayAndASpareIsNotPinned()
        {
            var spare = new Vector2Int(1600, 1200);
            ScreenRoles roles = Resolve(Pc, spare, Floor);   // the floor is found on 3, the wall's typed number
            Assert.AreEqual(3, roles.Floor);
            Assert.AreEqual(0, roles.Wall);
            CollectionAssert.AreEqual(new[] { Floor }, roles.FindLedWindows().Select(spot => spot.OutputMonitorSize));
        }

        [Test]
        public void TheAdminScreenNeverLandsOnAnLed()
        {
            var settings = new VenueSettings { findScreensByResolution = false, pcOut = 2, floorOut = 2, wallOut = 3 };
            Assert.AreEqual(0, ScreenRoles.Resolve(settings, new[] { Pc, Floor, Wall }, false).Pc);
        }

        [Test]
        public void SettingsMissingFromAnOldFileKeepTheirDefaults()
        {
            var settings = JsonUtility.FromJson<VenueSettings>("{\"ledFloorW\": 3200}");
            Assert.AreEqual(3200, settings.ledFloorW);
            Assert.AreEqual(1408, settings.ledFloorH);
            Assert.AreEqual(92, settings.floorSensors.gridCols);
            Assert.IsTrue(settings.ledWindowsOnTop);
        }
    }
}
