namespace Project.Interface
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireButtonConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Shares the illuminated metal finishes across book pages.
    /// </summary>
    internal sealed class GrimoireButtonMaterialFactory : IDisposable
    {
        private readonly Dictionary<
            (Material Source, Color Tint),
            Material
        > _lit = new();

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (Material material in this._lit.Values)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(material);
                }
                else
                {
                    Object.DestroyImmediate(material);
                }
            }

            this._lit.Clear();
        }

        /// <summary>
        /// Gets the illuminated finish for one button material.
        /// </summary>
        /// <param name="source">The resting bronze or enamel finish.</param>
        /// <param name="gold">The book's accent color.</param>
        /// <returns>A material shared by buttons of the same style.</returns>
        internal Material Highlight(Material source, Color gold)
        {
            if (this._lit.TryGetValue((source, gold), out Material highlight))
            {
                return highlight;
            }

            highlight = new Material(source);
            Color metal = source.GetColor(BaseColor);
            highlight.SetColor(BaseColor, Color.Lerp(metal, gold, Warmth));
            highlight.SetColor(EmissionColor, gold * EmissionStrength);
            highlight.EnableKeyword(EmissionKeyword);
            this._lit.Add((source, gold), highlight);
            return highlight;
        }
    }
}
