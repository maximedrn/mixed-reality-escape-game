namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEngine;

    /// <summary>Chooses a different set of holes and presents the book magic.</summary>
    internal static class CabinetReset
    {
        private const int PuffCount = 18;
        private const float PigmentLift = .4f;

        /// <summary>Selects six openings in the cabinet's reading order.</summary>
        /// <param name="count">Number of authored possible openings.</param>
        /// <param name="random">The current session's generator.</param>
        /// <param name="previous">The positions used in the previous trial.</param>
        /// <returns>Sorted indices of the newly open positions.</returns>
        internal static int[] Choose(
            int count,
            System.Random random,
            int[] previous
        )
        {
            int[] candidates = Enumerable.Range(0, count).ToArray();
            int slots = EscapeMechanicConstants.BookSlots;
            for (int i = 0; i < slots; i++)
            {
                int next = random.Next(i, count);
                (candidates[i], candidates[next]) = (
                    candidates[next],
                    candidates[i]
                );
            }

            Array.Sort(candidates, 0, slots);
            int[] selected = candidates.Take(slots).ToArray();
            if (
                previous != null
                && selected.SequenceEqual(previous)
                && count > slots
            )
            {
                selected[0] = candidates[slots];
                Array.Sort(selected);
            }

            return selected;
        }

        /// <summary>Emits one short puff at each colored volume.</summary>
        /// <param name="magic">The shared cabinet emitter.</param>
        /// <param name="books">Volumes that appear or disappear.</param>
        /// <param name="colors">Pigment associated with each volume.</param>
        internal static void Emit(
            ParticleSystem magic,
            IReadOnlyList<PuzzlePiece> books,
            IReadOnlyList<Color> colors
        )
        {
            for (int i = 0; i < books.Count; i++)
            {
                ParticleSystem.EmitParams puff = new()
                {
                    position = books[i].Body.position,
                    startColor = Color.Lerp(
                        colors[i],
                        Color.white,
                        PigmentLift
                    ),
                    applyShapeToPosition = true,
                };
                magic.Emit(puff, PuffCount);
            }
        }
    }
}
