using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// <c>DockingManager.DocumentTabListSort</c> and <c>GroupDocumentTabList</c>: the order and the group
	/// headers of the document tabs listed on a side, measured on the arranged tab items. The pane's own
	/// order, which the tabs above the documents use, is not changed.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class DocumentTabListOrderTests : PortedTestAppTestBase
	{
		public DocumentTabListOrderTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Theory]
		[InlineData("VS2013Dark")]
		[InlineData("Generic")]
		public async Task List_IsSortedByTitle_AndGroupedUnderHeaders(string theme)
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.switch-theme", theme);
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			// The tabs above the documents are in the pane's order, from left to right.
			var paneOrder = (await QueryAsync(client, "avd.document-tabs.query")).Tabs.OrderBy(t => t.X).Select(t => t.Title).ToArray();
			Assert.True(paneOrder.Length >= 4, $"Only {paneOrder.Length} tabs were found.");
			var byTitle = paneOrder.OrderBy(t => t, StringComparer.CurrentCultureIgnoreCase).ToArray();
			try
			{
				// A list on the left keeps the pane's order until it is sorted.
				var list = await QueryAsync(client, "avd.document-tabs.set-option", "placement", "Left");
				Assert.Equal(paneOrder, TopToBottom(list));
				Assert.Empty(list.Headers);

				// Listed from last to first title in the pane, so sorting has something to do.
				var reversed = byTitle.Reverse().ToArray();
				for (var i = 0; i < reversed.Length; i++)
					await client.InvokeAsync("avd.document.set-tab-group", reversed[i], i % 2 == 0 ? "Beta" : "Alpha");

				list = await QueryAsync(client, "avd.document-tabs.set-option", "list-sort", "Alphabetical");
				Assert.Equal(byTitle, TopToBottom(list));
				Assert.Empty(list.Headers);

				// Grouped: Alpha before Beta, each under its header, the tabs of a group by title.
				list = await QueryAsync(client, "avd.document-tabs.set-option", "list-group", "true");
				Assert.Equal(new[] { "Alpha", "Beta" }, list.Headers.Select(h => h.Name));
				var alpha = byTitle.Where(t => list.Tabs.Single(tab => tab.Title == t).Group == "Alpha").ToArray();
				var beta = byTitle.Where(t => list.Tabs.Single(tab => tab.Title == t).Group == "Beta").ToArray();
				Assert.Equal(alpha.Concat(beta), TopToBottom(list));
				var firstBeta = list.Tabs.Single(t => t.Title == beta[0]);
				var lastAlpha = list.Tabs.Single(t => t.Title == alpha[^1]);
				Assert.True(list.Headers[0].Y < list.Tabs.Single(t => t.Title == alpha[0]).Y, "The Alpha header is not above its tabs.");
				Assert.True(list.Headers[1].Y >= lastAlpha.Y + lastAlpha.Height - 0.5 && list.Headers[1].Y + list.Headers[1].Height <= firstBeta.Y + 0.5,
					$"The Beta header at {list.Headers[1].Y} is not between '{lastAlpha.Title}' and '{firstBeta.Title}'.");

				// A tab without a group comes first, without a header.
				list = await QueryAsync(client, "avd.document.set-tab-group", beta[0], "none");
				Assert.Equal(beta[0], TopToBottom(list)[0]);
				Assert.True(list.Tabs.Single(t => t.Title == beta[0]).Y < list.Headers[0].Y, "The ungrouped tab is not above the first header.");

				// Above the documents the tabs are in the pane's order again, and no header is left.
				await QueryAsync(client, "avd.document-tabs.set-option", "placement", "Top");
				var row = await QueryAsync(client, "avd.document-tabs.query");
				Assert.Equal(paneOrder, row.Tabs.OrderBy(t => t.X).Select(t => t.Title));
				Assert.Empty(row.Headers);
			}
			finally
			{
				// The other tests expect the theme the app starts with.
				await client.InvokeAsync("avd.switch-theme", "ArcDark");
				await client.InvokeAsync("avd.document-tabs.set-option", "placement", "Top");
				await client.InvokeAsync("avd.document-tabs.set-option", "list-sort", "None");
				await client.InvokeAsync("avd.document-tabs.set-option", "list-group", "false");
				foreach (var title in paneOrder)
					await client.InvokeAsync("avd.document.set-tab-group", title, "none");
			}

			await AssertAppAliveAsync(client);
		}

		private static string[] TopToBottom(Query query) => query.Tabs.Where(t => t.IsVisible).OrderBy(t => t.Y).Select(t => t.Title).ToArray();

		private static async Task<Query> QueryAsync(DevFlowClient client, string action, params string[] args)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync(action, args));
			var tabs = ReadArray(document.RootElement, "tabs")
				.Select(t => new Tab(
					ReadString(t, "title"),
					ReadString(t, "tabGroup"),
					ReadBool(t, "isVisible"),
					t.GetProperty("x").GetDouble(),
					t.GetProperty("y").GetDouble(),
					t.GetProperty("height").GetDouble()))
				.ToArray();
			var headers = ReadArray(document.RootElement, "groupHeaders")
				.Select(h => new Header(ReadString(h, "name"), h.GetProperty("y").GetDouble(), h.GetProperty("height").GetDouble()))
				.OrderBy(h => h.Y)
				.ToArray();
			return new Query(tabs, headers);
		}

		private sealed record Tab(string Title, string Group, bool IsVisible, double X, double Y, double Height);

		private sealed record Header(string Name, double Y, double Height);

		private sealed record Query(Tab[] Tabs, Header[] Headers);
	}
}
