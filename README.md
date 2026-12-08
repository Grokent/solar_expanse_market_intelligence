<p align="center">
  <img src="SolarExpanse.MarketIntelligence.png" alt="Market Intelligence — retro-futurist poster" width="512">
</p>

# Market Intelligence

A BepInEx 5 / Harmony mod for **Solar Expanse** that adds a **SPREAD** column to
the marketplace offer book and a **Suggested** price to the new-offer dialog,
showing how far every offer is from the station's market value and what to ask
for your own offer.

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
- A **Suggested: $X** line in the new-offer dialog, centered under the
  price-per-unit field. It updates when you change station, resource or side of
  the book.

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

## Suggested price

The new-offer dialog shows one suggested number, anchored to the **local
station's** market value (the same value SPREAD and the tooltip use), not to the
resource's base price:

- **Sell offer** — `max(market, min(median AI sell price, market × 1.05))`.
  It stays at or just above market, but below the median competing sell offer
  where possible.
- **Buy offer** — `min(market, max(median AI buy price, market × 0.95))`.
  It stays at or just below market, but above the median competing buy offer
  where possible.
- **No competing offers** — the local market value is suggested.

A single value is shown deliberately: a range adds decisions the player does
not need when the goal is simply a sensible starting price.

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

## Requirements

- Solar Expanse (Steam).
- **BepInEx 5** — Windows x64 build. Tested with **5.4.23.6**; 5.4.23.2 or
  newer should work.
- **Not compatible with BepInEx 6 / Bleeding Edge.** BepInEx 6 uses a different
  loader and API; these DLLs are BepInEx 5 plugins.

## Install

### Windows

1. Close the game.
2. Download `BepInEx_win_x64_5.4.23.6.zip` from the BepInEx 5 releases page.
3. Extract the **contents** into the Solar Expanse folder, next to
   `Solar Expanse.exe`. Steam: right-click Solar Expanse → Manage → Browse
   local files. You should see `winhttp.dll`, `doorstop_config.ini`, and
   `BepInEx/` in the game root.
4. Start the game once, then quit. This creates `BepInEx/LogOutput.log`.
5. Subscribe to this mod on Steam Workshop, or manually copy the
   `MarketIntelligence/` folder into `BepInEx/plugins/`.
6. Start the game and check `BepInEx/LogOutput.log` for:

   ```
   [Info   :Market Intelligence] Market Intelligence 1.1.0 loaded; 4 market UI patch(es) applied.
   ```

### Linux / Steam Deck (Proton)

The game is a Windows Unity build, so use the **Windows x64** BepInEx 5 build
even on Linux/Steam Deck. Proton also needs a DLL override so it loads
BepInEx's `winhttp.dll`.

1. Close the game.
2. Find the game folder:
   - Native Steam / Steam Deck:
     `~/.local/share/Steam/steamapps/common/Solar Expanse/`
   - Flatpak Steam:
     `~/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/Solar Expanse/`
   - Or Steam → right-click Solar Expanse → Manage → Browse local files.
3. Extract `BepInEx_win_x64_5.4.23.6.zip` **contents** into that folder, next
   to `Solar Expanse.exe`.
4. In Steam, right-click Solar Expanse → Properties → Launch Options, and set
   exactly:

   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```

   On Steam Deck Game Mode: select the game → gear icon → Properties →
   Launch Options.
5. Start the game once, then quit.
6. Subscribe to this mod on Steam Workshop, or manually copy the
   `MarketIntelligence/` folder into `BepInEx/plugins/`.
7. Start the game and check `BepInEx/LogOutput.log`.

#### Copy-paste install (optional)

> **Security warning:** These are convenience snippets. Read them before
> running, and never run shell commands from people or sites you do not trust.
> The launch-option script edits Steam's `localconfig.vdf` (it creates a
> timestamped backup). Close Solar Expanse first. The manual steps above are
> equally valid.

**Install BepInEx 5 automatically**

```bash
set -euo pipefail
GAME_DIR="${GAME_DIR:-$HOME/.local/share/Steam/steamapps/common/Solar Expanse}"
URL="https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip"
ZIP="${TMPDIR:-/tmp}/BepInEx_win_x64_5.4.23.6.zip"

test -d "$GAME_DIR" || { echo "Game folder not found: $GAME_DIR"; exit 1; }

if command -v curl >/dev/null 2>&1; then
  curl -fL --retry 2 -o "$ZIP" "$URL"
else
  wget -O "$ZIP" "$URL"
fi

echo "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755  $ZIP" | sha256sum -c -

if command -v unzip >/dev/null 2>&1; then
  unzip -qo "$ZIP" -d "$GAME_DIR"
else
  python3 -m zipfile -e "$ZIP" "$GAME_DIR"
fi

