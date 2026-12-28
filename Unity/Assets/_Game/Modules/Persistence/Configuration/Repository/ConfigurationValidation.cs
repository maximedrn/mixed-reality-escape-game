namespace Project.Persistence
{
    using System;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using static Project.Persistence.Constants.ConfigurationConstraintConstants;

    /// <summary>
    /// Checks game rules that would otherwise produce invalid runtime state.
    /// </summary>
    internal static class ConfigurationValidation
    {
        /// <summary>Validates.</summary>
        /// <param name="numbers">The numbers.</param>
        internal static void Validate(double[] numbers)
        {
            double Get(SettingId id) => numbers[(int)id];
            foreach (SettingId id in Positive)
            {
                Require(Get(id) > 0);
            }

            foreach (SettingId id in Nonnegative)
            {
                Require(Get(id) >= 0);
            }

            foreach (SettingId id in Fractions)
            {
                Require(Get(id) >= 0 && Get(id) <= 1);
            }

            foreach (
                (
                    SettingId Investigate,
                    SettingId Chase,
                    SettingId Attack,
                    SettingId VisionFov
                ) vision in DifficultyVision
            )
            {
                Require(Get(vision.Investigate) >= Get(vision.Chase));
                Require(Get(vision.Chase) >= Get(vision.Attack));
                Require(
                    Get(vision.VisionFov) > 0
                        && Get(vision.VisionFov) <= FullCircleDegrees
                );
            }

            Require(
                Get(SettingId.Monster_Navigation_Height)
                    >= UnitConstants.DiameterFactor
                        * Get(SettingId.Monster_Navigation_Radius)
            );
            double duration = Get(SettingId.Ui_Death_Duration);
            Require(Get(SettingId.Ui_Death_FadeOutStart) <= duration);
            Require(
                Get(SettingId.Ui_Death_TitleFadeStart)
                    <= Get(SettingId.Ui_Death_TitleFadeEnd)
            );
            Require(Get(SettingId.Ui_Death_TitleFadeEnd) <= duration);
        }

        /// <summary>Computes require.</summary>
        /// <param name="valid">Whether to use valid.</param>
        private static void Require(bool valid)
        {
            if (!valid)
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }
        }
    }
}
