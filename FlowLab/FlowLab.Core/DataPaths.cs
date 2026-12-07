// FlowLab.Core - DataPaths.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using MonoKit.App.Core.IO;

namespace FlowLab.Core;

public static class DataPaths
{
    public const byte Models = 0;
    public const byte Scenes = 1;
    public const byte Config = 2;
    public const byte Recordings = 3;

    public static PathService PathService =>
        new PathService("FlowLab", Environment.SpecialFolder.MyDocuments)
            .RegisterPath(Models, "Models")
            .RegisterPath(Scenes, "Scenes")
            .RegisterPath(Config, "Config")
            .RegisterPath(Recordings, "Recordings");
}
