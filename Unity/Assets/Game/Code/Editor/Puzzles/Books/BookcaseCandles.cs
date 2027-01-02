namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;

    /// <summary>Reserves a single candle niche on a lower shelf.</summary>
    internal static class BookcaseCandles
    {
        /// <summary>No measured opening can fit the candle.</summary>
        internal const int NoShelf = -1;

        /// <summary>Places one shared short candle on a clear shelf.</summary>
        /// <param name="frame">Coordinates of the front of the cabinet.</param>
        /// <param name="width">Interior shelf width.</param>
        /// <param name="boards">Measured top of each supporting board.</param>
        /// <returns>The shelf to keep clear around the tray.</returns>
        internal static int Install(
            Transform frame,
            float width,
            float[] boards
        )
        {
            if (
                boards.Length <= BookUpperRow + 1
                || boards[BookUpperRow + 1] - boards[BookUpperRow]
                    < CandleOpening
                || BookWidth(width) < BookScale.x
            )
            {
                return NoShelf;
            }

            AlchemyWorkshopArt.Candle(
                frame,
                new Vector3(
                    -CandleCenter(width),
                    boards[BookUpperRow],
                    ShelfBookDepth
                ),
                CandlePower
            );

            return BookUpperRow;
        }

        /// <summary>Gets the span to the right of the candle.</summary>
        /// <param name="width">Interior shelf width.</param>
        /// <returns>Width remaining after the tray and clearance.</returns>
        internal static float BookWidth(float width)
        {
            float trayRadius =
                AlchemyWorkshopLayout.DishScale.x * UnitConstants.Half;
            float innerEdge = CandleCenter(width) - trayRadius - CandleBookGap;
            return Mathf.Max(0f, innerEdge + (width * UnitConstants.Half));
        }

        /// <summary>Places a tray inside the shelf edge.</summary>
        /// <param name="width">Interior shelf width.</param>
        /// <returns>Candle center relative to the middle of the row.</returns>
        private static float CandleCenter(float width) =>
            (width * UnitConstants.Half) - CandleEdgeMargin;
    }
}
