---
title: Installation
layout: default
parent: Getting Started
nav_order: 1
description: "Install AvalonDock via NuGet and add it to your WPF project."
---

# Installation

AvalonDock is distributed as a set of NuGet packages. The core package contains the docking framework, and theme packages are installed separately.

For the LibreWPF fork, authenticate the NuGet client to GitHub Packages. Map the
five fork package IDs to lextudio GitHub Packages and the LibreWPF runtime closure
to the OpenAvalon-published package closure before restoring. GitHub Packages
uses the lextudio owner endpoint for these packages. CI can use its built-in
`GITHUB_TOKEN`; local OpenDevelop builds use the logged-in `gh` CLI to synchronize
a local feed without writing a token into the repository:

```bash
gh auth login
```

```xml
<packageSources>
  <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  <add key="openavalon-github" value="https://nuget.pkg.github.com/lextudio/index.json" />
</packageSources>
<packageSourceMapping>
  <packageSource key="nuget.org">
    <package pattern="*" />
  </packageSource>
  <packageSource key="openavalon-github">
    <package pattern="Dirkster.AvalonDock.Core" />
    <package pattern="Dirkster.AvalonDock.OpenAvalon" />
    <package pattern="Dirkster.AvalonDock.Serializer.Xml" />
    <package pattern="Dirkster.AvalonDock.Themes.VS.OpenAvalon" />
    <package pattern="Dirkster.AvalonDock.Themes.VS2013.OpenAvalon" />
    <package pattern="OpenAvalon.*" />
  </packageSource>
</packageSourceMapping>
```

---

## Install via NuGet

### .NET CLI

```bash
dotnet add package Dirkster.AvalonDock.OpenAvalon
```

### Package Manager Console

```powershell
Install-Package Dirkster.AvalonDock.OpenAvalon
```

### PackageReference (csproj)

```xml
<PackageReference Include="Dirkster.AvalonDock.OpenAvalon" Version="5.0.7" />
```

---

## Install a Theme

AvalonDock ships with a default generic theme, but you'll likely want one of the polished built-in themes. Install the theme package for your preferred look:

```bash
# Visual Studio 2013 theme
dotnet add package Dirkster.AvalonDock.Themes.VS2013.OpenAvalon

# Visual Studio theme
dotnet add package Dirkster.AvalonDock.Themes.VS.OpenAvalon
```

---

## Optional Packages

This fork publishes five packages, all at the same version as the matching upstream AvalonDock release:

| Package | Purpose |
|:--------|:--------|
| `Dirkster.AvalonDock.OpenAvalon` | The docking framework (depends on `Dirkster.AvalonDock.Core`) |
| `Dirkster.AvalonDock.Core` | Layout model shared by the framework and the serializers |
| `Dirkster.AvalonDock.Serializer.Xml` | Save/restore layouts in XML format |
| `Dirkster.AvalonDock.Themes.VS.OpenAvalon` | Visual Studio themes built from `.vstheme` files |
| `Dirkster.AvalonDock.Themes.VS2013.OpenAvalon` | Visual Studio 2013 themes |

The JSON serializer, MVVM, CommunityToolkit and dependency-injection packages are published by upstream only.

---

## Verify Installation

After installing, add the AvalonDock namespace to your XAML:

```xml
<Window xmlns:avalonDock="https://github.com/Dirkster99/AvalonDock">
    <avalonDock:DockingManager>
        <avalonDock:LayoutRoot>
            <avalonDock:LayoutPanel>
                <avalonDock:LayoutDocumentPane />
            </avalonDock:LayoutPanel>
        </avalonDock:LayoutRoot>
    </avalonDock:DockingManager>
</Window>
```

If the project builds without errors, you're ready to go. Head to the [Quick Start]({{ site.baseurl }}{% link getting-started/quick-start.md %}) guide to build your first layout.

---

## Target Framework Compatibility

| Framework | Supported |
|:----------|:----------|
| .NET 10 (`net10.0`) | ✅ |

{: .note }
The OpenAvalon packages are built for `net10.0` only, with `OpenAvalon.Sdk`, and depend on `OpenAvalon.Wpf`; they restore and run on Windows, macOS and Linux. Use the upstream `Dirkster.AvalonDock*` packages from nuget.org for .NET 9 or .NET Framework 4.8.
