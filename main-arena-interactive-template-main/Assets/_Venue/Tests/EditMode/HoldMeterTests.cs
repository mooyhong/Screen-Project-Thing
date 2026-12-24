using NUnit.Framework;

namespace LedVenue.Tests
{
    /// <summary>The fill waits, then drains at half speed, and carries on when the player is back.</summary>
    public sealed class HoldMeterTests
    {
        const float Tolerance = .001f;

        static HoldMeter HalfFull()
        {
            var meter = new HoldMeter(fillSeconds: 2f, graceSeconds: .75f, decayRatio: .5f);
            meter.Tick(true, 1f);
            return meter;
        }

        [Test]
        public void LeavingForLessThanTheGraceKeepsTheFill()
        {
            HoldMeter meter = HalfFull();
            meter.Tick(false, .7f);
            Assert.AreEqual(.5f, meter.Fill, Tolerance);
        }

        [Test]
        public void AfterTheGraceItDrainsAtHalfTheFillSpeed()
        {
            HoldMeter meter = HalfFull();
            meter.Tick(false, .75f + 1f);
            Assert.AreEqual(.25f, meter.Fill, Tolerance);
        }

        [Test]
        public void ComingBackCarriesOnFromTheCurrentFill()
        {
            HoldMeter meter = HalfFull();
            meter.Tick(false, 1.75f);
            meter.Tick(true, 1.5f);
            Assert.IsTrue(meter.IsFull);
        }
    }
}
