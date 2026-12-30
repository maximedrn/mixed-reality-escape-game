namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interface;
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.RoomFeedbackArt;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Authors the two lightweight hand pointing beams.</summary>
    internal static class RoomHandLasers
    {
        /// <summary>
        /// Installs the shared reach feedback on the active rig.
        /// </summary>
        /// <param name="grimoire">Owner of both tracked hands.</param>
        /// <param name="room">Root of the newly generated fixtures.</param>
        /// <param name="shadow">Calibrated player shadow proxy.</param>
        internal static void Bind(
            GrimoireController grimoire,
            Transform room,
            PlayerShadow shadow
        )
        {
            (LineRenderer left, LineRenderer right) = Create(room);
            grimoire.BindRoomFeedback(shadow, left, right);
        }

        /// <summary>
        /// Creates two rays using the production reach material.
        /// </summary>
        /// <param name="room">Root of the feedback objects.</param>
        /// <returns>The pair of hidden reach beams.</returns>
        internal static (LineRenderer Left, LineRenderer Right) Create(
            Transform room
        )
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                ReachMaterial
            );
            if (!material)
            {
                material = new Material(Shader.Find(UnlitShader));
                material.SetColor(
                    Constants.PropPresentationConstants.BaseColor,
                    ReachTint
                );
                AssetDatabase.CreateAsset(material, ReachMaterial);
            }

            return (Beam(room, material), Beam(room, material));
        }

        /// <summary>Preallocates the two vertices of a hand ray.</summary>
        /// <param name="parent">Room-level feedback container.</param>
        /// <param name="material">Shared opaque line material.</param>
        /// <returns>The initially hidden line.</returns>
        private static LineRenderer Beam(Transform parent, Material material)
        {
            LineRenderer line = Node(ReachName, parent, Vector3.zero)
                .gameObject.AddComponent<LineRenderer>();
            line.enabled = false;
            line.useWorldSpace = true;
            line.positionCount = UnitConstants.DiameterFactor;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthMultiplier = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserWidth
            );
            return line;
        }
    }
}
