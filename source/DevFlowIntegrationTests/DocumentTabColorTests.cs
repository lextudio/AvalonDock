using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// <c>LayoutContent.TabColor</c>, set through <c>LayoutItem.TabColor</c> as a host does: the themes that
	/// support it tint a tab that is not selected and draw a stripe along the tab - on its top edge in the
	/// rows above the documents, on its left edge in a list on a side.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class DocumentTabColorTests : PortedTestAppTestBase
	{
		public DocumentTabColorTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Theory]
		[InlineData("VS2013Dark")]
		[InlineData("Generic")]
		public async Task TabColor_IsDrawnAsATintAndAStripe(string theme)
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.switch-theme", theme);
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			var tabs = await TabsAsync(client, "avd.document-tabs.query");
			var selected = Assert.Single(tabs, t => t.IsSelected).Title;
			var other = tabs.First(t => !t.IsSelected).Title;
			try
			{
				// Without a color nothing is drawn.
				Assert.All(tabs, t => Assert.False(t.Tint || t.TopStripe || t.SideStripe, $"'{t.Title}' has a color mark without a color."));

				// A tab that is not selected: tint and top stripe, in the color that was set.
				tabs = await TabsAsync(client, "avd.document.set-tab-color", other, "#FF2E8B57");
				var colored = tabs.Single(t => t.Title == other);
				Assert.Equal("#FF2E8B57", colored.Color);
				Assert.Equal("#FF2E8B57", colored.Drawn);
				Assert.True(colored.Tint && colored.TopStripe && !colored.SideStripe, $"Unselected tab: tint={colored.Tint}, top={colored.TopStripe}, side={colored.SideStripe}.");
				Assert.All(tabs.Where(t => t.Title != other), t => Assert.False(t.Tint || t.TopStripe || t.SideStripe, $"'{t.Title}' took another tab's color."));

				// The selected tab keeps its own background: the stripe only.
				tabs = await TabsAsync(client, "avd.document.set-tab-color", selected, "#FFB8860B");
				colored = tabs.Single(t => t.Title == selected);
				Assert.True(!colored.Tint && colored.TopStripe && !colored.SideStripe, $"Selected tab: tint={colored.Tint}, top={colored.TopStripe}, side={colored.SideStripe}.");

				// In a list on a side the stripe is on the tab's left edge.
				tabs = await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Left");
				colored = tabs.Single(t => t.Title == other);
				Assert.True(colored.Tint && !colored.TopStripe && colored.SideStripe, $"Listed tab: tint={colored.Tint}, top={colored.TopStripe}, side={colored.SideStripe}.");
				await TabsAsync(client, "avd.document-tabs.set-option", "placement", "Top");

				// Clearing the color removes the marks.
				tabs = await TabsAsync(client, "avd.document.set-tab-color", other, "none");
				colored = tabs.Single(t => t.Title == other);
				Assert.Equal(string.Empty, colored.Color);
				Assert.False(colored.Tint || colored.TopStripe || colored.SideStripe, "The marks stayed after the color was cleared.");
			}
			finally
			{
				// The other tests expect the theme the app starts with.
				await client.InvokeAsync("avd.switch-theme", "ArcDark");
				await client.InvokeAsync("avd.document-tabs.set-option", "placement", "Top");
				await client.InvokeAsync("avd.document.set-tab-color", other, "none");
				await client.InvokeAsync("avd.document.set-tab-color", selected, "none");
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
					ReadString(t, "tabColor"),
					ReadString(t, "tabColorDrawn"),
					ReadBool(t, "tabColorTint"),
					ReadBool(t, "tabColorTopStripe"),
					ReadBool(t, "tabColorSideStripe")))
				.ToArray();
		}

		private sealed record Tab(string Title, bool IsSelected, string Color, string Drawn, bool Tint, bool TopStripe, bool SideStripe);
	}
}
