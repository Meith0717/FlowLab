// FlowLab.Core - RecordingWriter.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.IO;
using System.Numerics;
using System.Text;

namespace FlowLab.Core.Recording;

public readonly record struct SpawnGroup(float RestDensity, Vector3[] Positions);

public sealed class RecordingWriter : IDisposable
{
    private const int HeaderSizeFieldOffset =
        RecordingFormat.MagicByteCount + sizeof(int) + sizeof(float) * 2;

    private int _boundaryCount;
    private BinaryWriter? _writer;
    private int _totalParticles;

    public bool IsRecording => _writer is not null;

    public void Begin(
        string filePath,
        string sceneName,
        float particleSize,
        float recordInterval,
        int boundaryCount
    )
    {
        if (IsRecording)
            throw new InvalidOperationException("Recording already started; call End first.");

        _boundaryCount = boundaryCount;
        _totalParticles = boundaryCount;
        _writer = new BinaryWriter(File.Create(filePath));

        var nameBytes = Encoding.UTF8.GetBytes(sceneName);
        _writer.Write(Encoding.ASCII.GetBytes(RecordingFormat.Magic));
        _writer.Write(RecordingFormat.Version);
        _writer.Write(particleSize);
        _writer.Write(recordInterval);
        _writer.Write(0);
        _writer.Write(boundaryCount);
        _writer.Write(nameBytes.Length);
        _writer.Write(nameBytes);
        _writer.Write(DateTime.UtcNow.Ticks);

        var recordsStart = _writer.Seek(0, SeekOrigin.Current);
        _writer.Seek(HeaderSizeFieldOffset, SeekOrigin.Begin);
        _writer.Write((int)recordsStart);
        _writer.Seek((int)recordsStart, SeekOrigin.Begin);
    }

    public void RecordFrame(Vector3[] positions, SpawnGroup[]? spawns = null)
    {
        AssertRecording();

        var spawnedCount = 0;
        if (spawns is not null)
            foreach (var spawn in spawns)
            {
                if (spawn.Positions.Length == 0 || !float.IsFinite(spawn.RestDensity))
                    throw new ArgumentException("Invalid spawn group.");
                spawnedCount += spawn.Positions.Length;
            }

        if (positions.Length != _totalParticles + spawnedCount)
            throw new InvalidOperationException(
                $"Frame holds {positions.Length} particles, expected {_totalParticles + spawnedCount}."
            );

        var writer = _writer!;
        writer.Write(
            spawnedCount > 0 ? RecordingFormat.FlagSpawned : RecordingFormat.FlagUnchanged
        );
        writer.Write(positions.Length);
        foreach (var position in positions)
        {
            writer.Write(position.X);
            writer.Write(position.Y);
            writer.Write(position.Z);
        }

        if (spawnedCount == 0)
            return;

        writer.Write(spawns.Length);
        foreach (var spawn in spawns)
        {
            writer.Write(spawn.RestDensity);
            writer.Write(spawn.Positions.Length);
        }
        _totalParticles += spawnedCount;
    }

    public void End()
    {
        if (_writer is null)
            return;

        _writer.Dispose();
        _writer = null;
    }

    public void Dispose()
    {
        End();
    }

    private void AssertRecording()
    {
        if (IsRecording)
            return;
        throw new InvalidOperationException("Recording not started; call Begin first.");
    }
}
