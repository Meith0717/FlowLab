// FlowLab.Core - RecordingHeader.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development with Mistral Vibe Code; all output
// reviewed and adapted by the author.

namespace FlowLab.Core.Recordings;

public readonly record struct RecordingHeader(
    int Version,
    float ParticleSize,
    float RecordInterval,
    int BoundaryCount,
    string SceneName,
    DateTime RecordingStart,
    int FrameCount
);
