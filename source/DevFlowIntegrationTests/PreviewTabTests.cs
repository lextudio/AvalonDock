using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// The preview document tab, driven through <c>LayoutItem.IsPreview</c> and the command the tab's
	/// context menu ("Keep Tab Open") and its button run.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class PreviewTabTests : PortedTestAppTestBase
	{
		public PreviewTabTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Fact]
		public async Task Preview_GoesBehindTheOtherTabsAndIsReplacedByTheNextPreview()
		{
			using var client = await TryConnectAsync();
			using (JsonDocument.Parse(await client.InvokeAsync("avd.dialogs.answer", "yes")))
			{
			}

			var initial = await AddDocumentsAsync(client);
			var first = initial[0];
			var second = initial[1];

			// The preview tab goes behind every other tab.
			var layout = await InvokeAsync(client, "avd.document.set-preview", first);
			Assert.Equal(initial.Where(t => t != first).Append(first), DocumentTitles(layout));
			Assert.Equal(new[] { first }, PreviewTitles(layout));

			// The next preview takes its place: the previous one is closed, not kept.
			await client.InvokeAsync("avd.document.set-preview", second);
			await WaitUntilAsync(
				async () => !DocumentTitles(await QueryLayoutAsync(client)).Contains(first),
				TimeSpan.FromSeconds(5),
				"The previous preview tab was not closed when another tab became the preview.");

			layout = await QueryLayoutAsync(client);
			Assert.Equal(new[] { second }, PreviewTitles(layout));
			Assert.Equal(second, DocumentTitles(layout)[^1]);
			Assert.Equal(initial.Length - 1, DocumentTitles(layout).Length);

			await AssertAppAliveAsync(client);
		}

		[Fact]
		public async Task KeepOpen_TurnsThePreviewIntoAnOrdinaryTab()
		{
			using var client = await TryConnectAsync();
			var initial = await AddDocumentsAsync(client);
			var first = initial[0];
			var second = initial[1];

			await InvokeAsync(client, "avd.document.set-preview", first);
			var layout = await InvokeAsync(client, "avd.document.keep-open", first);
			Assert.Empty(PreviewTitles(layout));

			// A kept tab is no longer replaced by the next preview.
			layout = await InvokeAsync(client, "avd.document.set-preview", second);
			Assert.Equal(new[] { second }, PreviewTitles(layout));
			Assert.Contains(first, DocumentTitles(layout));
			Assert.Equal(initial.Length, DocumentTitles(layout).Length);

			await AssertAppAliveAsync(client);
		}

		[Fact]
		public async Task Pinning_KeepsThePreviewOpen()
		{
			using var client = await TryConnectAsync();
			var initial = await AddDocumentsAsync(client);
			var last = initial[^1];

			await InvokeAsync(client, "avd.document.set-preview", last);
			var layout = await InvokeAsync(client, "avd.document.toggle-pin", last);

			Assert.Empty(PreviewTitles(layout));
			Assert.Equal(last, DocumentTitles(layout)[0]);
			Assert.Contains(ReadArray(layout, "documents"), d => ReadString(d, "title") == last && ReadBool(d, "isPinned"));

			await AssertAppAliveAsync(client);
		}

		private async Task<string[]> AddDocumentsAsync(DevFlowClient client)
		{
			await client.InvokeAsync("avd.document.add-two");
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).Length >= 4,
				TimeSpan.FromSeconds(5),
				"The two extra documents were not added.");

			var layout = await QueryLayoutAsync(client);
			Assert.Empty(PreviewTitles(layout));
			return DocumentTitles(layout);
		}

		private static async Task<JsonElement> InvokeAsync(DevFlowClient client, string action, string title)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync(action, title));
			return document.RootElement.Clone();
		}

		private static string[] PreviewTitles(JsonElement layout)
			=> ReadArray(layout, "documents").Where(d => ReadBool(d, "isPreview")).Select(d => ReadString(d, "title")).ToArray();
	}
}
