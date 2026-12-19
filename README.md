# GB3 Save Editor (portable)

A port of [MugenAttack/GB3SaveEditor](https://github.com/MugenAttack/GB3SaveEditor)
(Windows-only WinForms tool) to a shared cross-platform codebase with two frontends:

- **Linux AppImage** — desktop app (Avalonia UI, self-contained .NET; no install needed)
- **Web app** — Blazor WebAssembly; runs 100% client-side, works offline after first load

Both frontends use **the same C# save-format engine** (`src/GB3SaveEditor.Core`), so any
format fix or new field is implemented once and both builds pick it up.

## What it edits

Gundam Breaker 3 save files for **PS Vita / PS4** (already-decrypted `save.bin` —
use Save Manager on Vita or Save Wizard/Brainstormer on PS4 to dump it first,
same as the original tool). Edits a save file in place:

- Credits, Experience, Rank (rank capped at 999 like the original)
- The 6 plastic counters (Plastic low/mid/high, HP plastic low/mid/high)
- All parts: ID, weapon DPS, slot, label, level (1–30), rarity,
  10 ability IDs + 10 ability values
- Bulk "apply level/rarity to all parts"

The save's cube section (offset `0xC10BC`) is untouched — the original tool never used it.

## Build & run

```bash
# desktop → AppImage (needs Docker; host OS doesn't matter)
docker build -f build/appimage/Dockerfile --target export --output dist .
chmod +x dist/GB3SaveEditor-x86_64.AppImage
./dist/GB3SaveEditor-x86_64.AppImage

# desktop app dev run (needs .NET 10 SDK)
dotnet run --project src/GB3SaveEditor.App

# web dev run (needs .NET 10 SDK)
dotnet run --project src/GB3SaveEditor.Web   # opens https://localhost:5XXXX

# web production build → static files in src/GB3SaveEditor.Web/bin/Release/net10.0/publish
dotnet publish src/GB3SaveEditor.Web -c Release

# core format engine tests
dotnet test
```

The AppImage Docker build also runs a headless smoke test of the app under Xvfb
(`GB3_SMOKE=1`) on every build and fails if it can't initialize.

On machines where `docker build` misbehaves, the same pipeline is available as
plain `docker run` steps: `build/appimage/build_on_windows_host.bat` (publish
container → package container), with `run_publish.sh` / `run_package.sh`.

Deploy the published web app to any static host (GitHub Pages, nginx, `dotnet serve`).
No server logic, no uploads — file editing happens in the browser only.

## Layout

- `src/GB3SaveEditor.Core/` — netstandard2.1 save-format engine (offsets, `Part`, load/save)
- `src/GB3SaveEditor.App/` — Avalonia desktop UI → AppImage
- `src/GB3SaveEditor.Web/` — Blazor WebAssembly UI
- `tests/GB3SaveEditor.Core.Tests/` — xunit round-trip tests for the engine
- `build/appimage/` — AppRun, desktop entry, icon, Dockerfile
