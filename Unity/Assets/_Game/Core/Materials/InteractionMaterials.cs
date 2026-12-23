using System.Collections.Generic;
using RoomGeneration.Items;
using UnityEngine;

namespace RoomGeneration.Materials
{
    internal static class InteractionMaterials
    {
        private const ItemCapabilities GlowCapabilities =
            ItemCapabilities.Grabbable | ItemCapabilities.Manipulable | ItemCapabilities.Activatable;

        private const float OutlineThickness = 1.4f;
        private const float OutlineIntensity = 0.78f;
        private const float HaloRadius = 5.2f;
        private const float HaloIntensity = 0.9f;

        private static readonly int _maskId = Shader.PropertyToID("_GlowMaskId");
        private static readonly int _palette = Shader.PropertyToID("_GlowPalette");
        private static readonly int _style = Shader.PropertyToID("_GlowStyle");
        private static Dictionary<ItemCapabilities, Material> _glows;
        private static Shader _shader;
        private static bool _quitting;

        public static Material GlowFor(ItemCapabilities capabilities)
        {
            capabilities &= GlowCapabilities;
            if (capabilities == ItemCapabilities.None || _quitting || !Application.isPlaying)
            {
                return null;
            }

            _glows ??= CreateGlows();
            return _glows[capabilities];
        }

        private static Dictionary<ItemCapabilities, Material> CreateGlows()
        {
            const ItemCapabilities grab = ItemCapabilities.Grabbable;
            const ItemCapabilities move = ItemCapabilities.Manipulable;
            const ItemCapabilities activate = ItemCapabilities.Activatable;

            _shader = Resources.Load<Shader>("InteractionGlow");
            Application.quitting += Release;
            var colors = new Vector4[8];
            var materials = new Dictionary<ItemCapabilities, Material>
            {
                [grab] = Create(grab, "Red", Color.red),
                [move] = Create(move, "Blue", new Color(0.06f, 0.40f, 1f)),
                [activate] = Create(activate, "Green", Color.green),
                [grab | move] = Create(grab | move, "Purple", new Color(0.65f, 0.12f, 1f)),
                [move | activate] = Create(move | activate, "Orange", new Color(1f, 0.35f, 0f)),
                [grab | activate] = Create(grab | activate, "Yellow", new Color(1f, 1f, 0f)),
                [grab | move | activate] = Create(grab | move | activate, "White", Color.white),
            };

            // The composite pass uses the blue material's palette for both local and global outlines.
            materials[move].SetVectorArray(_palette, colors);
            materials[move]
                .SetVector(_style, new Vector4(OutlineThickness, OutlineIntensity, HaloRadius, HaloIntensity));
            return materials;

            Material Create(ItemCapabilities capabilities, string colorName, Color color)
            {
                int id = (int)capabilities;
                colors[id] = color;
                var material = new Material(_shader)
                {
                    name = $"Interaction Glow ({colorName})",
                    enableInstancing = true,
                    hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                };
                material.SetFloat(_maskId, id);
                return material;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Release();
            _quitting = false;
        }

        private static void Release()
        {
            _quitting = true;
            Application.quitting -= Release;
            if (_glows != null)
            {
                foreach (Material material in _glows.Values)
                {
                    Object.Destroy(material);
                }
            }

            _glows = null;
            _shader = null;
        }
    }
}
