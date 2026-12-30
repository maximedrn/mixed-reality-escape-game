namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Interactions;

    /// <summary>Checks press edges and tracking loss.</summary>
    public sealed class HandPressStateTests
    {
        /// <summary>A held gesture clicks once across page changes.</summary>
        [Test]
        public void PressRequiresRelease()
        {
            HandPressState state = new();
            Assert.That(state.Advance(true, false, 1, 0f, .1f), Is.False);
            Assert.That(state.Advance(true, true, 1, .1f, .1f), Is.False);
            Assert.That(state.Advance(true, true, 1, .25f, .1f), Is.True);
            Assert.That(state.Advance(true, true, 2, .5f, .1f), Is.False);
            Assert.That(state.Advance(true, false, 2, .6f, .1f), Is.False);
            Assert.That(state.Advance(true, true, 2, .7f, .1f), Is.False);
            Assert.That(state.Advance(true, true, 2, .9f, .1f), Is.True);
        }

        /// <summary>Reacquiring tracking cannot create a click.</summary>
        [Test]
        public void LostTrackingCancelsPress()
        {
            HandPressState state = new();
            state.Advance(true, false, 1, 0f, .1f);
            state.Advance(true, true, 1, .1f, .1f);
            state.Advance(false, false, 0, .2f, .1f);
            Assert.That(state.Advance(true, true, 1, .4f, .1f), Is.False);
            Assert.That(state.Advance(true, true, 1, .8f, .1f), Is.False);
        }
    }
}
