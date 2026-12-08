// FlowLab.Sim - Program.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Diagnostics;
using System.Text.Json;
using FlowLab.Core;
using FlowLab.Core.Configs;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Recordings;
using FlowLab.Core.Scenes;
using FlowLab.Core.Systems;
using FlowLab.Sim.Systems;
using MonoKit.Game.ArchetypeEcs;
using Spectre.Console;

namespace FlowLab.Sim;

internal static class Program
{
    private const float DefaultParticleSize = 1f;

    private static int Main(string[] args)
    {
        if (args.Length > 2)
        {
            AnsiConsole.MarkupLine("[red]Usage:[/] FlowLab.Sim [scene-name] [config.json]");
            return 1;
        }

        var pathService = DataPaths.PathService;
        var meshManager = new MeshManager(pathService.GetPath(DataPaths.Models)).LoadContent();
        var library = new SceneLibrary(pathService.GetPath(DataPaths.Scenes), meshManager);

        var sceneName = args.Length > 0 ? args[0] : SelectScene(library);
        if (sceneName is null)
            return 1;

        var entry = library.Entries.FirstOrDefault(candidate =>
            string.Equals(candidate.Data.Name, sceneName, StringComparison.OrdinalIgnoreCase)
        );
        if (entry is null)
        {
            AnsiConsole.MarkupLine(
                $"[red]Scene '[/]{Markup.Escape(sceneName)}[red]' not found in "
                    + Markup.Escape(pathService.GetPath(DataPaths.Scenes))
                    + "[/]."
            );
            PrintAvailableScenes(library);
            return 1;
        }

        var scene = entry.Data;

        var config = LoadConfig(args.Length > 1 ? ExpandPath(args[1]) : null);

        AnsiConsole.MarkupLineInterpolated(
            $"[bold]{Markup.Escape(scene.Name)}[/] [dim]({scene.ObjectsCount} objects)[/]"
        );
        AnsiConsole.MarkupLineInterpolated(
            $"[dim]particle size {config.MaxParticleSize} · time step {config.DeltaT} s[/]"
        );
        if (!entry.AllMeshesResolved)
            AnsiConsole.MarkupLineInterpolated(
                $"[red]missing meshes: {Markup.Escape(string.Join(", ", entry.MissingMeshIds))}[/]"
            );

        var sampled = new SceneBaker(meshManager).Bake(scene, config.MaxParticleSize);

        var particleCount =
            sampled.Fluids.Values.Sum(group => group.Length)
            + sampled.StaticBoundaryParticles.Length;
        AnsiConsole.MarkupLineInterpolated($"[dim]particles: {particleCount}[/]");
        foreach (var (restDensity, positions) in sampled.Fluids)
            AnsiConsole.MarkupLineInterpolated(
                $"[dim]  fluid @ rest density {restDensity}: {positions.Length}[/]"
            );
        AnsiConsole.MarkupLineInterpolated(
            $"[dim]  static boundary: {sampled.StaticBoundaryParticles.Length}[/]"
        );

        var recordingPath = pathService.GetFilePath(
            DataPaths.Recordings,
            $"{SanitizeFileName(scene.Name)}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.flrec"
        );
        var recordingWriter = new RecordingWriter();
        recordingWriter.Begin(
            recordingPath,
            scene.Name,
            config.MaxParticleSize,
            1,
            sampled.StaticBoundaryParticles.Length
        );

        using var world = new WorldBuilder()
            .AddSystem(new CachingAndDensitySystem(config))
            .AddSystem(new NonPressureSystem(config))
            .AddSystem(new WcPressureSystem(config))
            .AddSystem(new PressureAccelerationSystem(config))
            .AddSystem(new MovementSystem(config))
            .AddSystem(new RecordingSystem(config, recordingWriter, 0.01f))
            .Build();

        new SampledSceneReader(world).Read(sampled, config.MaxParticleSize);

        // Registered after scene selection: Ctrl+C during the picker keeps its
        // default process-terminating behaviour.
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cts.Cancel();
        };

        var (steps, simTime) = RunSimulation(cts, world, config);

        recordingWriter.End();

