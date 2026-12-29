# Hosihikari.PluginManager

[English](README.md) | [简体中文](README.zh_hans.md)

The **core** of the Hosihikari framework: it discovers plugin packages, loads them in dependency
order, puts each one in its own collectible ALC, drives its lifecycle, and — when any step fails —
takes down only that plugin.

The plugin contract lives in another repository and two packages:
[`Hosihikari.Plugin.Abstractions`](https://www.nuget.org/packages/Hosihikari.Plugin.Abstractions) and
[`Hosihikari.Plugin.Models`](https://www.nuget.org/packages/Hosihikari.Plugin.Models).

## What is in this repository

| | |
|---|---|
| `src/` | The core: discovery, dependency graph, the assembly loader, lifecycle, failure isolation |
| `tools/Pack/` | The packaging tool: assembles plugin packages and rejects the rules whose failure would otherwise surface far from their cause |
| `test/Foo`, `test/Bar` | Two test plugins — and the packaging tool's first two users |
| `host/` | The assertion host: a plain .NET console, **touching no BDS, no Shim, no carrier** |

## Running it

```
dotnet run --project host/Hosihikari.PluginManager.Host.csproj -c Release
```

It runs the whole assertion list and exits non-zero if any of them fails. **`-c Release` is
required** — a Debug build keeps local variable references alive and makes the unload verification
fail spuriously.

That command is what CI runs. CI checks out the contract and the McMaster fork beside this
repository, so it builds against their sources; a standalone checkout gets the contract from
nuget.org the same way an external plugin author does.

## How the contract is obtained

The projects under `src/`, `test/`, and `testing/` pick between two references automatically,
depending on whether the sibling checkout exists. The contract spans two packages,
`Hosihikari.Plugin.Abstractions` and `Hosihikari.Plugin.Models`:

- **Both repositories side by side** → `ProjectReference`. Changing the contract needs no repack.
- **This repository alone** (standalone clones and external consumers) → `PackageReference` version
  ranges (for example `[2.0.2,3.0.0)`), resolved from nuget.org.

The RID-first native library probe uses the McMaster fork; check that out as a sibling too (CI does).

## Options and status

The constructor overload accepts `PluginManagerOptions`. `HookTimeout`, `UnloadVerificationTimeout`,
and `ComponentStopTimeout` each default to 30 seconds; a finite value must be positive and no more
than about 49.7 days, and `Timeout.InfiniteTimeSpan` turns that timer off. `OwnsPluginSet` defaults
to `false`; `Reload` is available only when it is `true`.

An `UnloadVerificationTimeout` timeout is a failed unload: the report says so, and the slot stays
`Detached`, so `Plugins` keeps returning it. A hook timeout only stops waiting for the hook: an
`OnDisable`/`OnUnload` timeout lets unloading continue (and the slot can still be removed), while an
`OnEnable` timeout leaves the plugin loaded but disabled. A component stop timeout is reported and
process shutdown continues.

```csharp
var options = new PluginManagerOptions
{
    UnloadVerificationTimeout = TimeSpan.FromSeconds(60),
};

var manager = new PluginManager(
    pluginsRoot, dataRoot, configRoot, reportFault,
    carrierServices, onRemoved, options);
```

`Plugins` returns a read-only snapshot of every slot, including `Detached` ones;
`TryGetPlugin(name, out var info)` reads one by name. `PluginInfo` carries `Name`, `Version`,
`Loader`, `State`, `Enabled`, `IsLoader`, and `Dependencies`.

The host supplies `loggerFactory`:

```csharp
var log = loggerFactory.CreateLogger("PluginManager");

foreach (var info in manager.Plugins)
{
    log.LogInformation(
        "{Name} {Version} loader={Loader} state={State} enabled={Enabled}",
        info.Name, info.Version, info.Loader, info.State, info.Enabled);
}
```

## As a release archive

A `v*` tag builds the tar+gzip `hosihikari-core-<version>.sei` and attaches it to the GitHub release. The
archive extracts at the server root (`tar -xzf <archive>.sei -C <server root>`) and places the managed core under `plugins/hosihikari/`.
Install the native Shim variant for the carrier alongside it; the HostingShim release notes list
the compatible core line, and the native and managed sides check `HostingContractVersion` at
startup.

For a source deployment, `bash ./pack.sh <version>` builds the same archive locally.

## What is not here

- **The Shim** — the native layer that hosts the CLR inside the BDS process — is its own repository.
- **The out-of-process bridge** — RpcLoader is an official loader; it runs plugins in child processes
  instead of AOT-compiling source to IL. The core knows the `IPluginLoader` contract and nothing about
  the child process beyond it.
- **Any BDS-specific capability** — worlds, entities, commands and game events are outside the
  framework's capability surface.

## Licence

LGPL-3.0-or-later, see [LICENSE.md](LICENSE.md).
