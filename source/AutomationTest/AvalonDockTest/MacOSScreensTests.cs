using System.Windows;
using AvalonDock.Platform;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>The place of a dragged window on a Mac with several screens.</summary>
	[TestFixture]
	public class MacOSScreensTests
	{
		private static readonly Rect Main = new Rect(0, 0, 1728, 1117);
		private static readonly Rect Above = new Rect(0, -1440, 2560, 1440);
		private static readonly Rect[] Both = { Main, Above };

		[Test]
		public void WindowReachingFarIntoTheScreenBelow_IsLiftedToTheOneWithThePointer()
		{
			var place = MacOSScreens.KeepWithPointer(new Rect(346, -140, 290, 646), new Point(386, -130), Both);

			Assert.That(place.X, Is.EqualTo(346));
			Assert.That(place.Y + (646 / 2), Is.LessThan(0));
		}

		[Test]
		public void WindowMostlyOnTheScreenWithThePointer_StaysWhereItIs()
		{
			var place = MacOSScreens.KeepWithPointer(new Rect(346, -500, 290, 646), new Point(386, -490), Both);

			Assert.That(place, Is.EqualTo(new Point(346, -500)));
		}

		[Test]
		public void WindowHangingOverAnEdgeWithoutAnotherScreen_StaysWhereItIs()
		{
			var place = MacOSScreens.KeepWithPointer(new Rect(100, 1000, 290, 646), new Point(140, 1010), new[] { Main });

			Assert.That(place, Is.EqualTo(new Point(100, 1000)));
		}

		[Test]
		public void PointerOnNoScreen_LeavesTheWindow()
		{
			var place = MacOSScreens.KeepWithPointer(new Rect(5000, 5000, 290, 646), new Point(5010, 5010), Both);

			Assert.That(place, Is.EqualTo(new Point(5000, 5000)));
		}
	}
}