        AnsiConsole.Write(
            new Table()
                .RoundedBorder()
                .HideHeaders()
                .AddColumns("", "")
                .AddRow("[dim]simulated[/]", $"{simTime:F2} s in {steps} steps")
                .AddRow("[dim]recording[/]", Path.GetFileName(recordingPath))
        );
        return 0;
    }

    private static (long Steps, double SimTime) RunSimulation(
        CancellationTokenSource cts,
        World world,
        SimConfig config
    )
    {
        AnsiConsole.MarkupLine("[dim]Simulating... Ctrl+C to stop.[/]");

        var stopwatch = Stopwatch.StartNew();
        long windowSteps = 0;
        long totalSteps = 0;
        double simTime = 0;

        // Live rendering needs an interactive terminal; fall back to plain lines
        // when output is redirected (e.g. piping into a log file).
        if (!AnsiConsole.Profile.Capabilities.Interactive)
        {
            var lastReport = stopwatch.ElapsedMilliseconds;
            while (!cts.IsCancellationRequested)
            {
                world.Update(config.DeltaT * 1000.0);
                windowSteps++;
                totalSteps++;
                simTime += config.DeltaT;

                if (stopwatch.ElapsedMilliseconds - lastReport < 10_000)
                    continue;
                Console.WriteLine(
                    $"steps: {totalSteps}, sim time: {simTime:F2}s, "
                        + $"{windowSteps / ((stopwatch.ElapsedMilliseconds - lastReport) / 1000.0):F0} steps/s"
                );
                lastReport = stopwatch.ElapsedMilliseconds;
                windowSteps = 0;
            }

            return (totalSteps, simTime);
        }

        var table = new Table().HideHeaders().NoBorder().AddColumns("", "");
        table.AddRow("[dim]steps[/]", "0");
        table.AddRow("[dim]sim time[/]", "0.00 s");
        table.AddRow("[dim]speed[/]", "0 steps/s");

        AnsiConsole
            .Live(table)
            .Start(ctx =>
            {
                while (!cts.IsCancellationRequested)
                {
                    world.Update(config.DeltaT * 1000.0);
                    windowSteps++;
                    totalSteps++;
                    simTime += config.DeltaT;

                    if (stopwatch.ElapsedMilliseconds < 1000)
                        continue;

                    table.UpdateCell(0, 1, new Markup($"{totalSteps}"));
                    table.UpdateCell(1, 1, new Markup($"{simTime:F2} s"));
                    table.UpdateCell(
                        2,
                        1,
                        new Markup($"{windowSteps / stopwatch.Elapsed.TotalSeconds:F0} steps/s")
                    );
                    ctx.Refresh();

                    stopwatch.Restart();
                    windowSteps = 0;
                }
            });

        return (totalSteps, simTime);
    }

    /// <summary>Interactive scene picker; returns the chosen scene name or null on abort.</summary>
    private static string? SelectScene(SceneLibrary library)
    {
        if (library.Entries.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[red]No scenes found. Save one from the FlowLab editor first.[/]"
            );
            return null;
        }

        // Arrow-key prompt needs an interactive terminal; fall back to a
        // numbered list when output is redirected.
        if (!AnsiConsole.Profile.Capabilities.Interactive)
        {
            PrintAvailableScenes(library);
            while (true)
            {
                Console.Write("Select scene (number, empty to abort): ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (
                    int.TryParse(input.Trim(), out var index)
                    && index >= 1
                    && index <= library.Entries.Count
                )
                    return library.Entries[index - 1].Data.Name;

                AnsiConsole.MarkupLine("[red]Invalid selection.[/]");
            }
        }

        var prompt = new SelectionPrompt<SceneLibrary.Entry>
        {
            Title = "Select a scene",
            PageSize = 10,
        };
        prompt.Converter = entry =>
        {
            var name = Markup.Escape(entry.Data.Name);
            return entry.AllMeshesResolved
                ? $"{name} [dim]({entry.Data.ObjectsCount} objects)[/]"
                : $"{name} [red](missing: {Markup.Escape(string.Join(", ", entry.MissingMeshIds))})[/]";
        };
        prompt.AddChoices(library.Entries);

        return AnsiConsole.Prompt(prompt).Data.Name;
    }

    private static void PrintAvailableScenes(SceneLibrary library)
    {
        AnsiConsole.MarkupLine("[dim]Available scenes:[/]");
        foreach (var entry in library.Entries)
        {
            var name = Markup.Escape(entry.Data.Name);
            if (entry.AllMeshesResolved)
                AnsiConsole.MarkupLineInterpolated(
                    $"  [dim]-[/] {name} [dim]({entry.Data.ObjectsCount} objects)[/]"
                );
            else
                AnsiConsole.MarkupLineInterpolated(
                    $"  [dim]-[/] {name} [red](missing: {Markup.Escape(string.Join(", ", entry.MissingMeshIds))})[/]"
                );
        }
    }

    private static string SanitizeFileName(string name)
    {
        var sanitized = string.Join(
            "_",
            name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)
        );
        return sanitized.Length > 0 ? sanitized : "untitled";
    }

    private static string ExpandPath(string path)
    {
        if (path != "~" && !path.StartsWith("~/"))
            return path;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return path == "~" ? home : Path.Combine(home, path[2..]);
    }

    private static SimConfig LoadConfig(string? path)
    {
        if (path is null)
            return new SimConfig(DefaultParticleSize);

        var config = JsonSerializer.Deserialize<SimConfig>(File.ReadAllText(path));
        return config is { MaxParticleSize: > 0 } ? config : new SimConfig(DefaultParticleSize);
    }
}
