namespace Project.Puzzles
{
    using System;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Puzzles.EscapeMechanicConstants;
    using Random = System.Random;

    /// <summary>
    /// Projects distinct silhouettes and checks their actual union.
    /// </summary>
    public sealed class ShadowSeal : EscapeMechanism
    {
        [SerializeField]
        private Transform _screen;

        [SerializeField]
        private Transform _lamp;

        [SerializeField]
        private Transform[] _objects;

        [SerializeField]
        private Transform[] _answers;

        [SerializeField]
        private MeshFilter[] _shadows;

        [SerializeField]
        private PuzzleControl[] _dials;

        [SerializeField]
        private PuzzleReveal _hatch;

        private Mesh[] _meshes;
        private Vector3[] _draw;
        private Vector2[][] _current;
        private Vector2[][] _expected;
        private bool[] _target;
        private float _sameFor;

        /// <summary>
        /// Assigns the screen, light origin, and key compartment.
        /// </summary>
        /// <param name="screen">The actual projection plane.</param>
        /// <param name="lamp">The point emitter in front of it.</param>
        /// <param name="hatch">The revealed secret compartment.</param>
        public void BindScreen(
            Transform screen,
            Transform lamp,
            PuzzleReveal hatch
        )
        {
            this._screen = screen;
            this._lamp = lamp;
            this._hatch = hatch;
        }

        /// <summary>
        /// Connects the manipulable casters and hidden reference poses.
        /// </summary>
        /// <param name="casters">
        /// The geometric plates on hand-turned pivots.
        /// </param>
        /// <param name="answers">
        /// The same plates in the known valid pose.
        /// </param>
        /// <param name="shadows">The reusable projection mesh holders.</param>
        /// <param name="dials">The turning and sliding hands.</param>
        public void BindCasters(
            Transform[] casters,
            Transform[] answers,
            MeshFilter[] shadows,
            PuzzleControl[] dials
        )
        {
            this._objects = casters;
            this._answers = answers;
            this._shadows = shadows;
            this._dials = dials;
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this.PrepareProjection();
            this._hatch.Close();
            this._sameFor = 0f;
            foreach (PuzzleControl dial in this._dials)
            {
                dial.ResetControl();
                dial.enabled = true;
            }

            for (int i = 0; i < this._answers.Length; i++)
            {
                this.ProjectPlate(this._answers[i], this._expected[i]);
            }

            int index = 0;
            for (int y = 0; y < ShadowSamples; y++)
            {
                for (int x = 0; x < ShadowSamples; x++)
                {
                    this._target[index++] = Contains(
                        this._expected,
                        Sample(x, y)
                    );
                }
            }
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            if (this.Solved)
            {
                return;
            }

            this.DrawProjection();
            this._sameFor =
                this.Overlap() >= ShadowOverlap ? this._sameFor + delta : 0f;
            if (this._sameFor >= ShadowHold)
            {
                foreach (PuzzleControl dial in this._dials)
                {
                    dial.enabled = false;
                }

                this._hatch.Open();
                this.EarnKey();
            }
        }

        /// <summary>
        /// Samples the authored square without changing its aspect.
        /// </summary>
        /// <param name="x">The column.</param>
        /// <param name="y">The row.</param>
        /// <returns>The sample in screen coordinates.</returns>
        private static Vector2 Sample(int x, int y)
        {
            float step = ShadowSize / ShadowSamples;
            float edge = ShadowSize * UnitConstants.Half;
            return new Vector2((x * step) - edge, (y * step) - edge);
        }

