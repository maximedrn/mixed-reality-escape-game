namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryConstants;
    using static Project.Interface.Constants.WorkshopGalleryControlsConstants;

    /// <summary>Confirms the aimed button on the start of a pinch.</summary>
    internal sealed class AssetGalleryButtonInput
    {
        private readonly AssetGalleryHandPointer _left = new();
        private readonly AssetGalleryHandPointer _right = new();

        /// <summary>Checks both hands for button presses.</summary>
        /// <param name="left">The left hand observation.</param>
        /// <param name="right">The right hand observation.</param>
        /// <param name="exhibit">The active model.</param>
        /// <param name="panel">The controls in front of the model.</param>
        /// <param name="lasers">The visible pointer rays.</param>
        /// <param name="now">The time of the measurements.</param>
        /// <returns>Inventory direction for a navigation button.</returns>
        internal int Poll(
            IGameHand left,
            IGameHand right,
            AssetGalleryExhibit exhibit,
            AssetGalleryPanel panel,
            AssetGalleryLasers lasers,
            float now
        )
        {
            float hold = GameConfiguration.Float(SettingId.Ui_Hands_PressHold);
            AssetGalleryCommand leftPress = this._left.Poll(
                left,
                panel,
                now,
                hold
            );
            AssetGalleryCommand rightPress = this._right.Poll(
                right,
                panel,
                now,
                hold
            );
            panel.Highlight(this._left.Target, this._right.Target);
            lasers.Show(
                this._left.Ray,
                this._left.Distance,
                this._right.Ray,
                this._right.Distance
            );
            bool acceptedLeft = leftPress != AssetGalleryCommand.None;
            AssetGalleryCommand command = acceptedLeft ? leftPress : rightPress;
            return command == AssetGalleryCommand.None
                ? 0
                : Press(command, exhibit);
        }

        /// <summary>Performs an action once per button press.</summary>
        /// <param name="command">The selected action.</param>
        /// <param name="exhibit">The active model.</param>
        /// <returns>Inventory direction for a navigation button.</returns>
        private static int Press(
            AssetGalleryCommand command,
            AssetGalleryExhibit exhibit
        )
        {
            switch (command)
            {
                case AssetGalleryCommand.Previous:
                    return -1;
                case AssetGalleryCommand.Next:
                    return 1;
                case AssetGalleryCommand.Rotate:
                    exhibit.Rotation =
                        Quaternion.AngleAxis(RotationStep, Vector3.up)
                        * exhibit.Rotation;
                    return 0;
            }

            int axis = command switch
            {
                AssetGalleryCommand.Narrower or AssetGalleryCommand.Wider =>
                    WidthAxis,
                AssetGalleryCommand.Shorter or AssetGalleryCommand.Taller =>
                    HeightAxis,
                _ => DepthAxis,
            };
            bool reduce =
                command
                is AssetGalleryCommand.Narrower
                    or AssetGalleryCommand.Shorter
                    or AssetGalleryCommand.Shallower;
            exhibit.StepSize(axis, reduce ? -1 : 1);
            return 0;
        }
    }
}
