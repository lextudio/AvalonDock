using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// <c>DockingManager.DocumentTabsPlacement</c>: the document tabs as a list on the left or the right
	/// of the documents, measured on the arranged tab items of a theme that supports it.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class DocumentTabsPlacementTests : PortedTestAppTestBase
	{
		public DocumentTabsPlacementTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Theory]
		[InlineData("VS2013Dark")]
		[InlineData("Generic")]
		public async Task Tabs_AreListedOnTheChosenSide(string theme)
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.switch-theme", theme);
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			// Above the documents (the default): one row.
			var tabs = await TabsAsync(client, "avd.document-tabs.query");
			Assert.True(tabs.Length >= 4, $"Only {tabs.Length} tabs were found.");
			AssertRow(tabs);

			// On the left: one column at the left edge of the pane, each tab below the previous one.
			tabs = await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Left");
			AssertList(tabs);
			Assert.All(tabs, t => Assert.True(t.PaneX < t.PaneWidth / 2, $"'{t.Title}' at x={t.PaneX} is not on the left of a pane {t.PaneWidth} wide."));

			// On the right: the same list at the right edge.
			tabs = await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Right");
			AssertList(tabs);
			Assert.All(tabs, t => Assert.True(t.PaneX > t.PaneWidth / 2, $"'{t.Title}' at x={t.PaneX} is not on the right of a pane {t.PaneWidth} wide."));

			// Back above the documents.
			tabs = await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Top");
			AssertRow(tabs);

			// The other tests expect the theme the app starts with.
			await client.InvokeAsync("avd.switch-theme", "ArcDark");
			await AssertAppAliveAsync(client);
		}

		// One row: the tabs overlap vertically (a theme may raise the selected tab by a pixel or two)
		// and follow each other from left to right.
		private static void AssertRow(Tab[] tabs)
		{
			Assert.True(tabs.Max(t => t.Y) < tabs.Min(t => t.Y + t.Height), "The tabs are not on one row.");
			var ordered = tabs.OrderBy(t => t.X).ToArray();
			for (var i = 1; i < ordered.Length; i++)
				Assert.True(ordered[i].X >= ordered[i - 1].X + ordered[i - 1].Width - 0.5, $"'{ordered[i].Title}' overlaps '{ordered[i - 1].Title}'.");
		}

		private static void AssertList(Tab[] tabs)
		{
			Assert.All(tabs, t => Assert.True(t.IsVisible, $"'{t.Title}' is hidden."));
			Assert.Single(tabs.Select(t => Math.Round(t.X, 1)).Distinct());
			Assert.Single(tabs.Select(t => Math.Round(t.Width, 1)).Distinct());
			var ordered = tabs.OrderBy(t => t.Y).ToArray();
			for (var i = 1; i < ordered.Length; i++)
				Assert.True(ordered[i].Y >= ordered[i - 1].Y + ordered[i - 1].Height - 0.5, $"'{ordered[i].Title}' overlaps '{ordered[i - 1].Title}'.");
		}

		private static async Task<Tab[]> TabsAsync(DevFlowClient client, string action, params string[] args)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync(action, args));
			return ReadArray(document.RootElement, "tabs")
				.Select(t => new Tab(
					ReadString(t, "title"),
					ReadBool(t, "isVisible"),
					t.GetProperty("x").GetDouble(),
					t.GetProperty("y").GetDouble(),
					t.GetProperty("width").GetDouble(),
					t.GetProperty("height").GetDouble(),
					t.GetProperty("paneX").GetDouble(),
					t.GetProperty("paneWidth").GetDouble()))
				.ToArray();
		}

		private sealed record Tab(string Title, bool IsVisible, double X, double Y, double Width, double Height, double PaneX, double PaneWidth);
	}
}
