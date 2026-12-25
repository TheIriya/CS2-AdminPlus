# AdminPlus 1.0.10

- Updated `css_goto` and `css_bring` to use the relevant player's current position.
- Fixed group `css_bring` selectors such as `@all` rejecting the command invoker.
- Updated `css_hrespawn` to respawn targets at the invoking admin's position and apply the relocation during spawn handling. Server-console calls fall back to the target's last death position.
- Updated hrespawn command descriptions and translations.
- Added a path-filtered GitHub Actions workflow that builds the Release configuration when source, project, language, or workflow files change.
