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
					t.GetProperty("width").GetDouble()))
				.ToArray();
		}

		private sealed record Tab(string Title, bool IsSelected, bool IsBold, bool CloseButtonVisible, bool IsVisible, double Width);
	}
}
