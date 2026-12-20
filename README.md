# SkyCD Tags

First-party SkyCD feature plugin for reusable catalog tags. Manage tag definitions, assign or remove tags from catalog items, edit assignments in Properties, and search or navigate to tagged items.

Definitions and assignments are stored in the catalog's `skycd.tag_definitions` and `skycd.catalog_tag_ids` properties. Metadata tags supplied by media plugins remain separate. The host migrates legacy tag definition documents and assignment lists independently of this plugin.

Requires the SkyCD host with SDK 3.0.0-alpha.117 support.
