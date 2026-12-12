using System.Collections.Generic;
using Assets.Scripts;
using NUnit.Framework;
using UnityEngine;

namespace Valkyrie.UnitTests
{
    /// <summary>
    /// EditMode unit tests for ResolutionManager.
    /// </summary>
    [TestFixture]
    public class ResolutionManagerTests
    {
        [Test]
        public void GetFullScreenMode_True_ReturnsFullScreenWindow()
        {
            Assert.AreEqual(FullScreenMode.FullScreenWindow, ResolutionManager.GetFullScreenMode(true));
        }

        [Test]
        public void GetFullScreenMode_False_ReturnsWindowed()
        {
            Assert.AreEqual(FullScreenMode.Windowed, ResolutionManager.GetFullScreenMode(false));
        }

        [Test]
        public void GetAvailableResolutions_ReturnsNonNullList()
        {
            List<Resolution> resolutions = ResolutionManager.GetAvailableResolutions();
            Assert.IsNotNull(resolutions);
        }

        [Test]
        public void GetCurrentResolution_ReturnsPositiveDimensions()
        {
            Resolution current = ResolutionManager.GetCurrentResolution();
            Assert.Greater(current.width, 0);
            Assert.Greater(current.height, 0);
        }
    }
}
