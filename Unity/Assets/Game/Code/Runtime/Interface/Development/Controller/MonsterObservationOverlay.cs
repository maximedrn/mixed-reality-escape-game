#if UNITY_EDITOR
namespace Project.Interface
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Monster;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Interface.Constants.ObservationDrawConstants;

    /// <summary>
    /// Draws the live AI diagnostics during desktop observation.
    /// </summary>
    internal sealed class MonsterObservationOverlay : MonoBehaviour
    {
        private readonly List<Vector3> _path = new();
        private readonly Vector2[] _circle = new Vector2[Segments];
        private readonly LineRenderer[] _sounds = new LineRenderer[
            SoundCapacity
        ];

        private readonly float[] _soundUntil = new float[SoundCapacity];
        private MonsterBrain _brain;
        private Material _material;
        private LineRenderer _route;
        private LineRenderer _vision;
        private int _nextSound;
        private string _routeLabel;
        private string _visionLabel;
        private string _soundLabel;

        /// <summary>
        /// Connects to the monster spawned for this observation.
        /// </summary>
        /// <param name="brain">The live monster in the room.</param>
        internal void Bind(MonsterBrain brain)
        {
            Shader shader = Shader.Find(LineShader);
            if (!shader)
            {
                return;
            }

            this._material = new Material(shader);
            this._route = this.CreateLine(RouteName, RouteColor);
            this._vision = this.CreateLine(VisionName, VisionColor);
            this._vision.positionCount = ConeVertices;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * FullTurn / Segments;
                this._circle[i] = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                );
            }

            for (int i = 0; i < this._sounds.Length; i++)
            {
                LineRenderer ring = this.CreateLine(SoundName, HearingColor);
                ring.loop = true;
                ring.positionCount = Segments;
                this._sounds[i] = ring;
            }

            this._routeLabel = GameConfiguration.Text(
                TextId.Workspace_ObservationRoute
            );
            this._visionLabel = GameConfiguration.Text(
                TextId.Workspace_ObservationVision
            );
            this._soundLabel = GameConfiguration.Text(
                TextId.Workspace_ObservationHearing
            );
            this._brain = brain;
            this._brain.ObservationHeard += this.MarkSound;
        }

        /// <summary>Draws one legend label in its renderer's color.</summary>
        /// <param name="y">Vertical screen position in pixels.</param>
        /// <param name="color">The corresponding line color.</param>
        /// <param name="label">Localized label.</param>
        private static void DrawLegendRow(float y, Color color, string label)
        {
            GUI.contentColor = color;
            GUI.Label(
                new Rect(
                    LegendMargin + LegendPadding,
                    y,
                    LegendWidth - LegendPadding,
                    LegendRow
                ),
                label
            );
        }

        /// <summary>
        /// Releases the event subscription and shared material.
        /// </summary>
        private void OnDestroy()
        {
            if (this._brain)
            {
                this._brain.ObservationHeard -= this.MarkSound;
            }

            if (this._material)
            {
                Destroy(this._material);
            }
        }

        /// <summary>
        /// Samples the route and cone after the actor has moved.
        /// </summary>
        private void LateUpdate()
        {
            if (!this._brain)
            {
                return;
            }

            this.DrawRoute();
            if (this._brain.ObservationVision is { } vision)
            {
                this.DrawVision(
                    vision.Eye,
                    vision.Axis,
                    vision.HalfAngle,
                    vision.Range
                );
            }

            for (int i = 0; i < this._sounds.Length; i++)
            {
                this._sounds[i].enabled = Time.time < this._soundUntil[i];
            }
        }

        /// <summary>
        /// Renders the localized legend in the desktop Game view.
        /// </summary>
        private void OnGUI()
        {
            if (!this._brain)
            {
                return;
            }

            GUI.Box(
                new Rect(
                    LegendMargin,
                    LegendMargin,
                    LegendWidth,
                    (LegendRows * LegendRow) + (LegendPadding + LegendPadding)
                ),
                GUIContent.none
            );
            Color previous = GUI.contentColor;
            float y = LegendMargin + LegendPadding;
            DrawLegendRow(y, RouteColor, this._routeLabel);
            DrawLegendRow(y + LegendRow, VisionColor, this._visionLabel);
            DrawLegendRow(
                y + LegendRow + LegendRow,
                HearingColor,
                this._soundLabel
            );
            GUI.contentColor = previous;
        }

        /// <summary>
        /// Updates the remaining A* path without copying its history.
        /// </summary>
        private void DrawRoute()
        {
            this._brain.CopyObservationPath(this._path);
            this._route.positionCount = this._path.Count;
            this._route.enabled = this._path.Count > 0;
            for (int i = 0; i < this._path.Count; i++)
            {
                this._route.SetPosition(
                    i,
                    this._path[i] + (Vector3.up * PathLift)
                );
            }
        }

        /// <summary>Draws the cone defined by angle and radial range.</summary>
        /// <param name="eye">
        /// World position used for line-of-sight queries.
        /// </param>
        /// <param name="axis">The sensor's directional axis.</param>
        /// <param name="halfAngle">The half-angle in radians.</param>
        /// <param name="range">
        /// Maximal radial range of the vision sensor.
        /// </param>
        private void DrawVision(
            Vector3 eye,
            Vector3 axis,
            float halfAngle,
            float range
        )
        {
            Vector3 right = Vector3.Cross(Vector3.up, axis).normalized;
            Vector3 up = Vector3.Cross(axis, right);
            Vector3 center = eye + (axis * (Mathf.Cos(halfAngle) * range));
            float radius = Mathf.Sin(halfAngle) * range;
            int vertex = 0;

            for (int i = 0; i <= Segments; i++)
            {
                Vector2 direction = this._circle[i % Segments];
                Vector3 radial = (right * direction.x) + (up * direction.y);
                Vector3 edge = center + (radial * radius);
                this._vision.SetPosition(vertex++, edge);
                if (i < Segments && i % SpokeSpacing == 0)
                {
                    this._vision.SetPosition(vertex++, eye);
                    this._vision.SetPosition(vertex++, edge);
                }
            }

            this._vision.enabled = true;
        }

        /// <summary>
        /// Marks an accepted stimulus at its actual world origin.
        /// </summary>
        /// <param name="position">The location from the noise event.</param>
        private void MarkSound(Vector3 position)
        {
            LineRenderer ring = this._sounds[this._nextSound];
            for (int i = 0; i < this._circle.Length; i++)
            {
                Vector2 direction = this._circle[i] * SoundRadius;
                ring.SetPosition(
                    i,
                    position + new Vector3(direction.x, PathLift, direction.y)
                );
            }

            this._soundUntil[this._nextSound] = Time.time + SoundSeconds;
            this._nextSound = (this._nextSound + 1) % this._sounds.Length;
            ring.enabled = true;
        }

        /// <summary>Creates one reusable world-space renderer.</summary>
        /// <param name="label">Name of the debug object.</param>
        /// <param name="color">Vertex color for the new line.</param>
        /// <returns>The disabled renderer ready to receive vertices.</returns>
        private LineRenderer CreateLine(string label, Color color)
        {
            GameObject holder = new(label);
            LineRenderer line = holder.AddComponent<LineRenderer>();
            line.transform.SetParent(this.transform, false);
            line.sharedMaterial = this._material;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = LineWidth;
            line.startColor = line.endColor = color;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
#endif
