using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// The document tab options of <c>DockingManager</c> that only change how a tab looks:
	/// <c>ShowCloseButtonOnDocumentTabs</c>, <c>BoldSelectedDocumentTabs</c>, <c>DocumentTabMinWidth</c>
	/// and <c>DocumentTabMaxWidth</c>, measured on the arranged tab items of the themes that support them.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class DocumentTabOptionsTests : PortedTestAppTestBase
	{
		public DocumentTabOptionsTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Theory]
		[InlineData("VS2013Dark")]
		[InlineData("Generic")]
		public async Task CloseButton_BoldTitle_AndWidthLimits_FollowTheManager(string theme)
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.switch-theme", theme);
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			try
			{
				// The defaults: the selected tab shows its close button, and no title is bold.
				var tabs = await TabsAsync(client, "avd.document-tabs.query");
				Assert.True(tabs.Length >= 4, $"Only {tabs.Length} tabs were found.");
				var selected = Assert.Single(tabs, t => t.IsSelected);
				Assert.True(selected.CloseButtonVisible, $"The selected tab '{selected.Title}' has no close button by default.");
				Assert.All(tabs, t => Assert.False(t.IsBold, $"'{t.Title}' is bold by default."));
				var natural = tabs.ToDictionary(t => t.Title, t => t.Width);

				// No close button on any tab, the selected one included.
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "close-button", "false");
				Assert.All(tabs, t => Assert.False(t.CloseButtonVisible, $"'{t.Title}' still shows a close button."));
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "close-button", "true");
				Assert.True(tabs.Single(t => t.IsSelected).CloseButtonVisible, "The close button did not come back.");

				// Only the selected tab is bold.
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "bold-selected", "true");
				Assert.All(tabs, t => Assert.True(t.IsBold == t.IsSelected, $"'{t.Title}': selected={t.IsSelected}, bold={t.IsBold}."));
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "bold-selected", "false");
				Assert.All(tabs, t => Assert.False(t.IsBold, $"'{t.Title}' stayed bold."));

				// A least width wider than every tab makes them all that wide.
				var wide = Math.Ceiling(natural.Values.Max()) + 40;
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "min-width", wide.ToString(System.Globalization.CultureInfo.InvariantCulture));
				Assert.All(tabs.Where(t => t.IsVisible), t => Assert.True(Math.Abs(t.Width - wide) < 0.6, $"'{t.Title}' is {t.Width} wide, not {wide}."));
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "min-width", "0");

				// A greatest width narrower than every tab trims them all to it.
				var narrow = Math.Floor(natural.Values.Min()) - 10;
				Assert.True(narrow > 20, $"The narrowest tab is only {natural.Values.Min()} wide.");
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "max-width", narrow.ToString(System.Globalization.CultureInfo.InvariantCulture));
				Assert.All(tabs.Where(t => t.IsVisible), t => Assert.True(Math.Abs(t.Width - narrow) < 0.6, $"'{t.Title}' is {t.Width} wide, not {narrow}."));

				// A list on a side is not limited: every tab is as wide as the list.
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Left");
				Assert.Single(tabs.Select(t => Math.Round(t.Width, 1)).Distinct());
				Assert.True(tabs[0].Width > narrow + 0.6, $"The listed tabs are still limited to {narrow}: {tabs[0].Width}.");

				// Without limits the tabs are as wide as they were.
				await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Top");
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "max-width", "Infinity");
				Assert.All(tabs.Where(t => t.IsVisible), t => Assert.True(Math.Abs(t.Width - natural[t.Title]) < 0.6, $"'{t.Title}' is {t.Width} wide, was {natural[t.Title]}."));
			}
			finally
			{
				// The other tests expect the theme the app starts with.
				await client.InvokeAsync("avd.switch-theme", "ArcDark");
				await client.InvokeAsync("avd.document-tabs.set-option", "placement", "Top");
				await client.InvokeAsync("avd.document-tabs.set-option", "close-button", "true");
				await client.InvokeAsync("avd.document-tabs.set-option", "bold-selected", "false");
				await client.InvokeAsync("avd.document-tabs.set-option", "min-width", "0");
				await client.InvokeAsync("avd.document-tabs.set-option", "max-width", "Infinity");
			}

			await AssertAppAliveAsync(client);
		}

		/// <summary>
		/// Tabs made so wide that only one fits: the selected tab, which was the last one, is brought to
		/// the front by the layout itself instead of staying hidden until something else lays the tabs out.
		/// </summary>
		[Fact]
		public async Task SelectedTab_StaysInView_WhenAMinimumWidthHidesTheOthers()
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			try
			{
				// Select one of the documents just added. Earlier tests may have left more of that title, so
				// the test goes by whichever tab is selected afterwards; it only must not be the first one.
				await client.InvokeAsync("avd.document.activate", "Test2");
				Tab[] tabs = null;
				await WaitUntilAsync(
					async () =>
					{
						tabs = await TabsAsync(client, "avd.document-tabs.query");
						return tabs.Count(t => t.IsSelected && t.IsVisible) == 1
							&& tabs.Any(t => t.IsVisible && t.X < tabs.Single(s => s.IsSelected && s.IsVisible).X - 0.5);
					},
					TimeSpan.FromSeconds(5),
					"No tab after the first one became the selected, visible tab.");
				var selected = tabs.Single(t => t.IsSelected && t.IsVisible);

				// More than half of the pane: one tab fits, the second does not.
				var wide = Math.Floor(selected.PaneWidth * 0.6);
				await client.InvokeAsync("avd.document-tabs.set-option", "min-width", wide.ToString(System.Globalization.CultureInfo.InvariantCulture));
				Tab[] narrowed = null;
				await WaitUntilAsync(
					async () =>
					{
						narrowed = await TabsAsync(client, "avd.document-tabs.query");
						return narrowed.Any(t => t.IsSelected && t.IsVisible);
					},
					TimeSpan.FromSeconds(5),
					"The selected tab stayed hidden.");
				var shown = Assert.Single(narrowed, t => t.IsVisible);
				Assert.True(shown.IsSelected && shown.Title == selected.Title, $"The tab in view is '{shown.Title}', selected={shown.IsSelected}; '{selected.Title}' was selected.");
			}
			finally
			{
				await client.InvokeAsync("avd.document-tabs.set-option", "min-width", "0");
			}

			await AssertAppAliveAsync(client);
		}

		private static async Task<Tab[]> TabsAsync(DevFlowClient client, string action, params string[] args)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync(action, args));
			return ReadArray(document.RootElement, "tabs")
				.Select(t => new Tab(
					ReadString(t, "title"),
					ReadBool(t, "isSelected"),
					ReadBool(t, "isBold"),
					ReadBool(t, "closeButtonVisible"),
					ReadBool(t, "isVisible"),
					t.GetProperty("x").GetDouble(),
					t.GetProperty("width").GetDouble(),
					t.GetProperty("paneWidth").GetDouble()))
				.ToArray();
		}

		private sealed record Tab(string Title, bool IsSelected, bool IsBold, bool CloseButtonVisible, bool IsVisible, double X, double Width, double PaneWidth);
	}
}
