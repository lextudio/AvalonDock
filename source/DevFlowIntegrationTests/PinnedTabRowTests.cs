using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// <c>DockingManager.DocumentPinnedTabsInSeparateRow</c>: the pinned document tabs get rows of their
	/// own above the other tabs, measured on the arranged tab items.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class PinnedTabRowTests : PortedTestAppTestBase
	{
		public PinnedTabRowTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Fact]
		public async Task PinnedTabs_GetARowOfTheirOwn_OnlyWhileTheOptionIsOn()
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			var pinned = DocumentTitles(await QueryLayoutAsync(client))[^1];
			await client.InvokeAsync("avd.document.toggle-pin", pinned);

			// Off (the default): one row, the pinned tab in front.
			var tabs = await TabsAsync(client, "avd.document-tabs.query");
			Assert.Single(tabs.Select(t => t.Y).Distinct());
			Assert.Equal(pinned, tabs.OrderBy(t => t.X).First().Title);

			// On: the pinned tab is alone on the first row and every other tab is below it.
			tabs = await TabsAsync(client, "avd.document-tabs.set-option", "pinned-separate-row", "true");
			var pinnedTab = Assert.Single(tabs, t => t.IsPinned);
			Assert.Equal(pinned, pinnedTab.Title);
			var others = tabs.Where(t => !t.IsPinned).ToArray();
			Assert.All(others, t => Assert.True(t.Y >= pinnedTab.Y + pinnedTab.Height - 0.5, $"'{t.Title}' at y={t.Y} is not below the pinned row ending at {pinnedTab.Y + pinnedTab.Height}."));
			Assert.Single(others.Select(t => t.Y).Distinct());
			Assert.Equal(0.0, others.Min(t => t.X), 1);
			Assert.All(tabs, t => Assert.True(t.IsVisible, $"'{t.Title}' is hidden."));

			// Unpinning the only pinned tab leaves nothing to separate: one row again.
			await client.InvokeAsync("avd.document.toggle-pin", pinned);
			tabs = await TabsAsync(client, "avd.document-tabs.query");
			Assert.Single(tabs.Select(t => t.Y).Distinct());

			// Pin again, then turn the option off: back to one row with the pinned tab in front.
			await client.InvokeAsync("avd.document.toggle-pin", pinned);
			tabs = await TabsAsync(client, "avd.document-tabs.set-option", "pinned-separate-row", "false");
			Assert.Single(tabs.Select(t => t.Y).Distinct());
			Assert.Equal(pinned, tabs.OrderBy(t => t.X).First().Title);

			await AssertAppAliveAsync(client);
		}

		private static async Task<Tab[]> TabsAsync(DevFlowClient client, string action, params string[] args)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync(action, args));
			return ReadArray(document.RootElement, "tabs")
				.Select(t => new Tab(
					ReadString(t, "title"),
					ReadBool(t, "isPinned"),
					ReadBool(t, "isVisible"),
					t.GetProperty("x").GetDouble(),
					t.GetProperty("y").GetDouble(),
					t.GetProperty("height").GetDouble()))
				.ToArray();
		}

		private sealed record Tab(string Title, bool IsPinned, bool IsVisible, double X, double Y, double Height);
	}
}
