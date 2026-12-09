using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace AvalonDock.DevFlowIntegrationTests
{
	/// <summary>
	/// The VS2013 theme keys <c>DockingFrameBackground</c> and <c>ResizerBackground</c>: they look like
	/// <c>Background</c> until a host overrides them, and each one changes only its own surface.
	/// </summary>
	[Collection("DevFlow")]
	public sealed class Vs2013ChromeBrushTests : PortedTestAppTestBase
	{
		private const string Transparent = "#00FFFFFF";

		public Vs2013ChromeBrushTests(TestAppFixture fixture)
			: base(fixture)
		{
		}

		[Theory]
		[InlineData("VS2013Dark")]
		[InlineData("VS2013Light")]
		[InlineData("VS2013Blue")]
		public async Task FrameAndResizers_FollowTheirOwnKeys(string theme)
		{
			using var client = await TryConnectAsync();
			await client.InvokeAsync("avd.switch-theme", theme);
			try
			{
				var initial = await BrushesAsync(client, string.Empty, string.Empty);
				AssertBrushes(initial, initial.Background, initial.Background);
				Assert.StartsWith("#FF", initial.Background);

				AssertBrushes(await BrushesAsync(client, "Transparent", string.Empty), Transparent, initial.Background);
				AssertBrushes(await BrushesAsync(client, "none", "Transparent"), initial.Background, Transparent);
				AssertBrushes(await BrushesAsync(client, "Transparent", "Transparent"), Transparent, Transparent);

				// An override of the host stays when the theme is replaced.
				await client.InvokeAsync("avd.switch-theme", theme == "VS2013Dark" ? "VS2013Light" : "VS2013Dark");
				AssertBrushes(await BrushesAsync(client, string.Empty, string.Empty), Transparent, Transparent);

				await client.InvokeAsync("avd.switch-theme", theme);
				AssertBrushes(await BrushesAsync(client, "none", "none"), initial.Background, initial.Background);
			}
			finally
			{
				await BrushesAsync(client, "none", "none");
				// The other tests expect the theme the app starts with.
				await client.InvokeAsync("avd.switch-theme", "ArcDark");
			}

			await AssertAppAliveAsync(client);
		}

		private static void AssertBrushes(Brushes brushes, string frame, string resizer)
		{
			Assert.Equal(frame, brushes.Frame);
			Assert.NotEmpty(brushes.Resizers);
			Assert.All(brushes.Resizers, color => Assert.Equal(resizer, color));
		}

		private static async Task<Brushes> BrushesAsync(DevFlowClient client, string frame, string resizer)
		{
			using var document = JsonDocument.Parse(await client.InvokeAsync("avd.vs2013.chrome-brushes", frame, resizer));
			var root = document.RootElement;
			return new Brushes(
				ReadString(root, "background"),
				ReadString(root, "frame"),
				ReadArray(root, "resizers").Select(color => color.GetString()).ToArray());
		}

		private sealed record Brushes(string Background, string Frame, string[] Resizers);
	}
}
