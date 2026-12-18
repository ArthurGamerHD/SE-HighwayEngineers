# Agent notes

## Building

- The MDK2 build (`dotnet build` of `HighwayEngineer/HighwayEngineer.csproj`) does not work inside a sandbox:
  the MDK mod packager runs as part of every build and writes the packed mod to the game's Mods folder,
  which the sandbox does not allow, so the build ends with "MDK could not package the project".
  Run the build outside the sandbox. A sandboxed build still compiles, so its compiler warnings and
  errors are real, but the packed mod is not deployed.
- A build deploys to (and overwrites) the mod in the game's Mods folder.
