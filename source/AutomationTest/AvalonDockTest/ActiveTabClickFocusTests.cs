using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AvalonDock;
using AvalonDock.Controls;
using AvalonDock.Layout;
using AvalonDockTest.TestHelpers;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>A click on the tab that is active already leaves the keyboard with its content.</summary>
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class ActiveTabClickFocusTests : AutomationTestBase
	{
		[Test]
		public void ClickOnTheActiveDocumentTab_KeepsTheKeyboardInTheDocument()
		{
			var pane = new LayoutDocumentPane();
			pane.Children.Add(new LayoutDocument { Title = "A", Content = new TextBox() });
			pane.Children.Add(new LayoutDocument { Title = "B", Content = new TextBox() });
			Check<LayoutDocumentTabItem>(new LayoutRoot { RootPanel = new LayoutPanel(pane) }, pane.Children[0], tab => tab.Model);
		}

		[Test]
		public void ClickOnTheActiveToolTab_KeepsTheKeyboardInTheTool()
		{
			var pane = new LayoutAnchorablePane();
			pane.Children.Add(new LayoutAnchorable { Title = "A", Content = new TextBox() });
			pane.Children.Add(new LayoutAnchorable { Title = "B", Content = new TextBox() });
			var panel = new LayoutPanel(new LayoutDocumentPane());
			panel.Children.Add(pane);
			Check<LayoutAnchorableTabItem>(new LayoutRoot { RootPanel = panel }, pane.Children[0], tab => tab.Model);
		}

		private static void Check<TTab>(LayoutRoot layout, LayoutContent content, System.Func<TTab, LayoutContent> modelOf)
			where TTab : FrameworkElement
		{
			var manager = new DockingManager { Layout = layout };
			var elsewhere = new TextBox();
			DockPanel.SetDock(elsewhere, Dock.Top);
			var window = new Window { Content = new DockPanel { Children = { elsewhere, manager } }, Width = 600, Height = 400 };
			window.Show();
			try
			{
				window.Activate();
				content.IsActive = true;
				Settle(window);
				var textBox = (TextBox)content.Content;
				Keyboard.Focus(textBox);
				Assume.That(Keyboard.FocusedElement, Is.SameAs(textBox), "The window did not get the keyboard.");

				TTab tab = manager.FindVisualChildren<TTab>().Single(item => modelOf(item) == content);
				// The source of a raised event is the tab, so the TabItem does not take the focus as it does for a real
				// press. That the press ends at the tab is what keeps it away from the TabItem.
				Assert.That(Press(tab), Is.True);
				Assert.That(typeof(LayoutAnchorableTabItem).GetField("_draggingItem", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), Is.Null,
					"The next press elsewhere would tear the tab out.");
				Settle(window);
				Assert.That(Keyboard.FocusedElement, Is.SameAs(textBox));

				Keyboard.Focus(elsewhere);
				Press(tab);
				Settle(window);
				Assert.That(Keyboard.FocusedElement, Is.SameAs(textBox));
			}
			finally
			{
				window.Close();
			}
		}

		/// <summary>Presses the left button on a tab.</summary>
		/// <returns>true when the press ended there.</returns>
		private static bool Press(UIElement tab)
		{
			var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
			tab.RaiseEvent(press);
			tab.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
			return press.Handled;
		}

		private static void Settle(DispatcherObject window) => window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
	}
}
