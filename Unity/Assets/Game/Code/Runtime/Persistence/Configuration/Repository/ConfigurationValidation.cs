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
            ValidatePuzzles(Get);
        }

        /// <summary>
        /// Checks that configured symbols and angles are reachable.
        /// </summary>
        /// <param name="get">The numeric setting lookup.</param>
        private static void ValidatePuzzles(Func<SettingId, double> get)
        {
            foreach (SettingId setting in PuzzleRunes)
            {
                double rune = get(setting);
                Require(
                    rune >= 0
                        && rune <= HighestPuzzleRune
                        && Math.Abs(rune - Math.Truncate(rune))
                            <= double.Epsilon
                );
            }

            double tolerance = get(SettingId.Puzzle_AngleTolerance);
            double shadow = get(SettingId.Puzzle_ShadowAngle);
            Require(tolerance < PuzzleRuneHalfStep);
            Require(shadow > tolerance && shadow <= LanternTravel);
            Require(
                get(SettingId.Puzzle_LongArm) > get(SettingId.Puzzle_ShortArm)
            );
            Require(
                get(SettingId.Puzzle_ValveLeft)
                    + get(SettingId.Puzzle_ValveMiddle)
                    + get(SettingId.Puzzle_ValveRight)
                    > 0
            );
            Require(
                get(SettingId.Puzzle_ChestLeft)
                    + get(SettingId.Puzzle_ChestMiddle)
                    + get(SettingId.Puzzle_ChestRight)
                    > 0
            );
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
