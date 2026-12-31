using System.Collections;
using System.Globalization;
using System.Linq;
using AvalonDock.Properties;
using NUnit.Framework;

namespace AvalonDockTest
{
	/// <summary>Every language that AvalonDock is shipped in has all of its texts, so that no menu is half English.</summary>
	[TestFixture]
	public class ResourceLanguagesTests
	{
		[TestCase("ca-ES")]
		[TestCase("cs")]
		[TestCase("de")]
		[TestCase("es")]
		[TestCase("fi")]
		[TestCase("fr")]
		[TestCase("hu")]
		[TestCase("it")]
		[TestCase("ja")]
		[TestCase("ko")]
		[TestCase("nl")]
		[TestCase("no")]
		[TestCase("pl")]
		[TestCase("pt")]
		[TestCase("ro")]
		[TestCase("ru")]
		[TestCase("sv")]
		[TestCase("tr")]
		[TestCase("zh-Hans")]
		[TestCase("zh-Hant")]
		public void EveryTextIsTranslated(string language)
		{
			var english = Resources.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, false);
			var translated = Resources.ResourceManager.GetResourceSet(new CultureInfo(language), true, false);

			Assert.That(translated, Is.Not.Null);
			var missing = english.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).Where(name => string.IsNullOrEmpty(translated.GetString(name)));
			Assert.That(missing, Is.Empty);
		}
	}
}
