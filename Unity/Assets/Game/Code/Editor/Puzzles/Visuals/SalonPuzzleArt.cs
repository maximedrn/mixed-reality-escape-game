namespace Project.Editor
{
    using System;
    using Project.Core.Configuration;
    using Project.Puzzles;
    using TMPro;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.SalonEscapeLayout;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Builds shared wooden, brass and SDF pieces for Salon props.
    /// </summary>
    internal sealed class SalonPuzzleArt
    {
        private readonly Material _wood = SalonPropFinish.Apply(Wood, true);
        private readonly Material _brass = SalonPropFinish.Apply(Brass, false);
        private readonly Material _gold = Load<Material>(Gold);
        private readonly Material _green = Load<Material>(Green);
        private readonly Material _red = Load<Material>(Red);
        private readonly Material _shadow = Load<Material>(Shadow);
        private readonly TMP_FontAsset _font = Load<TMP_FontAsset>(PlaqueFont);

        /// <summary>
        /// Gets the authored wooden surface used on fixtures.
        /// </summary>
        internal Material Oak => this._wood;

        /// <summary>Gets the brass used for active handles.</summary>
        internal Material Metal => this._brass;

        /// <summary>Gets the bright alloy used for engraved edges.</summary>
        internal Material Edge => this._gold;

        /// <summary>
        /// Gets the shared material used for an activated seal.
        /// </summary>
        internal Material Lit => this._green;

        /// <summary>Gets the material of the faint unlit rune seats.</summary>
        internal Material Enamel => this._red;

        /// <summary>Gets the dark surface used for the moving shadow.</summary>
        internal Material Ink => this._shadow;

        /// <summary>Looks up an asset required to author the scene.</summary>
        /// <typeparam name="T">The type of asset being loaded.</typeparam>
        /// <param name="path">Project-relative asset path.</param>
        /// <returns>The existing imported asset.</returns>
        internal static T Load<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Format(TextId.Puzzle_MissingAsset, path)
                );
            }

            return asset;
        }

        /// <summary>
        /// Creates a named pose in the fixture's local frame.
        /// </summary>
        /// <param name="name">Name for authors in Unity.</param>
        /// <param name="parent">The parent station or moving pivot.</param>
        /// <param name="center">The local position.</param>
        /// <returns>The new transform.</returns>
        internal static Transform Node(
            string name,
            Transform parent,
            Vector3 center
        )
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = center;
            return child;
        }

        /// <summary>
        /// Creates solid relief without unnecessary colliders.
        /// </summary>
        /// <param name="parent">The fixture or moving part.</param>
        /// <param name="primitive">The primitive mesh family.</param>
        /// <param name="center">Local position of the relief.</param>
        /// <param name="size">Local dimensions.</param>
        /// <param name="material">Shared opaque or emissive material.</param>
        /// <param name="solid">Whether it supports resting props.</param>
        /// <returns>The visible part.</returns>
        internal static Transform Shape(
            Transform parent,
            PrimitiveType primitive,
            Vector3 center,
            Vector3 size,
            Material material,
            bool solid = false
        )
        {
            GameObject shape = GameObject.CreatePrimitive(primitive);
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = center;
            shape.transform.localScale = size;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
            {
                Object.DestroyImmediate(shape.GetComponent<Collider>());
            }

            return shape.transform;
        }

        /// <summary>
        /// Fits an existing decorated model into a local envelope.
        /// </summary>
        /// <param name="parent">The holding transform.</param>
        /// <param name="name">Catalog model name.</param>
        /// <param name="size">The desired maximum extent.</param>
        /// <returns>The instance of the textured model.</returns>
        internal static Transform Model(
            Transform parent,
            string name,
            float size
        )
        {
            string path = RoomDecorationInstaller.ModelPath(name);
            GameObject asset = Load<GameObject>(path);
            GameObject model =
                PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers)
            {
                bounds.Encapsulate(part.bounds);
            }

            float longest = Mathf.Max(
                bounds.size.x,
                bounds.size.y,
                bounds.size.z
            );
            model.transform.localScale *= size / longest;
            Vector3 center =
                model.transform.position
                + ((bounds.center - model.transform.position) * size / longest);
            model.transform.position += parent.position - center;
            return model.transform;
        }

        /// <summary>Binds a physical pinch target to a movable part.</summary>
        /// <param name="part">The part that changes pose.</param>
        /// <param name="handle">
        /// The control center relative to the part.
        /// </param>
        /// <param name="motion">The interaction constraint.</param>
        /// <param name="axis">The local axis of movement.</param>
        /// <param name="range">Travel in local meters or degrees.</param>
        /// <param name="heldLatch">An optional second-hand gate.</param>
        /// <returns>The authored hand contact.</returns>
        internal static PuzzleControl Contact(
            Transform part,
            Vector3 handle,
            PuzzleMotion motion,
            Vector3 axis,
            float range,
            PuzzleControl heldLatch = null
        )
        {
            Transform target = Node(nameof(PuzzleControl), part, handle);
            SphereCollider shape =
                target.gameObject.AddComponent<SphereCollider>();
            shape.radius = HandleRadius;
            shape.isTrigger = true;
            target
                .gameObject.AddComponent<Project.Interactions.ObjectGrip>()
                .Bind(shape);
            PuzzleControl control =
                target.gameObject.AddComponent<PuzzleControl>();
            control.Bind(part, motion, axis, range, heldLatch);
            return control;
        }

        /// <summary>
        /// Adds a light, textured plaque readable at hand distance.
        /// </summary>
        /// <param name="parent">The fixture holding the inscription.</param>
        /// <param name="center">The local engraving position.</param>
        /// <param name="size">Size of the lettering.</param>
        /// <returns>The label to be localized by the station.</returns>
        internal TMP_Text Text(Transform parent, Vector3 center, float size)
        {
            TextMeshPro text = Node(Label, parent, center)
                .gameObject.AddComponent<TextMeshPro>();
            text.text = string.Empty;
            text.font = this._font;
            text.fontSize = size;
            text.fontWeight = FontWeight.Bold;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = TextRect;
            return text;
        }
    }
}
