# GB3SaveEditor portable port — roadmap

Goal: run the Gundam Breaker 3 save editor (PS Vita/PS4 save.bin) on Linux as an
AppImage and in the browser as a web app, from one shared codebase.

## Layout

- `src/GB3SaveEditor.Core/` — netstandard2.1 classlib. All offsets, Part model,
  load/save logic. No UI deps. Single source of truth for feature parity.
- `src/GB3SaveEditor.App/` — Avalonia UI desktop app → published self-contained
  linux-x64, wrapped as AppImage (built in Docker).
- `src/GB3SaveEditor.Web/` — Blazor WebAssembly app, references Core.
  File pick + download in browser, no server needed.
- `tests/GB3SaveEditor.Core.Tests/` — xunit tests for the Core round-trip.
- `build/appimage/` — Dockerfile + desktop entry + icon; produces the .AppImage.

## Slices

1. Core: port Part + save format constants; round-trip tests. ✔ gate: dotnet test green
2. Web: Blazor WASM editor mirroring original feature set. ✔ gate: builds, loads in browser
3. App: Avalonia desktop UI. ✔ gate: runs on this PC; linux publish succeeds
4. AppImage: Docker build + headless smoke test inside container. ✔ gate: AppRun exits 0 under xvfb smoke mode

## Out of scope

- Editing the cube section (offset 0xC10BC — unused by the original tool)
- PS4 save encryption/decryption (original edits already-decrypted save.bin)
- Server-side anything for the web app (pure client-side WASM)
