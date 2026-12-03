// FlowLab - SceneStore.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using FlowLab.Core;
using FlowLab.Core.Scenes;

namespace FlowLab.Core.Scenes;

/// <summary>
///     Serialises scenes to and from disk. The file format is inert data: hand-edited
///     files can contain garbage numbers at worst, never executed logic. Everything is
///     validated here, the single trust boundary on load.
/// </summary>
public static class SceneStore
{
    private const int FormatVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        IncludeFields = true,
    };

    /// <summary>
    ///     Loads a scene file. Returns null when the file is unreadable or was written in
    ///     an unsupported format version - never half-loaded state. Individual recipes are
    ///     validated separately and skipped when invalid.
    /// </summary>
    public static SceneData? Load(string filePath)
    {
        string content;
        try
        {
            content = File.ReadAllText(filePath);
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }

        var dto = JsonSerializer.Deserialize<SceneFileDto>(content, SerializerOptions);
        if (dto is not { Version: FormatVersion })
            return null;

        var sceneData = new SceneData(dto.Name);
        foreach (var recipeDto in dto.Recipes)
        {
            var recipe = ToRecipe(recipeDto);
            if (recipe is not null)
                sceneData.AddObject(recipe);
        }

        sceneData.RestoreTimestamps(dto.CreatedAt, dto.ModifiedAt);
        return sceneData;
    }

    public static void Save(SceneData sceneData, string filePath)
    {
        var dto = new SceneFileDto(
            FormatVersion,
            sceneData.Name,
            sceneData.CreatedAt,
            sceneData.ModifiedAt,
            ToDtos(sceneData.Objects)
        );
        File.WriteAllText(filePath, JsonSerializer.Serialize(dto, SerializerOptions));
    }

    private static List<RecipeDto> ToDtos(IReadOnlyList<SceneObject> recipes)
    {
        var dtos = new List<RecipeDto>(recipes.Count);
        foreach (var recipe in recipes)
        {
            // Writer-side validation: a scene file never contains NaN/Infinity garbage,
            // so anything reading it later faces the same guaranteed-valid surface.
            if (!IsValid(recipe))
                continue;
            dtos.Add(
                new RecipeDto
                {
                    MeshId = recipe.MeshId,
                    ParticleType = recipe.ParticleType,
                    RestDensity = recipe.RestDensity,
                    Rotation = recipe.Rotation,
                    Scale = recipe.Scale,
                    Translation = recipe.Translation,
                }
            );
        }

        return dtos;
    }

    private static bool IsValid(SceneObject recipe)
    {
        return !string.IsNullOrWhiteSpace(recipe.MeshId)
            && IsFinite(recipe.Rotation)
            && IsFinite(recipe.Scale)
            && IsFinite(recipe.Translation);
    }

    private static SceneObject? ToRecipe(RecipeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.MeshId))
            return null;
        if (!IsFinite(dto.Rotation) || !IsFinite(dto.Scale) || !IsFinite(dto.Translation))
            return null;

        return new SceneObject(dto.MeshId)
        {
            ParticleType = Enum.IsDefined(dto.ParticleType) ? dto.ParticleType : default,
            RestDensity =
                float.IsFinite(dto.RestDensity) && dto.RestDensity > 0 ? dto.RestDensity : 1,
            Rotation = dto.Rotation,
            Scale = dto.Scale,
            Translation = dto.Translation,
        };
    }

    private static bool IsFinite(Vector3 v)
    {
        return float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
    }

    private sealed record SceneFileDto(
        int Version,
        string Name,
        DateTime CreatedAt,
        DateTime ModifiedAt,
        List<RecipeDto> Recipes
    );

    private sealed record RecipeDto
    {
        public string MeshId { get; init; } = "";
        public ParticleType ParticleType { get; init; }
        public float RestDensity { get; init; } = 1;
        public Vector3 Rotation { get; init; }
        public Vector3 Scale { get; init; } = Vector3.One;
        public Vector3 Translation { get; init; }
    }
}
