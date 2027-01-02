# OpenCiv3 Headless Profiling Runner (`ProfileSim`)

Lightweight headless simulation runner for CPU sampling flamegraphs using `dotnet-trace` + [speedscope.app](https://www.speedscope.app/).

## Setup

Install `dotnet-trace` once:

```bash
dotnet tool install -g dotnet-trace
```

## Capture a CPU Flamegraph

Build in `Release` mode and collect a Speedscope trace (defaults: `100` turns, `100x100` map, `8` civs, seed `424242`):

```bash
dotnet build -c Release tools/ProfileSim/ProfileSim.csproj
dotnet-trace collect --format Speedscope -o profile.nettrace -- dotnet tools/ProfileSim/bin/Release/net8.0/ProfileSim.dll 100 100 8 424242
```

Open the generated `profile.speedscope.json` in [speedscope.app](https://www.speedscope.app/) (100% local in-browser) to inspect **Time Order**, **Left Heavy**, and **Sandwich (Top Methods)** views.

## Profiling the Live Godot Game

You can also attach `dotnet-trace` directly to a running OpenCiv3 Godot process:

```bash
dotnet-trace ps
dotnet-trace collect --process-id <PID> --format Speedscope -o godot_profile.nettrace
```
