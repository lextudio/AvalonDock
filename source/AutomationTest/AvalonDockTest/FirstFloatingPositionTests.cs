using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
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
				// The place is kept when a move ends, which only Windows tells after a move with the mouse.
				SendMessage(new WindowInteropHelper(floating).Handle, WmExitSizeMove, IntPtr.Zero, IntPtr.Zero);
				Settle(window);
				Toggle(manager, content, wholePane);
				Assert.That(manager.FloatingWindows, Is.Empty);
				Assert.That(((ILayoutContainer)content.Parent).Children, Is.EquivalentTo(new[] { content, other }));
				Toggle(manager, content, wholePane);
				floating = manager.FloatingWindows.Single();
				Assert.That(new Point(floating.Left, floating.Top), Is.EqualTo(new Point(333, 222)));
			}
			finally
			{
				window.Close();
			}
		}

		/// <summary>No docked tool pane is left to go back to: the tabs get a new one, and not their floating pane again.</summary>
		[Test]
		public void FloatingPane_DocksWithAllItsTabs_WhenNoToolPaneIsDocked([Values] bool otherIsActive)
		{
			var first = new LayoutAnchorable { Content = new TextBox() };
			var second = new LayoutAnchorable { Content = new TextBox() };
			var tools = new LayoutAnchorablePane(first);
			tools.Children.Add(second);
			var panel = new LayoutPanel(new LayoutDocumentPane());
			panel.Children.Add(tools);
			var manager = new DockingManager { Layout = new LayoutRoot { RootPanel = panel } };
			var window = new Window { Content = manager, Width = 700, Height = 400 };
			window.Show();
			try
			{
				Settle(window);
				Toggle(manager, first, true);
				(otherIsActive ? second : first).IsActive = true;
				first.Dock();
				second.Dock();
				Settle(window);
				Assert.That(manager.FloatingWindows, Is.Empty);
				Assert.That(manager.Layout.Descendents().OfType<LayoutAnchorablePane>().Single().Children, Is.EqualTo(new[] { first, second }));
			}
			finally
			{
				window.Close();
			}
		}

		private const int WmExitSizeMove = 0x0232;

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

		private static void Toggle(DockingManager manager, LayoutContent content, bool wholePane)
		{
			typeof(DockingManager).GetMethod("ToggleFloating", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, new object[] { content, wholePane });
			Settle(manager);
		}

		private static void Settle(DispatcherObject window) => window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
	}
}
