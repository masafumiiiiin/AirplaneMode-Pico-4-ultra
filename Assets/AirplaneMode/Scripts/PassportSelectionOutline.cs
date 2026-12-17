using UnityEngine;
using AirplaneMode.PassportV4;
namespace AirplaneMode.Home
{
    public sealed class PassportSelectionOutline : MonoBehaviour
    {
        public PassportShellController shell;
        public SpatialMenuItem item;
        public Renderer[] outlineRenderers;
        [ColorUsage(true,true)] public Color outlineColor = new Color(.12f,1.4f,2f,1);
        [Range(0,.008f)] public float outlineWidth = .0012f;
        MaterialPropertyBlock block;
        void LateUpdate()
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor("_OutlineColor",outlineColor);
            block.SetFloat("_OutlineWidth",outlineWidth);
            bool selected = (shell != null && shell.IsOpen) || (item != null && item.Grabbed);
            foreach(var renderer in outlineRenderers) if(renderer != null) { renderer.enabled=selected;renderer.SetPropertyBlock(block); }
        }
    }
}