test -f "$GAME_DIR/winhttp.dll"
test -f "$GAME_DIR/BepInEx/core/BepInEx.Preloader.dll"
echo "BepInEx 5.4.23.6 installed in: $GAME_DIR"
```

For Flatpak Steam, replace the first `GAME_DIR=` line with:

```bash
GAME_DIR="$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/steamapps/common/Solar Expanse"
```

If you already have BepInEx 6 / Bleeding Edge installed, remove it first; this
snippet installs BepInEx 5 and does not convert or clean up a BepInEx 6 tree.

**Set the Proton launch option automatically**

Close Solar Expanse first. Run this in Desktop Mode. It stops Steam,
sets the launch option for app `1369700`, and starts Steam again:

```bash
# Close the game first. Graceful Steam shutdown:
steam -shutdown 2>/dev/null || true
for i in $(seq 1 30); do pgrep -x steam >/dev/null || break; sleep 1; done

# If Steam is still running, close it manually. As a last resort (may
# interrupt downloads or a running game):
# pkill -TERM -x steam

# Flatpak Steam users: uncomment the next line.
# export STEAM_USERDATA="$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/userdata"

python3 - <<'PY'
import glob, os, shutil, time

root = os.path.expanduser(os.environ.get(
    "STEAM_USERDATA", "~/.local/share/Steam/userdata"))
value = 'WINEDLLOVERRIDES="winhttp=n,b" %command%'
escaped = value.replace('\\', '\\\\').replace('"', '\\"')

def brace_delta(line):
    depth = 0
    in_quote = False
    escaped_char = False
    for ch in line:
        if escaped_char:
            escaped_char = False
            continue
        if ch == '\\':
            escaped_char = True
            continue
        if ch == '"':
            in_quote = not in_quote
            continue
        if not in_quote:
            if ch == '{':
                depth += 1
            elif ch == '}':
                depth -= 1
    return depth

def edit(path):
    with open(path, 'r', encoding='utf-8', newline='') as handle:
        lines = handle.readlines()
    eol = '\r\n' if lines and lines[0].endswith('\r\n') else '\n'
    changed = False
    i = 0
    while i < len(lines):
        if lines[i].strip() == '"1369700"':
            j = i + 1
            while j < len(lines) and not lines[j].strip():
                j += 1
            if j < len(lines) and lines[j].strip() == '{':
                depth = 0
                k = j
                while k < len(lines):
                    depth += brace_delta(lines[k])
                    if depth == 0 and k > j:
                        break
                    k += 1

                found = None
                indent = '\t\t\t\t\t'
                d = 1
                x = j + 1
                while x < k:
                    if d == 1 and lines[x].strip().startswith('"LaunchOptions"'):
                        found = x
                        break
                    if d == 1 and lines[x].strip().startswith('"'):
                        indent = lines[x][:len(lines[x]) - len(lines[x].lstrip())]
                    d += brace_delta(lines[x])
                    x += 1

                newline = indent + '"LaunchOptions"\t\t"' + escaped + '"' + eol
                if found is not None:
                    if lines[found] != newline:
                        lines[found] = newline
                        changed = True
                else:
                    lines.insert(k, newline)
                    changed = True
                    k += 1
                i = k
        i += 1

    if changed:
        backup = path + '.bak-' + time.strftime('%Y%m%d-%H%M%S')
        shutil.copy2(path, backup)
        tmp = path + '.tmp'
        with open(tmp, 'w', encoding='utf-8', newline='') as handle:
            handle.writelines(lines)
        os.replace(tmp, path)
        print('Updated', path)
        print('Backup ', backup)
    else:
        print('Already set or app block not found:', path)

for path in glob.glob(os.path.join(root, '*', 'config', 'localconfig.vdf')):
    edit(path)
PY

# Desktop Mode: start Steam again.
steam >/dev/null 2>&1 &
```

Verify the value with:

```bash
grep -h '"LaunchOptions".*winhttp' "$HOME/.local/share/Steam/userdata"/*/config/localconfig.vdf
```

If mods do not load, confirm `winhttp.dll`, `doorstop_config.ini` and
`BepInEx/` are in the game root, confirm the launch option is spelled exactly,
and remove any BepInEx 6 / Bleeding Edge installation.

## Config

Start the game once with the mod installed; BepInEx then creates the file. Open
it in any text editor, change the values, save, and restart the game.

- **Windows:** `steamapps\common\Solar Expanse\BepInEx\config\jason.solarexpanse.marketintelligence.cfg`
- **Linux / Steam Deck:** `~/.local/share/Steam/steamapps/common/Solar Expanse/BepInEx/config/jason.solarexpanse.marketintelligence.cfg`

To change the colourblind palette, find `[Display]` and set `Palette` to
`Deuteranopia`, `Protanopia`, `Tritanopia`, `HighContrast`, `Monochrome` or
`Custom`. With `Custom`, the colours come from `AboveMarket` / `BelowMarket` in
the `[Colors]` section.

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

## Build

```bash
./build.sh
```

Requires the .NET SDK and a Solar Expanse install with BepInEx 5. The build
copies `SolarExpanse.MarketIntelligence.dll` into
`<game>/BepInEx/plugins/MarketIntelligence/`.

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

## Workshop description

The in-game uploader only writes `Version: 1.0.0` and ignores descriptions on
existing items, so the Steam Workshop description is maintained by hand. The
paste-ready BBCode is in [`workshop_description.txt`](workshop_description.txt).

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
