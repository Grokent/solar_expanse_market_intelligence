<p align="center">
  <img src="SolarExpanse.MarketIntelligence.png" alt="Market Intelligence — retro-futurist poster" width="512">
</p>

# Market Intelligence

A BepInEx 5 / Harmony mod for **Solar Expanse** that adds a **SPREAD** column to
the marketplace offer book, showing how far every offer is from the station's
market value at a glance.

The marketplace throws a lot at the player at once: dozens of resources, several
stations, and prices that move as companies trade. Expecting anyone to remember
what every resource is worth, and to compare each offer against that number
before it scrolls away, is busywork. Market Intelligence does that comparison
for you, so the decision is about the deal rather than about memory.

- **Red/orange ▲ 12%** — the offer is 12% **above** market value.
- **Blue ▼ 8%** — the offer is 8% **below** market value.

The arrow shape carries the direction as well as the colour, and six palettes
(including three colourblind-safe ones) are built in.

## What it adds

- A separate **SPREAD** column between **QTY** and **BUY / SELL** in the
  marketplace, so the price column stays readable.
- The same badge in the accept-offer dialog.
- A line in the resource tooltip with the station's market value and the exact
  deviation.

## How Solar Expanse prices offers

Every station keeps its own **market clearing price** (MCP) per resource. The
player's home station starts at the resource's base price; other stations scale
it by distance from the sun. Each fulfilled trade moves the MCP toward the price
that was paid, weighted by trade size.

AI companies post sell offers at or above the MCP and buy offers at or below it,
by a spread that decays over time. SPREAD shows that premium or discount
directly, using the same MCP the game's own AI and `ObjectInfo.GetPrice` use.

Because AI sell offers are always at or above market and buy offers always at or
below, the direction is predictable; the **size** of the number is what tells
you whether a deal is good.

## Palettes

Set `Display.Palette` in the config. Every palette keeps the up/down arrow
direction, so colour is never the only signal.

| Palette | Above market | Below market |
|---|---|---|
| `Default` | coral red `#FF6B6B` | blue `#5AA9FF` |
| `Deuteranopia` | amber `#F0A202` | blue `#4C6FFF` |
| `Protanopia` | orange `#E69F00` | sky blue `#56B4E9` |
| `Tritanopia` | magenta `#CC79A7` | green `#009E73` |
| `HighContrast` | white `#FFFFFF` | cyan `#00E5FF` |
| `Monochrome` | white `#FFFFFF` | grey `#A0A0A0` |
| `Custom` | `Colors.AboveMarket` | `Colors.BelowMarket` |

## Config

Start the game once with the mod installed; BepInEx then creates the file. Open
it in any text editor, change the values, save, and restart the game.

- **Windows:** `steamapps\common\Solar Expanse\BepInEx\config\jason.solarexpanse.marketintelligence.cfg`
- **Linux / Steam Deck:** `~/.local/share/Steam/steamapps/common/Solar Expanse/BepInEx/config/jason.solarexpanse.marketintelligence.cfg`

To change the colourblind palette, find `[Display]` and set `Palette` to
`Deuteranopia`, `Protanopia`, `Tritanopia`, `HighContrast`, `Monochrome` or
`Custom`. With `Custom`, the colours come from `AboveMarket` / `BelowMarket` in
the `[Colors]` section.

`BepInEx/config/jason.solarexpanse.marketintelligence.cfg`:

```ini
[General]
Enabled = true

[Display]
Column = Separate          ; Separate, Price, BuySell or Both
Palette = Default          ; Default, Deuteranopia, Protanopia, Tritanopia,
                           ; HighContrast, Monochrome or Custom
MinimumPercent = 0.5       ; hide badges below this deviation
Decimals = 0               ; 0-2
ExplainInTooltip = true

[Colors]
AboveMarket = #FF6B6B      ; used when Palette = Custom
BelowMarket = #5AA9FF      ; used when Palette = Custom
```

## Requirements

- Solar Expanse (Steam).
- **BepInEx 5** — Windows x64 build (tested with 5.4.23.6). Not compatible with
  BepInEx 6 / Bleeding Edge.

## Install

1. Close the game.
2. Install BepInEx 5 into the game folder, next to `Solar Expanse.exe`.
3. Copy the `MarketIntelligence` folder into `BepInEx/plugins/`.
4. Start the game and check `BepInEx/LogOutput.log` for:

   ```
   [Info   :Market Intelligence] Market Intelligence 1.0.0 loaded; 3 market UI patch(es) applied.
   ```

### Linux / Steam Deck (Proton)

Use the **Windows x64** BepInEx 5 build and set the launch option:

```
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

## Steam Workshop

The game's built-in uploader uses the plugin folder as the Workshop content and
looks for a preview named after the DLL:

```
SolarExpanse.MarketIntelligence.png
```

Upload from the in-game console **on the title/main-menu screen**, where the
mods controller is loaded:

```
SendToWorkshop jason.solarexpanse.marketintelligence "BepInEx"
```

For later updates, pass the Workshop ID as the third argument:

```
SendToWorkshop jason.solarexpanse.marketintelligence "BepInEx" 3851609748
```

> **The open console swallows every mouse click.** Its uploader raises an "OK"
> alert that cannot be clicked while the console is up, and every click is
> dropped (the game often plays its error beep). Close the console first with
> the **X button in its upper-left corner**, then click **OK**. Do not expect the
> console key or keyboard focus to close it; the X is the reliable way.

## Build

```bash
./build.sh
```

Requires the .NET SDK and a Solar Expanse install with BepInEx 5. The build
copies `SolarExpanse.MarketIntelligence.dll` into
`<game>/BepInEx/plugins/MarketIntelligence/`.

## Notes

- The badge is recalculated when a row is built and after a partial fill, so it
  follows the market value as trades move it.
- The offer book is the live marketplace; the old `MarketWindow` is not opened
  by the game and its price line is hardcoded to `0$`.
- Built against Solar Expanse 0.26.12.2.15 (Unity 2022.3.22f1) and BepInEx
  5.4.23.6.

## License and credits

The plugin's own code is MIT licensed (see `LICENSE`). BepInEx and Harmony are
compile-time references and are not redistributed in this repository; see
`THIRD_PARTY_NOTICES.md`.

Solar Expanse and all related content are © SpaceOps. This is an unofficial,
fan-made, AI-generated mod with no affiliation with or endorsement from
SpaceOps. All rights to the game and its assets remain with them.

Repository: <https://github.com/Grokent/solar_expanse_market_intelligence>
