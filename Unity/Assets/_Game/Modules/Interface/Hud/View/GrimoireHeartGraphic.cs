namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;
    using UnityEngine.UI;
    using static Project.Interface.Constants.GrimoireHeartGraphicConstants;

    /// <summary>
    /// Resolution-independent health icon for the compositor HUD.
    /// </summary>
    public sealed class GrimoireHeartGraphic : Graphic
    {
        private bool _filled;

        /// <summary>Gets a value indicating whether filled.</summary>
        public bool IsFilled => this._filled;

        /// <summary>Gets the edge.</summary>
        private static Color Edge =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEdge_R),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEdge_G),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEdge_B)
            );

        /// <summary>Gets the full.</summary>
        private static Color Full =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_HeartFull_R),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartFull_G),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartFull_B)
            );

        /// <summary>Gets the empty.</summary>
        private static Color Empty =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEmpty_R),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEmpty_G),
                GameConfiguration.Float(SettingId.Ui_Colors_HeartEmpty_B)
            );

        /// <summary>Sets filled.</summary>
        /// <param name="value">Whether to use value.</param>
        public void SetFilled(bool value)
        {
            if (this._filled == value)
            {
                return;
            }

            this._filled = value;
            this.SetVerticesDirty();
        }

        /// <inheritdoc/>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 size = this.GetPixelAdjustedRect().size;
            float scale =
                Mathf.Min(size.x, size.y)
                / GameConfiguration.Float(SettingId.Ui_Hearts_Mesh_Scale);
            vh.AddVert(Vector3.zero, this._filled ? Full : Empty, Vector2.zero);
            for (int i = 0; i < Segments; i++)
            {
                float angle =
                    GameConfiguration.Float(SettingId.Ui_Hearts_Mesh_Angle)
                    * Mathf.PI
                    * i
                    / Segments;
                float sin = Mathf.Sin(angle);
                float outlineY =
                    (
                        GameConfiguration.Float(
                            SettingId.Ui_Hearts_Mesh_Outline2
                        ) * Mathf.Cos(angle)
                    )
                    - (
                        GameConfiguration.Float(
                            SettingId.Ui_Hearts_Mesh_Outline3
                        )
                        * Mathf.Cos(
                            GameConfiguration.Float(
                                SettingId.Ui_Hearts_Mesh_Outline4
                            ) * angle
                        )
                    )
                    - (
                        GameConfiguration.Float(
                            SettingId.Ui_Hearts_Mesh_Outline5
                        )
                        * Mathf.Cos(
                            GameConfiguration.Float(
                                SettingId.Ui_Hearts_Mesh_Outline6
                            ) * angle
                        )
                    )
                    - Mathf.Cos(
                        GameConfiguration.Float(
                            SettingId.Ui_Hearts_Mesh_Outline7
                        ) * angle
                    )
                    + GameConfiguration.Float(
                        SettingId.Ui_Hearts_Mesh_Outline8
                    );
                Vector2 outline = new(
                    GameConfiguration.Float(SettingId.Ui_Hearts_Mesh_Outline)
                        * sin
                        * sin
                        * sin,
                    outlineY
                );
                vh.AddVert(
                    outline
                        * scale
                        * GameConfiguration.Float(
                            SettingId.Ui_Hearts_Mesh_AddVertArg1
                        ),
                    this._filled ? Full : Empty,
                    Vector2.zero
                );
                vh.AddVert(outline * scale, Edge, Vector2.zero);
            }

            for (int i = 0; i < Segments; i++)
            {
                int inner =
                    1
                    + (
                        GameConfiguration.Integer(
                            SettingId.Ui_Hearts_Mesh_Inner
                        ) * i
                    );
                int outer = inner + 1;
                int next =
                    1
                    + (
                        GameConfiguration.Integer(SettingId.Ui_Hearts_Mesh_Next)
                        * ((i + 1) % Segments)
                    );
                vh.AddTriangle(0, inner, next);
                vh.AddTriangle(inner, outer, next + 1);
                vh.AddTriangle(inner, next + 1, next);
            }
        }
    }
}
