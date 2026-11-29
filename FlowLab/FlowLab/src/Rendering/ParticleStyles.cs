// FlowLab - ParticleStyles.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Core;
using Microsoft.Xna.Framework;

namespace FlowLab.Rendering;

/// <summary>Single source for the visual identity of each ParticleType.</summary>
public static class ParticleStyles
{
    public static Color ColorOf(ParticleType type)
    {
        return type switch
        {
            ParticleType.Fluid => Color.DodgerBlue,
            ParticleType.StaticBoundary => Color.Black,
            ParticleType.DynamicBoundary => Color.LightGreen,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };
    }
}
