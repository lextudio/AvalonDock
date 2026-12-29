using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AvalonDock;
using AvalonDock.Controls;
using AvalonDock.Layout;
using AvalonDockTest.TestHelpers;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>A content that never floated gets its window next to its pane, not in the corner of the screen.</summary>
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class FirstFloatingPositionTests : AutomationTestBase
	{
		[Test]
		public void Float_OpensNextToThePane_AndLaterAtTheLastPlace([Values] bool document, [Values] bool wholePane)
		{
			LayoutContent content = document ? new LayoutDocument() : (LayoutContent)new LayoutAnchorable();
			LayoutContent other = document ? new LayoutDocument() : (LayoutContent)new LayoutAnchorable();
			content.Content = new TextBox();
			other.Content = new TextBox();
			var documents = new LayoutDocumentPane();
			var tools = new LayoutAnchorablePane();
			var pane = document ? (ILayoutGroup)documents : tools;
			pane.InsertChildAt(0, other);
			pane.InsertChildAt(0, content);
			var panel = new LayoutPanel(documents);
			panel.Children.Add(tools);
			var manager = new DockingManager { Layout = new LayoutRoot { RootPanel = panel } };
			var window = new Window { Content = manager, Left = 200, Top = 150, Width = 700, Height = 400 };
			window.Show();
			try
			{
				Settle(window);
				var paneControl = manager.FindVisualChildren<FrameworkElement>().Single(control => (control as ILayoutControl)?.Model == content.Parent);
				var corner = paneControl.PointToScreen(default(Point));
				var scale = PresentationSource.FromVisual(paneControl).CompositionTarget.TransformFromDevice;
				corner = scale.Transform(corner);

				Toggle(manager, content, wholePane);
				var floating = manager.FloatingWindows.Single();
				Assert.That(Math.Abs(floating.Left - corner.X), Is.EqualTo(30).Within(2));
				Assert.That(Math.Abs(floating.Top - corner.Y), Is.EqualTo(30).Within(2));

				floating.Left = 333;
				floating.Top = 222;
				Settle(window);
				Toggle(manager, content, wholePane);
				Assert.That(manager.FloatingWindows, Is.Empty);
				Toggle(manager, content, wholePane);
				floating = manager.FloatingWindows.Single();
				Assert.That(new Point(floating.Left, floating.Top), Is.EqualTo(new Point(333, 222)));
			}
			finally
			{
				window.Close();
			}
		}

		private static void Toggle(DockingManager manager, LayoutContent content, bool wholePane)
		{
			typeof(DockingManager).GetMethod("ToggleFloating", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, new object[] { content, wholePane });
			Settle(manager);
		}

		private static void Settle(DispatcherObject window) => window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
	}
}
