# AGENTS.md

Managed core of the Hosihikari Framework: plugin discovery, dependency ordering, isolated loading,
lifecycle, unload verification, the packer, and the author test packages.

## Repository map

- `src/` — manager, assembly loader, lifecycle, package model.
- `host/` — assertion host; runs without BDS, Shim, or a carrier.
- `tools/Pack/` — the packaging tool.
- `tools/Build/` — `Hosihikari.Plugin.Build` and the `PackPlugin` MSBuild target.
- `testing/` — `Hosihikari.Testing` and its smoke host.
- `test/` — fixture plugins used by the assertions and packer tests.
- `.github/workflows/verify.yml` — the checks CI runs.

## Build and verify

```bash
dotnet run --project host/Hosihikari.PluginManager.Host.csproj -c Release
bash tools/Build/smoke.sh
dotnet run --project testing/Hosihikari.Testing.Smoke/Hosihikari.Testing.Smoke.csproj -c Release
bash ./pack.sh 0.0.0-check
```

`-c Release` is required: a Debug build keeps local references alive and makes unload verification
fail. CI places `PluginAbstractions` and `DotNetCorePlugins` beside this checkout;
do the same when changing the contract or native probing.

## Invariants

- Public names follow FX-0040. 1.x changes are additive (FX-0041) and carry no Reload verb; v2
  adds `Reload` for the self-hosted set only (FX-0062) and still never cascades unload.
- Unload timeout is a failed unload and leaves the slot `Detached` (FX-0042).
- Carrier components read the manager through `PluginManagerAccessor`, registered in
  `CarrierStartup` and bound by the manager constructor; it is cleared on stop and rebound on
  provider swap (FX-0068). `OwnsPluginSet` and `PluginsRoot` are the read-only facts a component
  needs; the accessor never outlives a start.
- Operator-facing messages (logs, load reports, unload reasons) come from `src/Resources/CoreStrings.resx`
  (neutral English) and `CoreStrings.zh.resx`; exception messages are English (FX-0050).
- On release, keep the tar+gzip `hosihikari-core-<version>.sei` name, `src/Hosihikari.PluginManager.csproj`
  version, and core dependency ranges in sync; the release workflow checks the csproj version
  against the tag only in its NuGet job. The archive extracts at the server root and writes
  `plugins/hosihikari/`. `Hosihikari.Plugin.Build`, `Hosihikari.Plugin.Pack`, and
  `Hosihikari.Testing` are versioned independently. The packer is also the
  `Hosihikari.Plugin.Pack` dotnet tool (`hosihikari-pack`); keep `dotnet pack` working and publish
  it with the framework release (FX-0049).
- Do not commit `artifacts/`, `bin/`, or `obj/`.

## Context

- Design decisions and terminology are kept by maintainers outside the public repositories; ask for
  the relevant decision when changing lifecycle or public API.
- [Documentation](https://hoshi.srcz.one/) — user-facing guides.
- Public default branches are protected. Work on a branch, open a pull request, and squash merge.
