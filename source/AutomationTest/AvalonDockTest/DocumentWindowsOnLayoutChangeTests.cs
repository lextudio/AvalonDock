namespace AvalonDockTest
{
	using System;
	using System.IO;
	using System.Linq;
	using System.Windows;
	using System.Windows.Controls;
	using System.Windows.Data;
	using System.Windows.Threading;

	using NUnit.Framework;

	using AvalonDock;
	using AvalonDock.Controls;
	using AvalonDock.Layout;
	using AvalonDock.Serializer.Xml;
	using AvalonDockTest.TestHelpers;

	/// <summary>
	/// Covers <see cref="DockingManager.KeepDocumentWindowsOnLayoutChange"/>: the floating windows of documents are the
	/// same windows after another layout is set. On Wayland a window created anew cannot be put where the old one was.
	/// </summary>
	[TestFixture]
	[Apartment(System.Threading.ApartmentState.STA)]
	public class DocumentWindowsOnLayoutChangeTests : AutomationTestBase
	{
		[Test]
		public void DocumentWindowStays_WithItsOwnerDocumentsAndItems()
		{
			Run(true, (manager, oldLayout, window, documents) =>
			{
				var items = documents.Select(manager.GetLayoutItemFromModel).ToArray();
				var views = items.Select(item => item.View).ToArray();
				var owner = window.Owner;
				documents[0].IsActive = true;
				var newLayout = NewLayout();

				manager.Layout = newLayout;
				DoEvents();

				Assert.That(manager.FloatingWindows.Single(), Is.SameAs(window));
				Assert.That(window.IsVisible, Is.True);
				Assert.That(window.Owner, Is.SameAs(owner));
				Assert.That(newLayout.FloatingWindows.Single(), Is.SameAs(window.Model));
				Assert.That(oldLayout.FloatingWindows, Is.Empty);
				Assert.That(documents.Select(document => document.Root), Is.All.SameAs(newLayout));
				Assert.That(documents.Select(manager.GetLayoutItemFromModel), Is.EqualTo(items));
				Assert.That(items.Select(item => item.View), Is.EqualTo(views));
				Assert.That(views.Select(LogicalTreeHelper.GetParent), Is.All.SameAs(manager));
				Assert.That(newLayout.ActiveContent, Is.SameAs(documents[0]));
			});
		}

		/// <summary>The main window is built anew, and its panes select their tabs; that does not take the keyboard.</summary>
		[Test]
		public void ActiveDocumentInItsWindow_StaysActive_WhenTheMainWindowShowsAnother()
		{
			Run(true, (manager, oldLayout, window, documents) =>
			{
				// The first one became active while the layout was set, before the manager followed it.
				documents[1].IsActive = true;
				documents[0].IsActive = true;
				Assert.That(manager.ActiveContent, Is.SameAs(documents[0].Content));
				var newLayout = NewLayout();
				var other = new LayoutDocument { Title = "Other", ContentId = "other", Content = new TextBox() };
				newLayout.Descendents().OfType<LayoutDocumentPane>().First().Children.Add(other);

				manager.Layout = newLayout;
				DoEvents();

				Assert.That(other.IsSelected, Is.True);
				Assert.That(newLayout.ActiveContent, Is.SameAs(documents[0]));
				Assert.That(manager.ActiveContent, Is.SameAs(documents[0].Content));
			});
		}

		/// <summary>The title of the window is drawn with a template that is found this way; without it the title is the name of a type.</summary>
		[Test]
		public void BindingsThroughTheLayout_FollowTheWindowToTheNewLayout()
		{
			Run(true, (manager, oldLayout, window, documents) =>
			{
				var ofWindow = new FrameworkElement();
				ofWindow.SetBinding(FrameworkElement.TagProperty, new Binding("Model.Root.Manager") { Source = window });
				var ofDocument = new FrameworkElement();
				ofDocument.SetBinding(FrameworkElement.TagProperty, new Binding("Root.Manager") { Source = documents[1] });
				Assert.That(ofWindow.Tag, Is.SameAs(manager));

				manager.Layout = NewLayout();
				DoEvents();

				Assert.That(ofWindow.Tag, Is.SameAs(manager));
				Assert.That(ofDocument.Tag, Is.SameAs(manager));
			});
		}

		[Test]
		public void DocumentWindowThatStayed_IsSavedWithTheNewLayout_AndClosesWithItsLastDocument()
		{
			Run(true, (manager, oldLayout, window, documents) =>
			{
				manager.Layout = NewLayout();
				manager.Layout = NewLayout();
				DoEvents();

				var writer = new StringWriter();
				new XmlLayoutSerializer(manager).Serialize(writer);
				Assert.That(writer.ToString(), Does.Contain("LayoutDocumentFloatingWindow").And.Contain("ContentId=\"two\""));

				documents[0].Close();
				DoEvents();
				Assert.That(manager.FloatingWindows.Single(), Is.SameAs(window));

				documents[1].Close();
				DoEvents();
				Assert.That(manager.FloatingWindows, Is.Empty);
				Assert.That(manager.Layout.FloatingWindows, Is.Empty);
			});
		}

		[Test]
		public void WithoutTheProperty_TheWindowClosesWithItsLayout()
		{
			Run(false, (manager, oldLayout, window, documents) =>
			{
				manager.Layout = NewLayout();
				DoEvents();

				Assert.That(manager.FloatingWindows, Is.Empty);
				Assert.That(window.IsVisible, Is.False);
			});
		}

		[Test]
		public void FloatingAnchorable_StillClosesWithItsLayout()
		{
			Run(true, (manager, oldLayout, window, documents) =>
			{
				oldLayout.Descendents().OfType<LayoutAnchorable>().Single().Float();
				DoEvents();
				Assert.That(manager.FloatingWindows.Count(), Is.EqualTo(2));

				manager.Layout = NewLayout();
				DoEvents();

				Assert.That(manager.FloatingWindows.Single(), Is.SameAs(window));
			});
		}

		/// <summary>Runs a test with two documents as the tabs of one floating window.</summary>
		private static void Run(bool keep, Action<DockingManager, LayoutRoot, LayoutFloatingWindowControl, LayoutDocument[]> test)
		{
			var documents = new[]
			{
				new LayoutDocument { Title = "One", ContentId = "one", Content = new TextBox() },
				new LayoutDocument { Title = "Two", ContentId = "two", Content = new TextBox() },
			};
			var pane = new LayoutDocumentPane();
			pane.Children.Add(documents[0]);
			pane.Children.Add(documents[1]);
			var layout = NewLayout();
			var root = new LayoutDocumentPaneGroup(pane) { FloatingLeft = -9000, FloatingTop = -9000, FloatingWidth = 300, FloatingHeight = 200 };
			layout.FloatingWindows.Add(new LayoutDocumentFloatingWindow { RootPanel = root });

			var manager = new DockingManager { KeepDocumentWindowsOnLayoutChange = keep };
			var host = new Window
			{
				Width = 400,
				Height = 300,
				ShowInTaskbar = false,
				ShowActivated = false,
				WindowStartupLocation = WindowStartupLocation.Manual,
				Left = -10000,
				Top = -10000,
				Content = manager,
			};
			try
			{
				host.Show();
				DoEvents();
				manager.Layout = layout;
				DoEvents();
				test(manager, layout, manager.FloatingWindows.Single(), documents);
			}
			finally
			{
				host.Close();
				// AvalonDock forgets the manager when it is unloaded, and the thread of the next test may not touch this one.
				DoEvents();
			}
		}

		private static LayoutRoot NewLayout()
		{
			var panel = new LayoutPanel(new LayoutAnchorablePane(new LayoutAnchorable { Title = "Pad", ContentId = "pad", Content = new TextBox() }));
			panel.Children.Add(new LayoutDocumentPane());
			return new LayoutRoot { RootPanel = panel };
		}

		private static void DoEvents()
		{
			var frame = new DispatcherFrame();
			Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
			Dispatcher.PushFrame(frame);
		}
	}
}
