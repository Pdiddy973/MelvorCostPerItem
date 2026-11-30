# Cost per Item

A mod for Melvor Idle 2 that shows what each input item is worth. Under the Input table of Smithing, Crafting, Fletching, Runecrafting, Beastcrafting, Cooking and Herblore it adds one line per input, for example "Per Runite Bar: 65 XP · 167 gold" for a Rune Platebody, which takes 5 bars for 325 XP and sells for 835 gold.

![Cost per Item under the Input table: Per Runite Bar 65.1 XP · 167 gold for a Rune Platebody, and a line for each input of a Basic Wizard Hat and a Silver Topaz Ring](docs/nexus-main.png)

Requires [Melvor Mod Loader](https://github.com/falorfrozen-cmd/MelvorModLoader) 0.1.3 or newer.

## Install

1. Install Melvor Mod Loader.
2. Download `CostPerItem-<version>.zip` from [Releases](https://github.com/Pdiddy973/MelvorCostPerItem/releases) or [Nexus Mods](https://www.nexusmods.com/melvoridle2/mods/79).
3. Extract it into the game folder (Steam > right-click Melvor Idle 2 > Manage > Browse local files). The mod ends up in `mods\CostPerItem\CostPerItem.dll`.

To uninstall, delete `mods\CostPerItem`.

<details>
<summary>How it works</summary>

For each input item the mod takes the XP one creation gives and the sale value of what one creation makes, and divides both by how many of that item one creation uses. A recipe with two inputs, such as a ring that takes a Silver Bar and a Sapphire, gets a line for each.

- The XP is the one the panel shows, with your current bonuses.
- The sale value counts every item one creation makes (a set of arrows, for example). When a recipe can make different products by chance, such as perfect cooks, each counts by its chance.
- Coin and other currency costs get no line. Preservation, doubling and failed cooks are left out, so the numbers are for one successful creation.

When a creation takes more than one action, a last line gives its time, for example "Craft time: 20s" for a Rune Platebody (10 hammer steps of 2 seconds). In Herblore it is the preparing, heating, stirring and bottling times added up the way the game counts them. Crafts of one action, such as Cooking, get no time line, since the panel already shows it. Skipped steps are left out.

The lines update when you pick another recipe or your bonuses change.

</details>

<details>
<summary>Translations</summary>

The mod's own texts can be shown in other languages; item and skill names always come from the game. A language is a file in `lang/` next to the mod, named by its code (`de.json`, `pt-BR.json`). The mod uses the game's language when it has a file for it, and English otherwise. To pick another language, put its code in a file `language.txt` next to the mod, for example `mods\CostPerItem\language.txt` holding `de`.

To add or fix a language, copy [`lang/en.json`](lang/en.json) and translate the text on the right of each line, keeping `{0}`, `{1}` and the like. A line you leave out shows in English. Then [open a translation issue](https://github.com/Pdiddy973/MelvorCostPerItem/issues/new?template=translation.yml) with the file, or a pull request that adds it to `lang/`.

For developers: every text shown in the game goes through `Lang.T("...")`. After adding or changing one, run `python3 .github/check-lang.py --update` to rewrite `lang/en.json`. The Build workflow runs the same check without `--update` and fails when a file is out of date or a translation is broken.

</details>

<details>
<summary>Build from source</summary>

Needs the game, Melvor Mod Loader and the .NET 10 SDK.

```powershell
dotnet build -c Release
```

The DLL goes straight to `<game>\mods\CostPerItem\`. If the game is in another Steam library, add `-p:GameDir="D:\SteamLibrary\steamapps\common\Melvor Idle 2"`. Close the game first, because it locks the DLL.

To make a release zip in `dist\`:

```powershell
powershell -File package.ps1
```

Without the game installed (Linux, macOS or GitHub Actions), build against the stand-in assemblies in `refs/`. They hold only the names the mod uses, with no game code, and give the same DLL:

```bash
bash refs/build-refs.sh
dotnet build -c Release -p:GameDir="$PWD/refs/game" -p:OutputPath="$PWD/build/"
```

</details>

<details>
<summary>Making a release</summary>

1. Set `<Version>` in `CostPerItem.csproj` and add the changes to `CHANGELOG.md`.
2. Publish a GitHub release with the tag `v<version>`, for example `v1.0.0`. Leave the title and description empty: the title becomes the tag, and the description is filled with the `CHANGELOG.md` lines for that version.

The Build workflow then builds the mod and attaches `CostPerItem-<version>.zip` to the release. It stops with an error if the tag and `<Version>` don't match.

It also uploads the zip to Nexus Mods as a new version of the main file, archives the previous version, sets the mod's version and adds the `CHANGELOG.md` lines for that version. That part needs a one-time setup in the repository's Settings > Secrets and variables > Actions:

- Secret `NEXUSMODS_API_KEY`: a key from [Nexus Mods API keys](https://www.nexusmods.com/settings/api-keys).
- Variable `NEXUS_MOD_ID`: the Mod ID shown under "Advanced" in the mod page's Files tab. It is a long number, not the short one in the page's address.
- Variable `NEXUS_FILE_ID`: the main file's ID, shown under "Advanced" in the mod page's Files tab.

Without `NEXUS_FILE_ID` the Nexus upload is skipped.

</details>

<details>
<summary>After a game update</summary>

The mod reads a few private parts of the game's selected recipe panel. If a game update renames them, the mod shows nothing (and writes one line to `MelvorModLoader.log` if something fails), so the game keeps working. Open an issue if that happens.

</details>

## Made with Claude

This mod was written with the help of Claude, Anthropic's AI assistant, and tested in game by Pdiddy973.

## License

MIT. Not affiliated with Games by Malcs or Jagex; includes none of the game's files.
