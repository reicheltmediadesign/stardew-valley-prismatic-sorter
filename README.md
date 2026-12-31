# Prismatic Sorter

![A prismatic chest sorting items into every direction](assets/banner.png)

A Stardew Valley mod (SMAPI) that adds a craftable chest coloured like a prismatic shard.
Put items in, and the chest slowly sorts them into the other chests around it -- the ones in the same
room, or the ones standing out on the farm -- about 1.5 items per second, pulsing like a working
machine while it does.

## Features

- **Placed in farm buildings** -- farmhouse, cellar, greenhouse, sheds, barns, coops, cabins --
  **or outdoors on the farm**, where it sorts into the chests standing there. Ginger Island's farm counts too.
- **Range**: by default the whole room or the whole farm. A tile range can be set in the config if a
  sorter should only serve the chests around it.
- **Two matching modes, switchable per chest** via a button in the chest menu:
  - *Exact items only* (default): an item only moves into a chest that already holds that exact item.
  - *Items and categories*: it may also go into a chest holding other items of the same category.
- **Anything that fits nowhere stays put**, so nothing gets lost.
- **A chest the sorters never touch**, for co-op partners who do not have the mod: paint a chest in
  the colour set in the config, or give it a name containing `NO_PS`. Nothing is ever moved into it,
  so items dropped there stay where they are. `ps_info` lists the colour number of every chest around you.
- **Visible work**: the chest pulses, its lid stays open, and each item flies over to its chest.
- Configurable through [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) (optional).

## Recipe

50 wood + 5 iridium bars + 1 prismatic shard. The recipe is known from the start; the materials are the gate.

## Requirements

- Stardew Valley 1.6.15
- SMAPI 4.0.0 or later

In multiplayer only the host sorts. Every player should install the mod, otherwise the chest
shows up as an error item for them.

## Building from source

```
dotnet build src/PrismaticSorter.csproj -c Debug
```

[ModBuildConfig](https://github.com/Pathoschild/SMAPI/blob/develop/docs/technical/mod-package.md)
deploys the build into the game Mods folder and writes a release zip. If the game is not found
automatically -- for instance because another Stardew install without SMAPI comes first --
create `src/PrismaticSorter.csproj.user`:

```xml
<Project>
  <PropertyGroup>
    <GamePath>C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley</GamePath>
  </PropertyGroup>
</Project>
```

## Releases

Bump the version in `src/manifest.json` and `src/PrismaticSorter.csproj`, build the
release zip locally, then push a tag without a `v` prefix:

```
dotnet build src/PrismaticSorter.csproj -c Release
git tag 1.0.0
git push --follow-tags
```

The workflow checks that the tag matches both version fields and opens a draft release. The mod itself
cannot be built on CI -- ModBuildConfig needs the game assemblies -- so attach
`src/bin/Release/net6.0/PrismaticSorter <version>.zip` to that draft before publishing it.

## Console commands

| Command | Purpose |
|---|---|
| `ps_give [count]` | Put a Prismatic Sorter in your inventory. |
| `ps_info` | Show the current location, whether placement is allowed, and the tracked chests. |
| `ps_step` | Move one item in every sorting chest in this location, ignoring the timer. |
| `ps_dump_texture [scale]` | Save the generated spritesheet as a PNG for inspection. |
| `ps_convert_all` | Turn every sorting chest back into a plain wooden chest, e.g. before uninstalling. |

## Notes

The chest spritesheet is not shipped as an image. It is built at runtime from the vanilla chest
sprite: every pixel keeps its original brightness, so the shading and the outlines survive, while its
hue is taken from the colour gradient of the prismatic shard sprite. That way the chest keeps matching
whichever texture pack is installed.

## License

MIT, see [LICENSE](LICENSE).
