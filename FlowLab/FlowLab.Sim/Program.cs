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
using FlowLab.Core.Recording;
using FlowLab.Core.Scenes;
using FlowLab.Core.Systems;
using MonoKit.Game.ArchetypeEcs;

namespace FlowLab.Sim;

internal static class Program
{
    private const float DefaultParticleSize = 1f;

    private static int Main(string[] args)
    {
        if (args.Length > 2)
        {
            Console.Error.WriteLine("Usage: FlowLab.Sim [scene-name] [config.json]");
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
            Console.Error.WriteLine(
                $"Scene '{sceneName}' not found in {pathService.GetPath(DataPaths.Scenes)}."
            );
            PrintAvailableScenes(library);
            return 1;
        }

        var scene = entry.Data;

        var config = LoadConfig(args.Length > 1 ? ExpandPath(args[1]) : null);

        Console.WriteLine($"Scene   : {scene.Name}");
        Console.WriteLine($"Objects : {scene.ObjectsCount}");
        Console.WriteLine(
            $"Config  : particle size {config.MaxParticleSize}, time step {config.DeltaT}s"
        );

        var sampled = new SceneBaker(meshManager).Bake(scene, config.MaxParticleSize);

        var particleCount =
            sampled.Fluids.Values.Sum(group => group.Length)
            + sampled.StaticBoundaryParticles.Length;
        Console.WriteLine($"Particles: {particleCount}");
        foreach (var (restDensity, positions) in sampled.Fluids)
            Console.WriteLine($"  fluid @ rest density {restDensity}: {positions.Length}");
        Console.WriteLine($"  static boundary: {sampled.StaticBoundaryParticles.Length}");

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cts.Cancel();
        };

        var recordingWriter = new RecordingWriter();
        recordingWriter.Begin(
            "test.bin",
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
            .AddSystem(new RecordingSystem(config, recordingWriter, 1))
            .Build();

        new SampledSceneReader(world).Read(sampled, config.MaxParticleSize);

        Console.WriteLine("Simulating... Ctrl+C to stop.");
        var stopwatch = Stopwatch.StartNew();
        long steps = 0;
        double simTime = 0;

        while (!cts.IsCancellationRequested)
        {
            world.Update(config.DeltaT * 1000.0);
            steps++;
            simTime += config.DeltaT;

            if (stopwatch.ElapsedMilliseconds < 1000)
                continue;
            Console.WriteLine(
                $"steps: {steps}, sim time: {simTime:F2}s, {steps / stopwatch.Elapsed.TotalSeconds:F0} steps/s"
            );
            stopwatch.Restart();
            steps = 0;
        }

        Console.WriteLine($"Stopped after {simTime:F2}s of simulated time.");
        recordingWriter.End();
        return 0;
    }

    /// <summary>Prints the interactive scene picker; returns the chosen scene name or null on abort.</summary>
    private static string? SelectScene(SceneLibrary library)
    {
        if (library.Entries.Count == 0)
        {
            Console.Error.WriteLine("No scenes found. Save one from the FlowLab editor first.");
            return null;
        }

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

            Console.Error.WriteLine("Invalid selection.");
        }
    }

    private static void PrintAvailableScenes(SceneLibrary library)
    {
        Console.WriteLine("Available scenes:");
        for (var i = 0; i < library.Entries.Count; i++)
        {
            var entry = library.Entries[i];
            var missing = entry.AllMeshesResolved
                ? ""
                : $"  [missing meshes: {string.Join(", ", entry.MissingMeshIds)}]";
            Console.WriteLine(
                $"  {i + 1}: {entry.Data.Name} ({entry.Data.ObjectsCount} objects){missing}"
            );
        }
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
