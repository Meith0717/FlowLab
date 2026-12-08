// FlowLab.Core - Recording.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development with Mistral Vibe Code; all output
// reviewed and adapted by the author.

using System.Numerics;

namespace FlowLab.Core.Recordings;

public sealed class Recording : IDisposable
{
    private readonly List<FrameEntry> _frames;
    private readonly BinaryReader _reader;

    public Recording(string filePath)
    {
        FilePath = filePath;
        _reader = new BinaryReader(File.OpenRead(filePath));
        Header = RecordingParser.ParseHeader(_reader);
        _frames = RecordingParser.BuildIndex(_reader);
        Header = Header with { FrameCount = _frames.Count };
    }

    public string FilePath { get; }

    public RecordingHeader Header { get; }

    public int CurrentFrame { get; private set; } = -1;

    public Vector3[] Positions { get; private set; } = [];

    public List<float> FluidDensities { get; } = [];

    public void Dispose()
    {
        _reader.Dispose();
    }

    public bool ReadNext()
    {
        if (CurrentFrame + 1 >= _frames.Count)
            return false;

        SeekFrame(CurrentFrame + 1);
        return true;
    }

    public void SeekFrame(int index)
    {
        if (index < 0 || index >= _frames.Count)
            throw new ArgumentOutOfRangeException(
                nameof(index),
                $"Frame {index} does not exist; the recording holds {_frames.Count} frames."
            );

        var entry = _frames[index];
        _reader.BaseStream.Position = entry.Offset;

        var flag = _reader.ReadByte();
        var count = _reader.ReadInt32();
        var expectedFlag = entry.SpawnGroups is null
            ? RecordingFormat.FlagUnchanged
            : RecordingFormat.FlagSpawned;
        if (flag != expectedFlag || count != entry.TotalCount)
            throw new InvalidDataException("Corrupt recording: frame does not match its index.");

        var positions = new Vector3[count];
        ReadVector3s(_reader, positions);
        Positions = positions;

        FluidDensities.Clear();
        for (var i = 0; i <= index; i++)
        {
            if (_frames[i].SpawnGroups is not { } groups)
                continue;
            foreach (var (density, groupSize) in groups)
                for (var k = 0; k < groupSize; k++)
                    FluidDensities.Add(density);
        }

        CurrentFrame = index;
    }

    private static void ReadVector3s(BinaryReader reader, Vector3[] target)
    {
        for (var i = 0; i < target.Length; i++)
            target[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }
}
