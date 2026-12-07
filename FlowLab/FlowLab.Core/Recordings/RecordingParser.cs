// FlowLab.Core - RecordingParser.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development with Mistral Vibe Code; all output
// reviewed and adapted by the author.

using System.Text;

namespace FlowLab.Core.Recordings;

internal readonly record struct FrameEntry(
    long Offset,
    int TotalCount,
    (float Density, int Count)[]? SpawnGroups
);

public static class RecordingParser
{
    public static RecordingHeader ReadHeader(string filePath)
    {
        using var reader = new BinaryReader(File.OpenRead(filePath));
        var header = ParseHeader(reader);
        return header with { FrameCount = BuildIndex(reader).Count };
    }

    internal static RecordingHeader ParseHeader(BinaryReader reader)
    {
        var magic = Encoding.ASCII.GetString(reader.ReadBytes(RecordingFormat.MagicByteCount));
        if (magic != RecordingFormat.Magic)
            throw new InvalidDataException($"Not a recording file (magic '{magic}').");
        var version = reader.ReadInt32();
        if (version != RecordingFormat.Version)
            throw new InvalidDataException($"Unsupported recording version {version}.");

        var particleSize = reader.ReadSingle();
        var recordInterval = reader.ReadSingle();
        var headerSize = reader.ReadInt32();
        var boundaryCount = reader.ReadInt32();

        var nameLength = reader.ReadInt32();
        var sceneName = Encoding.UTF8.GetString(reader.ReadBytes(nameLength));
        var recordingStart = new DateTime(reader.ReadInt64(), DateTimeKind.Utc);

        reader.BaseStream.Position = headerSize;

        return new RecordingHeader(
            version,
            particleSize,
            recordInterval,
            boundaryCount,
            sceneName,
            recordingStart,
            0
        );
    }

    internal static List<FrameEntry> BuildIndex(BinaryReader reader)
    {
        List<FrameEntry> frames = [];
        var streamLength = reader.BaseStream.Length;

        while (reader.BaseStream.Position < streamLength)
        {
            var offset = reader.BaseStream.Position;
            var flag = reader.ReadByte();
            var count = reader.ReadInt32();
            reader.BaseStream.Position += (long)count * Vector3ByteCount;

            (float Density, int Count)[]? spawnGroups = null;
            if (flag == RecordingFormat.FlagSpawned)
            {
                var groupCount = reader.ReadInt32();
                spawnGroups = new (float, int)[groupCount];
                for (var g = 0; g < groupCount; g++)
                    spawnGroups[g] = (reader.ReadSingle(), reader.ReadInt32());
            }

            if (reader.BaseStream.Position > streamLength)
                throw new InvalidDataException(
                    "Corrupt recording: frame extends past the end of the file."
                );

            frames.Add(new FrameEntry(offset, count, spawnGroups));
        }

        return frames;
    }

    private const int Vector3ByteCount = 3 * sizeof(float);
}
