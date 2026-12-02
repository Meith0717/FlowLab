// FlowLab.Core - SceneData.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Collections;

namespace FlowLab.Core.Scenes;

public class SceneData(string name) : IEnumerable<SceneObject>
{
    private readonly List<SceneObject> _sceneObjects = [];

    public string Name { get; } = name;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; private set; } = DateTime.UtcNow;

    public int RecipesCount => _sceneObjects.Count;

    public IReadOnlyList<SceneObject> Recipes => _sceneObjects;

    public IEnumerator<SceneObject> GetEnumerator()
    {
        return _sceneObjects.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Touch()
    {
        ModifiedAt = DateTime.UtcNow;
    }

    public void RestoreTimestamps(DateTime createdAt, DateTime modifiedAt)
    {
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    public void AddRecipe(SceneObject recipe)
    {
        _sceneObjects.Add(recipe);
        Touch();
    }

    public bool RemoveRecipe(SceneObject recipe)
    {
        var removed = _sceneObjects.Remove(recipe);
        if (removed)
            Touch();
        return removed;
    }
}
