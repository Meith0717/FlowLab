// FlowLab - SceneData.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections;
using System.Collections.Generic;

namespace FlowLab.Authoring;

public class SceneData(string name) : IEnumerable<MeshRecipe>
{
    private readonly List<MeshRecipe> _meshRecipes = [];

    public string Name { get; } = name;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; private set; } = DateTime.UtcNow;

    public int RecipesCount => _meshRecipes.Count;

    public IReadOnlyList<MeshRecipe> Recipes => _meshRecipes;

    public IEnumerator<MeshRecipe> GetEnumerator()
    {
        return _meshRecipes.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Touch()
    {
        ModifiedAt = DateTime.UtcNow;
    }

    internal void RestoreTimestamps(DateTime createdAt, DateTime modifiedAt)
    {
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    public void AddRecipe(MeshRecipe recipe)
    {
        _meshRecipes.Add(recipe);
        Touch();
    }

    public bool RemoveRecipe(MeshRecipe recipe)
    {
        var removed = _meshRecipes.Remove(recipe);
        if (removed)
            Touch();
        return removed;
    }
}
