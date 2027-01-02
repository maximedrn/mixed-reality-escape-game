namespace Project.Interface
{
    using System;
    using Project.Core.Configuration;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Interface.Constants.PuzzleFolioLayout;

    /// <summary>A physical reference book that belongs to one puzzle.</summary>
    public sealed class PuzzleFolio : MonoBehaviour
    {
        [SerializeField]
        private GrimoireProp _prop;

        [SerializeField]
        private GrimoireView _view;

        [SerializeField]
        private EscapeMechanism _station;

        private bool _ready;
        private bool _clues;
        private bool _contrast;
        private bool _reducedMotion;

        /// <summary>Gets the page once it can accept hand input.</summary>
        internal RectTransform Page =>
            this._ready && !this._prop.IsTurningPage
                ? this._view.CurrentPage
                : null;

        /// <summary>
        /// Connects the room's authored book with its puzzle.
        /// </summary>
        /// <param name="prop">The miniature physical volume.</param>
        /// <param name="view">The world-space pages in the binding.</param>
        /// <param name="station">The source of the current run's clues.</param>
        public void Bind(
            GrimoireProp prop,
            GrimoireView view,
            EscapeMechanism station
        )
        {
            this._prop = prop;
            this._view = view;
            this._station = station;
        }

        /// <summary>
        /// Opens the book to the new run's first spread.
        /// </summary>
        /// <param name="contrast">
        /// The active reading contrast preference.
        /// </param>
        /// <param name="reduceMotion">Whether to skip page animations.</param>
        internal void ResetBook(bool contrast, bool reduceMotion)
        {
            this.gameObject.SetActive(true);
            if (!this._ready)
            {
                this._prop.BindStationary();
            }

            this._ready = true;
            this._contrast = contrast;
            this._reducedMotion = reduceMotion;
            this._prop.CancelTurn();
            this._clues = false;
            this.Render();
        }

        /// <summary>
        /// Scores this book for a nearby fingertip or hand ray.
        /// </summary>
        /// <param name="hand">The input hand in world space.</param>
        /// <param name="head">The player's viewpoint.</param>
        /// <returns>Smaller scores indicate a better candidate.</returns>
        internal float Score(IGameHand hand, Transform head)
        {
            RectTransform page = this.Page;
            if (!page || !head)
            {
                return float.PositiveInfinity;
            }

            Vector3 center = page.position;
            if (
                (center - head.position).sqrMagnitude
                > ReadingDistance * ReadingDistance
            )
            {
                return float.PositiveInfinity;
            }

            Vector3 tip = page.InverseTransformPoint(hand.IndexTip);
            Vector3 onPage = page.TransformPoint(tip.x, tip.y, 0f);
            float contact = (onPage - hand.IndexTip).sqrMagnitude;
            if (page.rect.Contains(tip) && contact <= TouchRadius * TouchRadius)
            {
                return contact;
            }

            Pose aim =
                hand.Aim
                ?? hand.NearAim
                ?? new Pose(head.position, head.rotation);
            Ray ray = new(aim.position, aim.rotation * Vector3.forward);
            Plane plane = new(page.forward, center);
            if (
                !plane.Raycast(ray, out float travel)
                || travel > ReadingDistance
            )
            {
                return float.PositiveInfinity;
            }

            Vector3 hit = ray.GetPoint(travel);
            Vector3 inside = page.InverseTransformPoint(hit);
            if (page.rect.Contains(inside))
            {
                return TouchRadius + travel;
            }

            return float.PositiveInfinity;
        }

        /// <summary>Keeps the printed recipe current while open.</summary>
        private void OnEnable()
        {
            if (this._station is AlchemyLab lab)
            {
                lab.RecipeChanged += this.Render;
            }

            if (this._station is BookCabinet cabinet)
            {
                cabinet.CluesChanged += this.RefreshBookClues;
            }
        }

        /// <summary>Releases the station subscription.</summary>
        private void OnDisable()
        {
            if (this._station is AlchemyLab lab)
            {
                lab.RecipeChanged -= this.Render;
            }

            if (this._station is BookCabinet cabinet)
            {
                cabinet.CluesChanged -= this.RefreshBookClues;
            }
        }

        /// <summary>Updates the colors on the open clues spread.</summary>
        private void RefreshBookClues()
        {
            if (this._ready)
            {
                this._prop.CancelTurn();
                this._view.FinishTurn();
                this.Render();
            }
        }

        /// <summary>Turns between instructions and this run's clues.</summary>
        private void Turn()
        {
            RectTransform oldPage = this._view.RetainPage();
            this._clues = !this._clues;
            bool reverse = !this._clues;
            this.Render();
            if (
                this._reducedMotion
                || !this._prop.TurnPage(
                    reverse,
                    this._view,
                    oldPage,
                    this._view.CurrentPage,
                    this._view.FinishTurn
                )
            )
            {
                this._view.FinishTurn();
            }
            else
            {
                this._view.ShowTurnSides(reverse);
            }
        }

        /// <summary>Typesets the current spread.</summary>
        private void Render()
        {
            this._view.gameObject.SetActive(true);
            this._view.Begin(this._contrast, animate: false);
            Vector2 page = this._view.PageSize;
            this._view.TextAt(
                this._station.Title,
                GrimoireController.ScaleJournalRect(page, Heading),
                BodyFont,
                true
            );
            this._view.EngravingAt(
                GrimoireController.ScaleJournalRect(page, Illustration),
                GrimoireController.Illustration(this._station.Folio)
            );
            BookCabinet cabinet = this._station as BookCabinet;
            string clues = cabinet ? string.Empty : this._station.JournalClues;
            if (this._station is AlchemyLab lab)
            {
                this._view.DrawRecipe(lab.Recipe);
            }
            else if (cabinet)
            {
                this._view.DrawBookClues(cabinet.Clues, cabinet.Pigments);
            }
            else
            {
                this._view.TextAt(
                    this._clues ? clues : this._station.Instructions,
                    GrimoireController.ScaleJournalRect(page, Notes),
                    BodyFont,
                    alignment: TextAnchor.MiddleLeft
                );
            }

            if (!cabinet && !string.IsNullOrEmpty(clues))
            {
                TextId direction = this._clues
                    ? TextId.Escape_Previous
                    : TextId.Escape_Next;
                this.Button(direction, TabSide, LowerPage, this.Turn);
            }
        }

        /// <summary>Fits a control into a large relative page corner.</summary>
        /// <param name="label">Localized label.</param>
        /// <param name="x">Horizontal fraction of the open spread.</param>
        /// <param name="y">Vertical fraction of the open spread.</param>
        /// <param name="action">The action selected by the hand.</param>
        private void Button(TextId label, float x, float y, Action action)
        {
            Vector2 page = this._view.PageSize;
            string caption = GameConfiguration.Text(label);
            Rect stamp = new(
                page.x * x,
                page.y * y,
                page.x * TabWidth,
                page.y * TabHeight
            );
            this._view.PaperButton(caption, stamp, action);
        }
    }
}
