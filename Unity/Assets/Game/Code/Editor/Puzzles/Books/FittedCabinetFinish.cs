namespace Project.Editor
{
    using Project.Core.Configuration;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.DoorWorkshopArt;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Scales wood grain with the actual scanned cabinet faces.
    /// </summary>
    internal static class FittedCabinetFinish
    {
        /// <summary>
        /// Fits the finish across the main mesh and existing LODs.
        /// </summary>
        /// <param name="volume">The measured outer cabinet bounds.</param>
        /// <param name="folder">Geometry folder of an unsaved preview.</param>
        internal static void Apply(BoxCollider volume, string folder = null)
        {
            folder ??= RoomContentPaths.ScanSpaceFolder(
                volume.gameObject.scene.path
            );
            string assetPath =
                folder.Replace(
                    ConfigurationProtocol.WindowsPathSeparator,
                    ConfigurationProtocol.AssetPathSeparator
                ) + CabinetMeshes;
            Material oak = Oak();
            MeshFilter[] filters = volume.GetComponentsInChildren<MeshFilter>(
                true
            );
            foreach (MeshFilter filter in filters)
            {
                if (
                    !filter.sharedMesh
                    || !filter.TryGetComponent(out MeshRenderer part)
                )
                {
                    continue;
                }

                BakeProjection(filter, assetPath);
                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; ++i)
                {
                    materials[i] = oak;
                }

                part.sharedMaterials = materials;
                EditorUtility.SetDirty(part);
            }
        }

        /// <summary>Loads the tiled cabinet wood finish.</summary>
        /// <returns>The opaque grain material with normal detail.</returns>
        internal static Material Oak()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                CabinetWood
            );
            if (material)
            {
                return material;
            }

            material = new Material(
                SalonPropFinish.Apply(Constants.SalonEscapeLayout.Wood, true)
            );
            material.SetTexture(BaseMap, Load<Texture2D>(WoodMap));
            material.SetColor(BaseColor, CabinetTint);
            ArtAssetPaths.EnsureParent(CabinetWood);
            AssetDatabase.CreateAsset(material, CabinetWood);
            return material;
        }

        /// <summary>
        /// Bakes mesh UVs in meters, leaving contact geometry intact.
        /// </summary>
        /// <param name="filter">
        /// A rendered level of detail of the cabinet.
        /// </param>
        /// <param name="path">
        /// Destination asset in the calibrated scene.
        /// </param>
        private static void BakeProjection(MeshFilter filter, string path)
        {
            Mesh source = filter.sharedMesh;
            if (
                source.name.EndsWith(
                    SurfaceSuffix,
                    System.StringComparison.Ordinal
                )
            )
            {
                return;
            }

            Mesh mesh = Object.Instantiate(source);
            Vector3 scale = filter.transform.lossyScale;
            Vector3[] normals = mesh.normals;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; ++i)
            {
                Vector3 p = Vector3.Scale(vertices[i], scale) * CabinetGrain;
                uv[i] = Grain(p, normals[i]);
            }

            mesh.uv = uv;
            mesh.RecalculateTangents();
            filter.sharedMesh = FixedRoomRenderBudget.StoreMesh(
                mesh,
                source.name + SurfaceSuffix,
                path
            );
            EditorUtility.SetDirty(filter);
        }

        /// <summary>
        /// Projects wood along the long axis of each board face.
        /// </summary>
        /// <param name="point">Meter-relative position of a vertex.</param>
        /// <param name="normal">Direction of the face at that vertex.</param>
        /// <returns>UVs at a fixed scale in the furniture frame.</returns>
        private static Vector2 Grain(Vector3 point, Vector3 normal)
        {
            float x = Mathf.Abs(normal.x);
            float y = Mathf.Abs(normal.y);
            float z = Mathf.Abs(normal.z);
            if (y >= x && y >= z)
            {
                return new Vector2(point.z, point.x);
            }

            return x > z
                ? new Vector2(point.z, point.y)
                : new Vector2(point.x, point.y);
        }
    }
}
