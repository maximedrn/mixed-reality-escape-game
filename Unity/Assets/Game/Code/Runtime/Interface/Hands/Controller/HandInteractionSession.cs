namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>Routes both hands to books and items.</summary>
    internal sealed class HandInteractionSession
    {
        private readonly GrimoirePointerController _leftPointer = new();
        private readonly GrimoirePointerController _rightPointer = new();
        private readonly HandItemController _leftGrab = new();
        private readonly HandItemController _rightGrab = new();

        /// <summary>
        /// Gets a value indicating whether a hand uses a book.
        /// </summary>
        internal bool IsReading =>
            this._leftPointer.IsInteracting || this._rightPointer.IsInteracting;

        /// <summary>Gets a value indicating whether a hand is busy.</summary>
        internal bool Busy =>
            this.IsReading || this._leftGrab.Busy || this._rightGrab.Busy;

        /// <summary>Finds the reachable station book for a hand.</summary>
        /// <param name="hand">The current hand observation.</param>
        /// <param name="head">The first-person viewpoint.</param>
        /// <param name="folios">Station books available during the run.</param>
        /// <returns>The best reachable page, if any.</returns>
        internal static RectTransform FolioPage(
            IGameHand hand,
            Transform head,
            PuzzleFolio[] folios
        )
        {
            if (folios == null || hand?.Tracked != true)
            {
                return null;
            }

            RectTransform page = null;
            float best = float.PositiveInfinity;
            foreach (PuzzleFolio folio in folios)
            {
                float distance = folio.Score(hand, head);
                if (distance < best)
                {
                    best = distance;
                    page = folio.Page;
                }
            }

            return page;
        }

        /// <summary>Binds both hands to their laser renderers.</summary>
        /// <param name="left">Renderer for the left hand.</param>
        /// <param name="right">Renderer for the right hand.</param>
        internal void Bind(LineRenderer left, LineRenderer right)
        {
            QuestInteractionSource.DisableGameInteractions();
            this._leftGrab.PairWith(this._rightGrab);
            this._leftGrab.BindReach(left);
            this._rightGrab.BindReach(right);
        }

        /// <summary>Samples the hands for gameplay.</summary>
        /// <param name="head">The first-person viewpoint.</param>
        /// <param name="left">The left hand source.</param>
        /// <param name="right">The optional right hand source.</param>
        internal void SampleTrackedHands(
            Transform head,
            GrimoireHandInput left,
            GrimoireHandInput right
        )
        {
            // Index pinch stays available for grabbing. Middle opens the menu.
            float hold = GameConfiguration.Float(SettingId.Ui_Update_PollArg4);
            left.Poll(true, head, HandFinger.Middle, hold, this._leftGrab.Busy);
            if (right)
            {
                right.Poll(
                    false,
                    head,
                    HandFinger.Middle,
                    hold,
                    this._rightGrab.Busy
                );
            }
        }

        /// <summary>Resolves book targets before item selection.</summary>
        /// <param name="head">The tracked headset transform.</param>
        /// <param name="left">The left hand observation.</param>
        /// <param name="right">The right hand observation.</param>
        /// <param name="menu">The active menu page, if present.</param>
        /// <param name="folios">Station books available during the run.</param>
        internal void PollPointers(
            Transform head,
            IGameHand left,
            IGameHand right,
            RectTransform menu,
            PuzzleFolio[] folios
        )
        {
            RectTransform leftPage = menu;
            RectTransform rightPage = menu;
            if (!menu && folios != null)
            {
                leftPage =
                    this._leftPointer.PinnedPage
                    ?? FolioPage(left, head, folios);
                rightPage =
                    this._rightPointer.PinnedPage
                    ?? FolioPage(right, head, folios);
            }

            this._leftPointer.Poll(
                left,
                this._leftGrab.Busy ? null : leftPage,
                head
            );
            this._rightPointer.Poll(
                right,
                this._rightGrab.Busy ? null : rightPage,
                head
            );
        }

        /// <summary>Routes the hands to the shared item controllers.</summary>
        /// <param name="left">The left hand observation.</param>
        /// <param name="right">The right hand observation.</param>
        /// <param name="playing">Whether item interaction is enabled.</param>
        internal void PollItems(IGameHand left, IGameHand right, bool playing)
        {
            if (!playing)
            {
                PreviewBookRay(left, this._leftGrab, this._leftPointer);
                PreviewBookRay(right, this._rightGrab, this._rightPointer);
                return;
            }

            HandGrabInput.Poll(
                left,
                this._leftGrab,
                this._rightGrab.Held,
                true,
                this._leftPointer
            );
            HandGrabInput.Poll(
                right,
                this._rightGrab,
                this._leftGrab.Held,
                false,
                this._rightPointer
            );
            this._leftGrab.UpdateSupport();
            this._rightGrab.UpdateSupport();
        }

        /// <summary>Moves held items during the physics update.</summary>
        internal void Move()
        {
            this._leftGrab.Move();
            this._rightGrab.Move();
        }

        /// <summary>Releases both hands without throwing their items.</summary>
        internal void Cancel()
        {
            this._leftGrab.Cancel();
            this._rightGrab.Cancel();
        }

        /// <summary>Uses the shared hand ray during menus and pause.</summary>
        /// <param name="hand">The current tracked hand.</param>
        /// <param name="grab">The beam owner used in gameplay.</param>
        /// <param name="pointer">The same hand's active book target.</param>
        private static void PreviewBookRay(
            IGameHand hand,
            HandItemController grab,
            GrimoirePointerController pointer
        )
        {
            if (grab.Busy)
            {
                grab.Cancel();
            }

            Pose? aim = hand?.Tracked == true ? pointer.ActiveAim : null;
            grab.ShowInterfaceBeam(aim, pointer.BeamPoint(aim));
        }
    }
}
