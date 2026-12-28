namespace Project.Monster
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Monster.Constants.MonsterPanelConstants;

    /// <summary>
    /// Splits the imported triangles once, retaining their UVs, normals,
    /// material slots and winding. Closed furniture keeps its original LODs.
    /// </summary>
    internal sealed class MonsterPanel : MonoBehaviour
    {
        private Mesh _shell;
        private Mesh _leaf;
        private GameObject _fixed;
        private GameObject _moving;
        private Renderer[] _original;
        private bool _visible;

        /// <summary>Partition triangles in the local measured frame.</summary>
        /// <param name="mesh">Fitted source mesh.</param>
        /// <param name="renderer">Owner of the original materials.</param>
        /// <param name="box">Measured bounds of the source.</param>
        /// <param name="kind">Which surface may move.</param>
        /// <returns>Whether a movable surface exists.</returns>
        internal bool Split(
            Mesh mesh,
            MeshRenderer renderer,
            BoxCollider box,
            MonsterOpeningKind kind
        )
        {
            this._original = box.GetComponentsInChildren<Renderer>(true);
            this._shell = Instantiate(mesh);
            this._leaf = Instantiate(mesh);
            bool face = kind == MonsterOpeningKind.Locker;
            bool cloth =
                kind
                is MonsterOpeningKind.CurtainLeft
                    or MonsterOpeningKind.CurtainRight;
            float fraction = GameConfiguration.Float(
                SettingId.Monster_Animation_Reach_PanelDepth
            );
            Bounds bounds = new Bounds(box.center, box.size);
            float threshold = face
                ? bounds.min.z + (box.size.z * fraction)
                : bounds.max.y - (box.size.y * fraction);
            Vector3[] vertices = mesh.vertices;
            List<int> fixedIndices = new();
            List<int> movingIndices = new();
            List<int> source = new();
            int count = 0;
            int total = 0;
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                mesh.GetTriangles(source, slot);
                fixedIndices.Clear();
                movingIndices.Clear();
                for (int i = 0; i < source.Count; i += Corners)
                {
                    Vector3 a = vertices[source[i]];
                    Vector3 b = vertices[source[i + 1]];
                    Vector3 c = vertices[source[i + Corners - 1]];

                    // Keep the entire triangle on one side of the hinge.
                    bool moves = cloth || OnSurface(a, b, c, face, threshold);
                    List<int> dest = moves ? movingIndices : fixedIndices;
                    dest.Add(source[i]);
                    dest.Add(source[i + 1]);
                    dest.Add(source[i + Corners - 1]);
                }

                count += movingIndices.Count;
                total += source.Count;
                this._shell.SetTriangles(fixedIndices, slot, false);
                this._leaf.SetTriangles(movingIndices, slot, false);
            }

            if (count == 0 || (!cloth && count == total))
            {
                return false;
            }

            this._shell.UploadMeshData(true);
            this._leaf.UploadMeshData(true);
            this._fixed = Surface(Shell, box.transform, this._shell, renderer);
            this._moving = Surface(Leaf, this.transform, this._leaf, renderer);
            this._moving.transform.localPosition =
                -this.transform.localPosition;
            return true;
        }

        /// <summary>
        /// Switch both eyes together only when the panel moves.
        /// </summary>
        /// <param name="visible">Whether the panel is displaced.</param>
        internal void Show(bool visible)
        {
            if (visible == this._visible)
            {
                return;
            }

            this._visible = visible;
            foreach (Renderer part in this._original)
            {
                if (part)
                {
                    part.forceRenderingOff = visible;
                }
            }

            if (this._fixed)
            {
                this._fixed.SetActive(visible);
            }

            if (this._moving)
            {
                this._moving.SetActive(visible);
            }
        }

        /// <summary>
        /// Check all corners against the same panel boundary.
        /// </summary>
        /// <param name="a">First vertex.</param>
        /// <param name="b">Second vertex.</param>
        /// <param name="c">Third vertex.</param>
        /// <param name="face">Front panel or top lid.</param>
        /// <param name="edge">Inner boundary in local space.</param>
        /// <returns>
        /// Whether the triangle belongs to the moving surface.
        /// </returns>
        private static bool OnSurface(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            bool face,
            float edge
        ) =>
            face
                ? a.z <= edge && b.z <= edge && c.z <= edge
                : a.y >= edge && b.y >= edge && c.y >= edge;

        /// <summary>
        /// Keep the original materials without duplicating textures.
        /// </summary>
        /// <param name="name">Part identity.</param>
        /// <param name="owner">Origin of the part.</param>
        /// <param name="mesh">Owned geometry.</param>
        /// <param name="source">Material source.</param>
        /// <returns>Inactive surface.</returns>
        private static GameObject Surface(
            string name,
            Transform owner,
            Mesh mesh,
            Renderer source
        )
        {
            GameObject part = new GameObject(name);
            part.SetActive(false);
            part.layer = source.gameObject.layer;
            part.transform.SetParent(owner, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            return part;
        }

        /// <summary>
        /// Release only runtime meshes, leaving source assets intact.
        /// </summary>
        private void OnDestroy()
        {
            this.Show(false);
            if (this._fixed)
            {
                Destroy(this._fixed);
            }

            Destroy(this._shell);
            Destroy(this._leaf);
        }
    }
}
