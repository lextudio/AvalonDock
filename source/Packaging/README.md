# LeXtudio.Docking: AvalonDock for OpenAvalon

LeXtudio's build of [AvalonDock](https://github.com/Dirkster99/AvalonDock), the WPF docking layout by Dirkster99 and
contributors, for [OpenAvalon](https://github.com/lextudio/openavalon), the WPF implementation that runs on Windows,
macOS and Linux.

This is not an official package of the AvalonDock project. For programs on Microsoft's WPF use the
[Dirkster.AvalonDock](https://www.nuget.org/packages/Dirkster.AvalonDock) packages.

| Package | Contents |
|:--------|:---------|
| `LeXtudio.Docking.OpenAvalon` | The docking layout (`AvalonDock.dll`, `net10.0`) |
| `LeXtudio.Docking.Core` | Interfaces and base classes without UI (`netstandard2.0`) |
| `LeXtudio.Docking.Serializer.Xml` | Saves and restores a layout as XML (`netstandard2.0`) |
| `LeXtudio.Docking.Themes.VS.OpenAvalon` | Visual Studio 2015 and 2022 themes |
| `LeXtudio.Docking.Themes.VS2013.OpenAvalon` | Visual Studio 2013 themes |

The assemblies and namespaces have the names of the original, so its
[documentation](https://dirkster99.github.io/AvalonDock/) and XAML samples apply. Do not reference these packages and
those of `Dirkster.AvalonDock` in one program.

```xml
<Project Sdk="OpenAvalon.Sdk/12.0.0-preview.244">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="LeXtudio.Docking.OpenAvalon" Version="5.2.0-*" />
  </ItemGroup>
</Project>
```

Please report faults of this build to [lextudio/AvalonDock](https://github.com/lextudio/AvalonDock).

AvalonDock is distributed under the Microsoft Public License (Ms-PL), see `LICENSE` in the package.
