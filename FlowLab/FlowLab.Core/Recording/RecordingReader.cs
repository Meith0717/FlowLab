// FlowLab.Core - RecordingReader.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace FlowLab.Core.Recording;

public sealed class RecordingReader : IDisposable
{
    private readonly BinaryReader _reader;

    public RecordingReader(string filePath)
    {
        _reader = new BinaryReader(File.OpenRead(filePath));

        var magic = Encoding.ASCII.GetString(_reader.ReadBytes(RecordingFormat.MagicByteCount));
        if (magic != RecordingFormat.Magic)
            throw new InvalidDataException($"Not a recording file (magic '{magic}').");
        Version = _reader.ReadInt32();
        if (Version != RecordingFormat.Version)
            throw new InvalidDataException($"Unsupported recording version {Version}.");

        ParticleSize = _reader.ReadSingle();
        RecordInterval = _reader.ReadSingle();
        var headerSize = _reader.ReadInt32();
        BoundaryCount = _reader.ReadInt32();

        var nameLength = _reader.ReadInt32();
        SceneName = Encoding.UTF8.GetString(_reader.ReadBytes(nameLength));
        RecordingStart = new DateTime(_reader.ReadInt64(), DateTimeKind.Utc);

        _reader.BaseStream.Position = headerSize;
    }

    public int Version { get; private set; }

    public float ParticleSize { get; private set; }

    public float RecordInterval { get; private set; }

    public string SceneName { get; private set; } = "";

    public DateTime RecordingStart { get; private set; }

    public int BoundaryCount { get; private set; }

    public Vector3[] Positions { get; private set; } = [];

    public List<float> FluidDensities { get; } = [];

    public bool ReadNext()
    {
        if (_reader.BaseStream.Position >= _reader.BaseStream.Length)
            return false;

        var flag = _reader.ReadByte();
        var count = _reader.ReadInt32();
        var previousTotal = BoundaryCount + FluidDensities.Count;
        var newCount = count - previousTotal;

        if (flag == RecordingFormat.FlagUnchanged && newCount != 0)
            throw new InvalidDataException(
                $"Frame holds {count} particles, expected {previousTotal}."
            );
        if (flag == RecordingFormat.FlagSpawned && newCount <= 0)
            throw new InvalidDataException(
                $"Frame holds {count} particles, expected {previousTotal}."
            );
        if (flag is not (RecordingFormat.FlagUnchanged or RecordingFormat.FlagSpawned))
            throw new InvalidDataException($"Unknown frame flag {flag}.");

        var positions = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            positions[i] = new Vector3(
                _reader.ReadSingle(),
                _reader.ReadSingle(),
                _reader.ReadSingle()
            );
        }
        Positions = positions;

        if (flag == RecordingFormat.FlagSpawned)
            ReadSpawnGroups(newCount);

        return true;
    }

    public void Dispose()
    {
        _reader.Dispose();
    }

    private void ReadSpawnGroups(int expectedNew)
    {
        var groupCount = _reader.ReadInt32();
        var appended = 0;

        for (var g = 0; g < groupCount; g++)
        {
            var density = _reader.ReadSingle();
            var count = _reader.ReadInt32();
            if (count <= 0 || !float.IsFinite(density))
                throw new InvalidDataException("Corrupt spawn group.");

            for (var i = 0; i < count; i++)
                FluidDensities.Add(density);
            appended += count;
        }

        if (appended != expectedNew)
            throw new InvalidDataException(
                $"Spawn groups added {appended} particles, expected {expectedNew}."
            );
    }
}
