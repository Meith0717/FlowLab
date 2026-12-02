// FlowLab - UserConfigStore.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.IO;
using System.Text.Json;

namespace FlowLab.Configs;

/// <summary>Owns the user configuration; loads once at startup, saves on change.</summary>
public class UserConfigStore(string filePath)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public UserConfig Config { get; private set; } = Load(filePath);

    public void Save()
    {
        File.WriteAllText(filePath, JsonSerializer.Serialize(Config, SerializerOptions));
    }

    private static UserConfig Load(string filePath)
    {
        try
        {
            var config = JsonSerializer.Deserialize<UserConfig>(
                File.ReadAllText(filePath)
            );
            if (config is { Version: UserConfig.FormatVersion })
                return config;
        }
        catch (Exception exception)
            when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            // Fall through to defaults: a broken config never blocks the app.
        }
        return new UserConfig();
    }
}
