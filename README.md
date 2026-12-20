[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Feature.Tags?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Feature.Tags?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.Tags/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Feature.Tags/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.Tags/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Feature.Tags/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Feature.Tags/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Tags

Tags organizes your catalog with reusable labels such as *Favorites*, *Family photos* or *To review*. Assign any number of tags to files or folders, see them in the **Tags** details column, and use the **Tags** search field in Advanced Search to find matching entries. The tag manager shows how many items use each label and lets you rename, merge or delete tags.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Tags" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Feature.Tags.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Feature.Tags/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of `lib/` into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The plugin requires a SkyCD host with SDK 3.0.0-alpha.117 support.

## Usage

1. Open a writable catalog and choose **Tools → Manage tags**. Type a name and press **New tag**.
2. Select one or more items, then choose **Tags → Assign tags** from the context menu. Select the labels to add and press **OK**. Choose **Tags → Remove tags** to remove selected labels, or edit the checkboxes on an item's **Properties → Tags** tab.
3. Enable the **Tags** details column to see the labels assigned to each item. Filter by Tags in Advanced Search.
4. In **Manage tags**, choose a tag and press **Show items** to list its assignments. Select an entry and choose **Open result** to select it in the catalog.
5. Rename a tag to change its label everywhere. Merge tags to consolidate their assignments. **Delete tag** asks for confirmation before removing the label and its assignments.

Tag definitions and assignments live in the catalog. Save in a format that preserves catalog and item properties to carry your tags to another machine. Manually assigned catalog tags are independent of metadata tags extracted from files.

## License

[BSD-2-Clause](LICENSE). The bundled [CommunityToolkit.Mvvm](third-party-licenses/CommunityToolkit.Mvvm/License.md) library retains its MIT license and [third-party notices](third-party-licenses/CommunityToolkit.Mvvm/ThirdPartyNotices.txt).

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Feature.Tags/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: .NET 10 SDK and access to the SkyCD GitHub Packages feed for dependencies.
- Build and test: `dotnet build SkyCD.slnx -c Release` and `dotnet test SkyCD.slnx -c Release --no-build`.
