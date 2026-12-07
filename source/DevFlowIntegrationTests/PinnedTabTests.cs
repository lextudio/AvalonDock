using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// Pinned document tabs, driven through the commands the tab's context menu ("Pin Tab", "Unpin Tab",
	/// "Close All But Pinned") and its pin button run.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class PinnedTabTests : PortedTestAppTestBase
	{
		public PinnedTabTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Fact]
		public async Task TogglePin_KeepsPinnedTabsInFront()
		{
			using var client = await TryConnectAsync();
			var initial = await AddDocumentsAsync(client);
			var last = initial[^1];
			var first = initial[0];

			// Pinning the last tab brings it in front of every other tab.
			var layout = await TogglePinAsync(client, last);
			Assert.Equal(new[] { last }.Concat(initial.Where(t => t != last)), DocumentTitles(layout));
			Assert.Equal(new[] { last }, PinnedTitles(layout));

			// A second pinned tab goes behind the first one, not in front of it.
			var second = initial[1];
			layout = await TogglePinAsync(client, second);
			Assert.Equal(new[] { last, second }, DocumentTitles(layout).Take(2));
			Assert.Equal(new[] { last, second }, PinnedTitles(layout));

			// Unpinning puts the tab at the front of the unpinned ones, behind the tab still pinned.
			layout = await TogglePinAsync(client, last);
			Assert.Equal(new[] { second, last }, DocumentTitles(layout).Take(2));
			Assert.Equal(new[] { second }, PinnedTitles(layout));
			Assert.Contains(first, DocumentTitles(layout));

			await AssertAppAliveAsync(client);
		}

		[Fact]
		public async Task PinnedState_SurvivesSerialization()
		{
			using var client = await TryConnectAsync();
			await AddDocumentsAsync(client);

			// A document the XAML layout declares: it has a ContentId, so restoring a layout brings it
			// back. The documents added at run time have none and are dropped by a restore.
			const string pinned = "Document 2";

			Assert.DoesNotContain("IsPinned", await client.InvokeAsync("avd.layout.serialize"));

			await TogglePinAsync(client, pinned);
			var xml = await client.InvokeAsync("avd.layout.serialize");
			Assert.Contains("IsPinned", xml);

			// Unpin, then restore the layout that was saved while the tab was pinned.
			var layout = await TogglePinAsync(client, pinned);
			Assert.Empty(PinnedTitles(layout));

			await client.InvokeAsync("avd.layout.restore", xml);
			await WaitUntilAsync(
				async () => PinnedTitles(await QueryLayoutAsync(client)).SequenceEqual(new[] { pinned }),
				TimeSpan.FromSeconds(5),
				"Restoring the saved layout did not bring the pinned tab back.");

			Assert.Equal(pinned, DocumentTitles(await QueryLayoutAsync(client))[0]);
			await AssertAppAliveAsync(client);
		}

		[Fact]
		public async Task CloseAllButPinned_KeepsOnlyPinnedTabs()
		{
			using var client = await TryConnectAsync();
			using (JsonDocument.Parse(await client.InvokeAsync("avd.dialogs.answer", "yes")))
			{
			}

			var initial = await AddDocumentsAsync(client);
			var pinned = initial[1];
			await TogglePinAsync(client, pinned);

			await client.InvokeAsync("avd.document.close-all-but-pinned", pinned);
			await WaitUntilAsync(
				async () => DocumentTitles(await QueryLayoutAsync(client)).SequenceEqual(new[] { pinned }),
				TimeSpan.FromSeconds(5),
				"'Close All But Pinned' did not leave exactly the pinned tab open.");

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
			Assert.Empty(PinnedTitles(layout));
			return DocumentTitles(layout);
		}

		private static async Task<JsonElement> TogglePinAsync(DevFlowClient client, string title)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync("avd.document.toggle-pin", title));
			return document.RootElement.Clone();
		}

		private static string[] PinnedTitles(JsonElement layout)
			=> ReadArray(layout, "documents").Where(d => ReadBool(d, "isPinned")).Select(d => ReadString(d, "title")).ToArray();
	}
}
