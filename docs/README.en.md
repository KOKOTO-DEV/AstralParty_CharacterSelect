# Astral Party Character Select 1.4.0

1.4.0 vs 1.3.2: total-score ranking, personal per-character play-history tie-break (the saved statistic used for preferred-character ordering, not lobby button clicks), three directional essential-synergy rules (Lin ↔ Fanny, Fen → Yume), 11 new collaboration combinations, Anomalous Library recommendations expanded from four to nine. Only old shipped rule/map defaults are migrated; custom values and exclusions are preserved. Reviewed the other 11 co-op maps, including two new tournament presets; existing exclusions and custom values are retained. Profile global/hero settings use measured text fitting, with 12 UI units of inset per side and a maximum font size of 22. The Korean Magic Academy map name (마법학원, 마법 학원, 마법학교, 마법 학교) now resolves to the same existing preset (82012).

This BepInEx 6 IL2CPP plugin adds character tags, sorting, random picks, and team recommendations to the international Steam edition.

Default seats and roles are applied once on the first co-op pick screen with a new configuration. This requires an owned co-op level 6 character. Komachi, Fen, and Megas also require confirmed potential awakening. Existing settings and manual edits are retained.

**Character search**  Type part of a name in the box left of P1 and press Enter to select a character. Press Enter again to cycle through matches. Click the box again to select the entire query. The pointer stays in place. Use the Confirm button in game to lock in your pick.

## Installation and settings

Launch the game once with BepInEx, exit, then merge the ZIP's BepInEx folder into the game directory. Keep one copy of the plugin DLL. Edit BepInEx/config/astral-party.character-select.cfg with the game closed. Set Language to Auto, Korean, English, Japanese, SimplifiedChinese, or TraditionalChinese. Auto checks the displayed game text, including Korean patches. Configuration keys are stable and comments are in Korean. Custom labels retain the wording you enter.

Set character tags and edit the 62 default combinations in character details. Edit the 12 map presets from the map encyclopedia. Sort cycles through Default, Seat, Role, Custom, and Manual. CustomOrder accepts tag keys or names (for example P1, Card, P2, Support). ManualOrder accepts character IDs. Empty or invalid custom and manual modes are skipped. Tag and Random buttons cycle through unpicked characters first, then attempt the remaining characters. Final confirmation uses the game's button.

## Team Pick

- Essential synergy: directional rules in `RequiredSynergies` (default `121>102;113>123;102>121`). Each distinct unmet dependency covered by an eligible candidate adds 3 points, without absolute priority. Leave empty to disable.
- Candidates must have a tag and be eligible. Map discouragement does not remove candidates. An active or potential combination, map recommendation, matching seat, or preferred seat role qualifies. Fixed-seat combinations require the matching seat.
- Add 2 points per active combination and 1 per potential combination (each counted once), +3 for map recommendations, -3 for map discouragement (legacy Excluded key), +1 for matching seat, and +2 for the preferred role (Support for P1/P2, Dealer for P3/P4). Both bonuses stack; opposite roles are not penalized. Dual-role heroes receive at most +2 role points. Discouragement wins if both map lists contain the same character. Sort all candidates by total score, including essential synergy. Ties: unpicked first, higher saved per-character play history (the statistic used for preferred-character ordering, not lobby button clicks), then original list order. If any tied candidate lacks statistics, keep that group’s list order.
- 11 new Manosaba combinations are added once on update, preserving existing custom combinations and settings.
- Press Team Pick to calculate. Each further click cycles through the ranks while the team is unchanged. A teammate changing character never automatically replaces your pick. The next click starts with a fresh ranking.
- Emergency Pick is off by default. Open character details → Global Settings → Emergency Pick to enable it, choose a target of 1–4 players per role, and toggle Dealer, Support, Card, and Tank. Support is selected initially. Use Hero Settings to include or exclude that character as a candidate. On crossing five seconds, the plugin checks once and picks an eligible character that best reduces the combined role shortage. It retains an existing manual pick made without Team Pick. Emergency ties on role shortage are resolved by map score, then randomly.
- Set RecommendationDiagnostics to true to log team and candidate character IDs when clicking Team Pick. It defaults to false.
