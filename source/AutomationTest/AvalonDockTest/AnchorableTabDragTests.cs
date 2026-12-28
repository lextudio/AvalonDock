using System.Reflection;
using System.Windows;
using AvalonDock.Controls;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>A tool tab that is left right after it was selected is torn off when the mouse was dragged, however fast, and stays when only
	/// the tab moved away under the mouse.</summary>
	[TestFixture]
	public class AnchorableTabDragTests
	{
		[TestCase(0, 0, false)]
		[TestCase(1, 1, true)]
		[TestCase(-1, 0, true)]
		[TestCase(0, -1, true)]
		public void TheDistanceTellsADragFromAStandingMouse(int beyondX, int beyondY, bool expected)
		{
			// Each distance is the longest one of a click, and one unit more where the case says so.
			double Way(double click, int beyond) => beyond < 0 ? -click - 1 : click + beyond;
			var move = new Vector(Way(SystemParameters.MinimumHorizontalDragDistance, beyondX), Way(SystemParameters.MinimumVerticalDragDistance, beyondY));
			var isDrag = typeof(LayoutAnchorableTabItem).GetMethod("IsDrag", BindingFlags.Static | BindingFlags.NonPublic);
			Assert.That(isDrag.Invoke(null, new object[] { move }), Is.EqualTo(expected));
		}
	}
}
