using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using AvalonDock.Core.Serialization.Dto;
using AvalonDock.Layout;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>
	/// The preview document tab: the preview content stays behind the other children of its
	/// <see cref="LayoutDocumentPane"/>, and a layout has one preview at most.
	/// </summary>
	[TestFixture]
	public class PreviewDocumentTests
	{
		private static LayoutDocumentPane CreatePane(out LayoutDocument a, out LayoutDocument b, out LayoutDocument c, out LayoutDocument d)
		{
			var pane = new LayoutDocumentPane();
			pane.Children.Add(a = new LayoutDocument { Title = "A", ContentId = "a" });
			pane.Children.Add(b = new LayoutDocument { Title = "B", ContentId = "b" });
			pane.Children.Add(c = new LayoutDocument { Title = "C", ContentId = "c" });
			pane.Children.Add(d = new LayoutDocument { Title = "D", ContentId = "d" });
			return pane;
		}

		private static LayoutRoot CreateRoot(LayoutDocumentPane pane) => new LayoutRoot { RootPanel = new LayoutPanel(pane) };

		private static string Order(LayoutDocumentPane pane) => string.Concat(pane.Children.Select(child => child.Title));

		[Test]
		public void Preview_MovesTheTabBehindTheOthers()
		{
			var pane = CreatePane(out var a, out _, out _, out _);

			a.IsPreview = true;

			Assert.That(Order(pane), Is.EqualTo("BCDA"));
		}

		[Test]
		public void Insert_And_Move_KeepThePreviewLast()
		{
			var pane = CreatePane(out _, out var b, out _, out _);
			b.IsPreview = true;
			Assert.That(Order(pane), Is.EqualTo("ACDB"));

			pane.Children.Add(new LayoutDocument { Title = "X" });
			Assert.That(Order(pane), Is.EqualTo("ACDXB"), "A tab added at the end goes in front of the preview.");

			pane.MoveChild(0, 4);
			Assert.That(Order(pane), Is.EqualTo("CDXAB"), "A tab cannot be moved behind the preview.");

			pane.MoveChild(4, 0);
			Assert.That(Order(pane), Is.EqualTo("CDXAB"), "The preview cannot be moved in front of another tab.");
		}

		[Test]
		public void Preview_ReplacesTheCurrentPreviewOfTheLayout()
		{
			var pane = CreatePane(out var a, out var b, out _, out _);
			var other = new LayoutDocumentPane();
			var e = new LayoutDocument { Title = "E" };
			other.Children.Add(e);
			var root = new LayoutRoot { RootPanel = new LayoutPanel(pane) };
			root.RootPanel.Children.Add(other);

			a.IsPreview = true;
			b.IsPreview = true;

			Assert.That(Order(pane), Is.EqualTo("CDB"), "The previous preview is closed.");
			Assert.That(a.Parent, Is.Null);

			// The rule holds across the panes of the layout.
			e.IsPreview = true;
			Assert.That(Order(pane), Is.EqualTo("CD"));
			Assert.That(root.Descendents().OfType<LayoutContent>().Count(content => content.IsPreview), Is.EqualTo(1));
		}

		[Test]
		public void AddingAPreview_ReplacesTheCurrentPreviewOfTheLayout()
		{
			var pane = CreatePane(out _, out _, out _, out var d);
			CreateRoot(pane);
			d.IsPreview = true;

			pane.InsertChildAt(0, new LayoutDocument { Title = "P", IsPreview = true });

			Assert.That(Order(pane), Is.EqualTo("ABCP"));
		}

		[Test]
		public void APreviewThatRefusesToClose_StaysAsAnOrdinaryTab()
		{
			var pane = CreatePane(out var a, out var b, out _, out _);
			CreateRoot(pane);
			a.IsPreview = true;
			a.Closing += (sender, e) => e.Cancel = true;

			b.IsPreview = true;

			Assert.That(Order(pane), Is.EqualTo("CDAB"));
			Assert.That(a.IsPreview, Is.False);
			Assert.That(b.IsPreview, Is.True);
		}

		[Test]
		public void Pinning_KeepsThePreviewOpen_And_PreviewingUnpins()
		{
			var pane = CreatePane(out var a, out _, out _, out var d);
			CreateRoot(pane);

			d.IsPreview = true;
			d.IsPinned = true;
			Assert.That(d.IsPreview, Is.False);
			Assert.That(Order(pane), Is.EqualTo("DABC"));

			d.IsPreview = true;
			Assert.That(d.IsPinned, Is.False);
			Assert.That(Order(pane), Is.EqualTo("ABCD"));

			// A kept tab is not replaced by the next preview.
			d.IsPreview = false;
			a.IsPreview = true;
			Assert.That(Order(pane), Is.EqualTo("BCDA"));
		}

		[Test]
		public void Preview_KeepsTheSelection_And_RaisesPropertyChangedOnce()
		{
			var pane = CreatePane(out var a, out _, out var c, out _);
			pane.SelectedContentIndex = 2;
			var changes = new List<string>();
			a.PropertyChanged += (sender, e) => changes.Add(e.PropertyName);

			a.IsPreview = true;
			a.IsPreview = true;

			Assert.That(pane.SelectedContent, Is.SameAs(c));
			Assert.That(changes.Count(name => name == nameof(LayoutContent.IsPreview)), Is.EqualTo(1));
		}

		[Test]
		public void Preview_IsNotWrittenToALayoutFile()
		{
			var serializer = new XmlSerializer(typeof(LayoutDocumentDto));
			using var writer = new StringWriter();
			serializer.Serialize(writer, new LayoutDocumentDto { Title = "A", ContentId = "a" });

			Assert.That(typeof(LayoutContentDto).GetProperty("IsPreview"), Is.Null);
			Assert.That(writer.ToString(), Does.Not.Contain("IsPreview"));
		}
	}
}
