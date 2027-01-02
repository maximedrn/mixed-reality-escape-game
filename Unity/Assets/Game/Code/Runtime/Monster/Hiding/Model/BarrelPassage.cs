namespace Project.Monster
{
    /// <summary>Classifies real head movement through the lid and the shell.</summary>
    internal sealed class BarrelPassage
    {
        private enum Route
        {
            Outside,
            Entering,
            Hidden,
            Rising,
            WrongEntry,
            WrongExit,
        }

        private Route _route;

        internal bool Hidden => this._route == Route.Hidden;
        internal bool MustClimbOut => this._route == Route.WrongExit;
        internal bool Invalid =>
            this._route is Route.WrongEntry or Route.WrongExit;

        internal void Reset()
        {
            this._route = Route.Outside;
        }

        internal bool Sample(
            bool inside,
            bool crouching,
            bool risen,
            bool aboveRim,
            bool lidOpen,
            bool monsterOpening
        )
        {
            Route previous = this._route;
            this._route = previous switch
            {
                Route.Outside when inside => lidOpen && aboveRim
                    ? Route.Entering
                    : Route.WrongEntry,
                Route.Entering when !inside => lidOpen && aboveRim
                    ? Route.Outside
                    : Route.WrongExit,
                Route.Entering when crouching => Route.Hidden,
                Route.Hidden when !inside => Route.WrongExit,
                Route.Hidden when risen => Route.Rising,
                Route.Rising when !inside => lidOpen && aboveRim
                    ? Route.Outside
                    : Route.WrongExit,
                Route.Rising when crouching && !risen => Route.Hidden,
                Route.WrongEntry when !inside => Route.Outside,
                Route.WrongEntry when lidOpen && aboveRim => Route.Entering,
                Route.WrongExit when inside => risen
                    ? Route.Rising
                    : Route.Hidden,
                _ => previous,
            };

            return !monsterOpening
                && (
                    previous != Route.Rising && this._route == Route.Rising
                    || this._route == Route.Hidden && previous != Route.Hidden
                );
        }
    }
}
