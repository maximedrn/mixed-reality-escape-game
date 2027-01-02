namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.DoorWorkshopArt;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Authors textured joinery and working iron lock plates.
    /// </summary>
    internal static class DoorWorkshop
    {
        /// <summary>
        /// Mounts a modeled piece with the shared iron finish.
        /// </summary>
        /// <param name="parent">
        /// The physical carrier of the visual model.
        /// </param>
        /// <param name="model">An authored mesh in meter units.</param>
        /// <returns>The modeled part in the scene.</returns>
        internal static GameObject Mount(Transform parent, string model)
        {
            GameObject asset = Load<GameObject>(model);
            GameObject part =
                PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
            Material iron = Iron();
            foreach (
                Renderer surface in part.GetComponentsInChildren<Renderer>()
            )
            {
                surface.sharedMaterial = iron;
            }

            return part;
        }

        /// <summary>
        /// Fits the full-height solid timber behind the joinery.
        /// </summary>
        /// <param name="panel">The swinging hinge frame.</param>
        /// <param name="oak">The wood finish on the entire door leaf.</param>
        internal static void CloseArch(Transform panel, Material oak)
        {
            GameObject asset = Load<GameObject>(ArchedDoor);
            GameObject model =
                PrefabUtility.InstantiatePrefab(asset, panel) as GameObject;
            model.transform.localPosition =
                Vector3.right * SalonEscapeLayout.DoorPanelAt.x;
            MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
            filter.GetComponent<Renderer>().sharedMaterial = oak;
            MeshCollider collider =
                filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.convex = true;
        }

        /// <summary>
        /// Clads the solid door with timber and hinge straps.
        /// </summary>
        /// <param name="panel">The swinging, solid door leaf.</param>
        /// <param name="art">The shared worn timber finish.</param>
        internal static void Clad(Transform panel, SalonPuzzleArt art)
        {
            float pitch = SalonEscapeLayout.DoorPanel.x / PanelBoards;
            float face = -SalonEscapeLayout.DoorPanel.z * UnitConstants.Half;
            for (int i = 0; i < PanelBoards; ++i)
            {
                float x = pitch * (i + UnitConstants.Half);
                float edge =
                    Mathf.Abs(x - SalonEscapeLayout.DoorPanelAt.x)
                    + (PanelBoard.x * UnitConstants.Half);
                float radius = SalonEscapeLayout.ArchRadius;
                float arch = Mathf.Sqrt(
                    Mathf.Max(0f, (radius * radius) - (edge * edge))
                );
                float height =
                    SalonEscapeLayout.ArchHeight + arch - PanelBoard.y;
                Vector3 center = new(x, height * UnitConstants.Half, face);
                Vector3 size = new(PanelBoard.x, height, PanelBoard.z);
                Shape(panel, PrimitiveType.Cube, center, size, art.Oak);
            }

            Material iron = Iron();
            foreach (float height in StrapHeights)
            {
                Vector3 center = new(PanelBoard.x, height, face - Strap.z);
                Shape(panel, PrimitiveType.Cube, center, Strap, iron);
            }
        }

        /// <summary>
        /// Adds a physical escutcheon and axial docking point.
        /// </summary>
        /// <param name="door">The leaf the lock moves with.</param>
        /// <param name="seat">Center of the fully inserted key.</param>
        /// <param name="art">The shared recessed metal finish.</param>
        /// <param name="exit">The controller that owns the physical key.</param>
        /// <param name="slot">The index of the key seat on the door.</param>
        /// <returns>The final pose of the key when fully inserted.</returns>
        internal static Transform Lock(
            Transform door,
            Vector3 seat,
            SalonPuzzleArt art,
            SalonEscape exit,
            int slot
        )
        {
            Vector3 face = seat + (Vector3.forward * (KeyholeDepth - Bore.z));
            Transform plate = Node(nameof(Lock), door, face);
            Shape(
                plate,
                PrimitiveType.Cube,
                Vector3.down * BoreDrop,
                Bore,
                art.Ink
            );
            GameObject ironPlate = Mount(plate, Escutcheon);
            MeshFilter surface = ironPlate.GetComponentInChildren<MeshFilter>();
            Bounds bounds = surface.sharedMesh.bounds;
            BoxCollider aim = surface.gameObject.AddComponent<BoxCollider>();
            aim.isTrigger = true;
            aim.center = bounds.center;
            aim.size = bounds.size + (Vector3.forward * KeyholeDepth);
            surface.gameObject.AddComponent<DoorLockTarget>().Bind(exit, slot);
            Material iron = Iron();
            foreach (float x in EscapeSetLayout.Sides)
            {
                foreach (float y in EscapeSetLayout.Sides)
                {
                    Vector3 at = new(
                        BoltSpacing.x * x,
                        BoltSpacing.y * y,
                        -Bolt.z
                    );
                    Shape(plate, PrimitiveType.Sphere, at, Bolt, iron);
                }
            }

            return Node(nameof(Lock), door, seat);
        }

        /// <summary>
        /// Creates the shared iron material with normal detail.
        /// </summary>
        /// <returns>
        /// A reusable material independent of the model instances.
        /// </returns>
        internal static Material Iron()
        {
            Material iron = AssetDatabase.LoadAssetAtPath<Material>(
                IronSurface
            );
            if (iron)
            {
                return iron;
            }

            ImportMaps();
            iron = new Material(
                SalonPropFinish.Apply(SalonEscapeLayout.Brass, false)
            );
            iron.SetTexture(BaseMap, Load<Texture2D>(Albedo));
            iron.SetColor(BaseColor, IronTint);
            iron.SetTexture(
                PropPresentationConstants.Normal,
                Load<Texture2D>(Relief)
            );
            iron.SetFloat(PropPresentationConstants.NormalStrength, IronRelief);
            iron.SetFloat(Metallic, IronMetallic);
            iron.SetFloat(Smoothness, IronSmoothness);
            AssetDatabase.CreateAsset(iron, IronSurface);
            return iron;
        }

        /// <summary>Imports the two tiled maps for mobile rendering.</summary>
        private static void ImportMaps()
        {
            TextureImporter color =
                AssetImporter.GetAtPath(Albedo) as TextureImporter;
            TextureImporter relief =
                AssetImporter.GetAtPath(Relief) as TextureImporter;
            color.maxTextureSize = TextureLimit;
            color.SaveAndReimport();
            relief.maxTextureSize = TextureLimit;
            relief.textureType = TextureImporterType.NormalMap;
            relief.SaveAndReimport();
        }
    }
}
