namespace Project.Editor
{
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.PropPresentationConstants;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Gives fitted handles and timber shared normal detail.</summary>
    internal static class SalonPropFinish
    {
        /// <summary>Clones the authored texture with a rough surface.</summary>
        /// <param name="source">The existing colored room material.</param>
        /// <param name="wood">
        /// Whether to use wood grain or hammered metal.
        /// </param>
        /// <returns>The opaque surface reused by the puzzle props.</returns>
        internal static Material Apply(string source, bool wood)
        {
            string path = wood ? GrainFinish : HammeredFinish;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                return material;
            }

            material = new Material(Load<Material>(source));
            Texture2D normal = Load<Texture2D>(
                wood ? CarvedGrainMap : HammeredMap
            );
            material.SetTexture(Normal, normal);
            material.SetFloat(NormalStrength, wood ? WoodRelief : MetalRelief);
            material.SetFloat(AlphaClip, 0f);
            material.SetFloat(AlphaToCoverage, 0f);
            material.DisableKeyword(AlphaTest);
            material.EnableKeyword(NormalFeature);
            material.SetOverrideTag(RenderType, OpaqueTag);
            material.renderQueue = (int)RenderQueue.Geometry;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
