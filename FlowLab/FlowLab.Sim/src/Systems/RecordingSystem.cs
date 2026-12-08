// FlowLab.Core - RecordingSystem.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Numerics;
using FlowLab.Core;
using FlowLab.Core.Configs;
using FlowLab.Core.Recordings;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.ArchetypeEcs.Entities;
using MonoKit.Game.ArchetypeEcs.Systems;

namespace FlowLab.Sim.Systems;

public class RecordingSystem(
    SimConfig config,
    RecordingWriter recordingWriter,
    float recordInterval
) : IUpdateSystem
{
    private readonly HashSet<Entity> _known = [];
    private readonly List<(Entity Entity, float RestDensity)> _newcomers = [];
    private readonly List<Entity> _registry = []; // slot order: boundary first, fluid in detection order
    private readonly TimedUpdater _timedUpdater = new() { Interval = recordInterval };
    private Vector3[] _frameBuffer = [];

    public void Initialize(World world)
    {
        _timedUpdater.TimedAction = () => RecordFrame(world);
    }

    public void Update(double elapsedMs, World world)
    {
        _timedUpdater.Update(config.DeltaT);
    }

    public void Dispose()
    {
        _timedUpdater.Dispose();
        GC.SuppressFinalize(this);
    }

    private void RecordFrame(World world)
    {
        var kinematicsColumn = world.GetComponentColumn<Components.Kinematics>();

        DetectNewcomers(world);

        if (_frameBuffer.Length != _registry.Count)
            Array.Resize(ref _frameBuffer, _registry.Count);
        for (var i = 0; i < _registry.Count; i++)
            _frameBuffer[i] = kinematicsColumn.GetRef(_registry[i]).Position;

        recordingWriter.RecordFrame(_frameBuffer, BuildSpawnGroups(kinematicsColumn));
    }

    private void DetectNewcomers(World world)
    {
        _newcomers.Clear();

        var sawFluid = false;

        world.ForEach(
            (Entity e, ref Components.Kinematics _, ref Tags.BoundaryTag _) =>
            {
                if (_known.Contains(e))
                    return;
                if (sawFluid)
                    throw new InvalidOperationException(
                        "Boundary particle added after fluids; boundary count must stay fixed."
                    );
                _known.Add(e);
                _registry.Add(e);
            }
        );

        world.ForEach(
            (
                Entity e,
                ref Components.Kinematics _,
                ref Components.Properties properties,
                ref Tags.FluidTag _
            ) =>
            {
                sawFluid = true;
                if (!_known.Add(e))
                    return;
                _registry.Add(e);
                _newcomers.Add((e, properties.RestDensity));
            }
        );
    }

    private SpawnGroup[]? BuildSpawnGroups(ComponentColumn<Components.Kinematics> kinematicsColumn)
    {
        if (_newcomers.Count == 0)
            return null;

        var groups = new Dictionary<float, List<Vector3>>();
        foreach (var (entity, restDensity) in _newcomers)
        {
            ref var kinematics = ref kinematicsColumn.GetRef(entity);
            if (!groups.TryGetValue(restDensity, out var positions))
                groups[restDensity] = positions = [];
            positions.Add(kinematics.Position);
        }

        return [.. groups.Select(group => new SpawnGroup(group.Key, group.Value.ToArray()))];
    }
}
