# AdminPlus 1.0.9

## Highlights

- Added a complete Simplified Chinese translation and set zh-CN as the default language.
- Added adminplus_config.json with individual command and feature switches, including adminMenu, changeMap, give, and slay.
- Restricted AdminPlus action notifications to operators. Configure the recipient permission with operatorPermission.
- Added the adminMenu switch for /admin, css_admin, and css_adminmenu.
- Isolated build output under BuildOutput/ and excluded .NET intermediates from the Git source tree.

## Installation

Extract AdminPlus/AdminPlus.dll, AdminPlus/AdminPlus.deps.json, and the AdminPlus/lang/ directory from AdminPlus-1.0.9.zip into the server's csgo/addons/counterstrikesharp/plugins/ directory, then reload or restart the plugin.

The plugin creates adminplus_config.json on first load. Existing configurations continue to work. New feature switches default to enabled unless set to false.

## Requirements

- CounterStrikeSharp API 1.0.368
- .NET 8