        /// <summary>
        /// Tests the union of the projected polygon surfaces.
        /// </summary>
        /// <param name="shapes">The convex, ordered quadrilaterals.</param>
        /// <param name="point">A sample on the screen.</param>
        /// <returns>Whether at least one plate shades it.</returns>
        private static bool Contains(Vector2[][] shapes, Vector2 point)
        {
            foreach (Vector2[] quad in shapes)
            {
                if (InQuad(quad, point))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks consistent winding around the four projected edges.
        /// </summary>
        /// <param name="quad">The projected shape.</param>
        /// <param name="point">The candidate screen point.</param>
        /// <returns>Whether it is inside the shadow.</returns>
        private static bool InQuad(Vector2[] quad, Vector2 point)
        {
            bool positive = false;
            bool negative = false;
            for (int i = 0; i < quad.Length; i++)
            {
                Vector2 line = quad[(i + 1) % quad.Length] - quad[i];
                Vector2 offset = point - quad[i];
                float side = (line.x * offset.y) - (line.y * offset.x);
                positive |= side > 0f;
                negative |= side < 0f;
            }

            return (positive || negative) && !(positive && negative);
        }

        /// <summary>Allocates the two lightweight quads for the run.</summary>
        private void PrepareProjection()
        {
            if (this._meshes != null)
            {
                return;
            }

            int count = this._shadows.Length;
            this._meshes = new Mesh[count];
            this._current = new Vector2[count][];
            this._expected = new Vector2[count][];
            this._draw = new Vector3[ShadowGeometry.Corners.Length];
            Vector3[] normals = new Vector3[this._draw.Length];
            Array.Fill(normals, Vector3.back);
            this._target = new bool[ShadowSamples * ShadowSamples];
            for (int i = 0; i < count; i++)
            {
                Mesh mesh = new();
                mesh.MarkDynamic();
                mesh.vertices = this._draw;
                mesh.triangles = ShadowGeometry.Indices;
                mesh.normals = normals;
                this._meshes[i] = mesh;
                this._shadows[i].sharedMesh = mesh;
                this._current[i] = new Vector2[this._draw.Length];
                this._expected[i] = new Vector2[this._draw.Length];
            }
        }

        /// <summary>Releases only the per-scene projection meshes.</summary>
        private void OnDestroy()
        {
            if (this._meshes == null)
            {
                return;
            }

            foreach (Mesh mesh in this._meshes)
            {
                Destroy(mesh);
            }
        }

        /// <summary>
        /// Updates the shaded surface, without dynamic Quest lights.
        /// </summary>
        private void DrawProjection()
        {
            for (int i = 0; i < this._objects.Length; i++)
            {
                this.ProjectPlate(this._objects[i], this._current[i]);
                for (int j = 0; j < this._draw.Length; j++)
                {
                    Vector2 corner = this._current[i][j];
                    this._draw[j] = new Vector3(
                        corner.x,
                        corner.y,
                        -MirrorEpsilon
                    );
                }

                this._meshes[i].vertices = this._draw;
                this._meshes[i].RecalculateBounds();
            }
        }

        /// <summary>
        /// Projects the corners through the lamp onto the plane.
        /// </summary>
        /// <param name="caster">The actual orientation of the object.</param>
        /// <param name="target">The reusable output polygon.</param>
        private void ProjectPlate(Transform caster, Vector2[] target)
        {
            Plane plane = new(this._screen.forward, this._screen.position);
            for (int i = 0; i < target.Length; i++)
            {
                (float x, float y) = ShadowGeometry.Corners[i];
                Vector3 corner = caster.TransformPoint(new Vector3(x, y, 0f));
                Ray ray = new(
                    this._lamp.position,
                    corner - this._lamp.position
                );
                target[i] = plane.Raycast(ray, out float distance)
                    ? this._screen.InverseTransformPoint(ray.GetPoint(distance))
                    : Vector2.zero;
            }
        }

        /// <summary>
        /// Scores the occupied shape against the target union.
        /// </summary>
        /// <returns>
        /// Intersection over union of the visible silhouettes.
        /// </returns>
        private float Overlap()
        {
            int cursor = 0;
            int intersection = 0;
            int union = 0;
            for (int y = 0; y < ShadowSamples; y++)
            {
                for (int x = 0; x < ShadowSamples; x++)
                {
                    bool current = Contains(this._current, Sample(x, y));
                    bool target = this._target[cursor++];
                    intersection += current && target ? 1 : 0;
                    union += current || target ? 1 : 0;
                }
            }

            return union > 0 ? (float)intersection / union : 0f;
        }
    }
}
