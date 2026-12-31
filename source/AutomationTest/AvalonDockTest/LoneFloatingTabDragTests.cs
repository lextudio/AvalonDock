using System.Reflection;
using System.Threading;
using AvalonDock.Controls;
using AvalonDock.Layout;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>The drag of the only tab of a group in a floating window begins before the pointer leaves the tabs.</summary>
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class LoneFloatingTabDragTests
	{
		[Test]
		public void OnlyTheLoneTabOfAFloatingGroupIsDraggedAtOnce()
		{
			LayoutDocument lone = new(), first = new(), second = new(), docked = new();
			var pair = new LayoutDocumentPane(first);
			pair.Children.Add(second);
			var groups = new LayoutDocumentPaneGroup(new LayoutDocumentPane(lone));
			groups.Children.Add(pair);
			var root = new LayoutRoot { RootPanel = new LayoutPanel(new LayoutDocumentPane(docked)) };
			root.FloatingWindows.Add(new LayoutDocumentFloatingWindow { RootPanel = groups });

			Assert.That(IsDraggedAtOnce(lone), Is.True);
			Assert.That(IsDraggedAtOnce(first), Is.False, "It can change places with the other tab.");
			Assert.That(IsDraggedAtOnce(docked), Is.False);
			pair.RemoveChildAt(1);
			Assert.That(IsDraggedAtOnce(first), Is.True);
		}

		private static bool IsDraggedAtOnce(LayoutDocument document)
			=> (bool)typeof(LayoutDocumentTabItem).GetMethod("IsAloneInFloatingGroup", BindingFlags.Instance | BindingFlags.NonPublic)
				.Invoke(new LayoutDocumentTabItem { Model = document }, null);
	}
}
