using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Editable source for material-owned gradient circles; the paired texture is baked for the shader.</summary>
public sealed class DigitalTwinMaterialGradientProfile : ScriptableObject
{
    [Serializable]
    public sealed class Circle
    {
        public bool border;
        public Color color=new(.16f,.68f,1f,.35f);
        [Range(0,8)] public float brightness=1;
        public Vector2 center=new(.5f,.5f);
        [Range(.01f,2)] public float spreadX=.4f;
        [Range(.01f,2)] public float spreadY=.4f;
    }
    public List<Circle> circles=new();
    public Texture2D bakedTexture;
    public bool overrideEdgeGradient;
    public Gradient edgeGradient=new();
    public Texture2D edgeGradientTexture;
}
