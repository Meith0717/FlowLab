// FlowLab.Core - RecordingFormat.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

namespace FlowLab.Core.Recordings;

public static class RecordingFormat
{
    public const string Magic = "FLRC";
    public const int Version = 1;
    public const byte FlagUnchanged = 0;
    public const byte FlagSpawned = 1;
    public const int MagicByteCount = 4;
    public const int HeaderFieldCount = 7;
}
