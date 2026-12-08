// FlowLab.Core - PlaybackSystem.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development with Mistral Vibe Code; all output
// reviewed and adapted by the author.

using FlowLab.Core.Recordings;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.ArchetypeEcs.Entities;
using MonoKit.Game.ArchetypeEcs.Systems;

namespace FlowLab.Core.Systems;

public class PlaybackSystem : IUpdateSystem, IDisposable
{
    private readonly Action<List<object>>? _configureComponents;
    private readonly float _particleSize;
    private readonly Recording _recording;
    private readonly List<Entity> _slots = [];
    private double _elapsedMs;
    private ParticleFactory? _factory;
    private bool _started;
    private World? _world;

    public PlaybackSystem(
        Recording recording,
        float particleSize,
        Action<List<object>>? configureComponents = null
    )
    {
        _recording = recording;
        _particleSize = particleSize;
        _configureComponents = configureComponents;
    }

    public RecordingHeader Header => _recording.Header;

    public int Frame => _started ? _recording.CurrentFrame : -1;

    public int ParticleCount => _slots.Count;

    public bool IsPlaying { get; private set; }

    public bool IsFinished { get; private set; }

    public void Initialize(World world)
    {
        _world = world;
        _factory = new ParticleFactory(world);
    }

    public void Update(double elapsedMs, World world)
    {
        if (!IsPlaying || IsFinished || !_started)
            return;

        _elapsedMs += elapsedMs;
        var frameMs = _recording.Header.RecordInterval * 10.0;
        // RecordInterval is a float; tolerate its rounding when converted to double.
        const double epsilon = 1e-4;
        while (_elapsedMs >= frameMs - epsilon)
        {
            _elapsedMs = Math.Max(0, _elapsedMs - frameMs);
            if (_recording.ReadNext())
            {
                ApplyFrame();
            }
            else
            {
                IsPlaying = false;
                IsFinished = true;
                return;
            }
        }
    }

    public void Dispose()
    {
        Clear();
        _recording.Dispose();
    }

    public void Play()
    {
        if (_world is null || _factory is null)
            throw new InvalidOperationException("Playback system was not initialized.");
        if (IsPlaying)
            return;
        if (!_started || IsFinished)
            Restart();
        IsPlaying = true;
    }

    public void Pause()
    {
        IsPlaying = false;
    }

    public void SeekTo(int frameIndex)
    {
        if (_world is null || _factory is null)
            throw new InvalidOperationException("Playback system was not initialized.");
        _recording.SeekFrame(frameIndex);
        ApplyFrame();
        _started = true;
        IsFinished = false;
    }

    public void Stop()
    {
        IsPlaying = false;
        Clear();
    }

    private void Restart()
    {
        Clear();
        _recording.SeekFrame(0);
        ApplyFrame();
        _started = true;
        _elapsedMs = 0;
    }

    private void Clear()
    {
        if (_world is not null)
            foreach (var entity in _slots)
                _world.DestroyEntity(entity);
        _slots.Clear();
        _started = false;
        IsFinished = false;
        _elapsedMs = 0;
    }

    private void ApplyFrame()
    {
        var world = _world!;
        var positions = _recording.Positions;
        var total = positions.Length;
        var boundaryCount = _recording.Header.BoundaryCount;

        if (total < _slots.Count)
            throw new InvalidDataException(
                $"Recording frame holds {total} particles but {_slots.Count} are alive; the recording shrinks."
            );

        var kinematicsColumn = world.GetComponentColumn<Components.Kinematics>();

        // Existing particles: positions in slot order (recording layout).
        for (var i = 0; i < _slots.Count; i++)
            kinematicsColumn.GetRef(_slots[i]).Position = positions[i];

        // New particles are always the tail of the position array.
        for (var i = _slots.Count; i < total; i++)
        {
            var isBoundary = i < boundaryCount;
            var type = isBoundary ? ParticleType.StaticBoundary : ParticleType.Fluid;
            var restDensity = isBoundary ? 0 : _recording.FluidDensities[i - boundaryCount];
            var components = _factory!.GetComponents(
                type,
                positions[i],
                _particleSize,
                restDensity
            );
            _configureComponents?.Invoke(components);
            _slots.Add(_factory.SpawnFromComponents(components));
        }
    }
}
