namespace Project.Interface
{
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Lights the sculpted face of a button when targeted.</summary>
    internal sealed class GrimoireButton : Button
    {
        private MeshRenderer _relief;
        private Material _resting;
        private Material _lit;

        /// <summary>Associates the button with its real geometry.</summary>
        /// <param name="relief">The beveled metal face.</param>
        /// <param name="lit">The shared illuminated finish.</param>
        internal void BindRelief(MeshRenderer relief, Material lit)
        {
            this._relief = relief;
            this._resting = relief.sharedMaterial;
            this._lit = lit;
            this.DoStateTransition(this.currentSelectionState, true);
        }

        /// <inheritdoc/>
        protected override void DoStateTransition(
            SelectionState state,
            bool instant
        )
        {
            if (!this._relief)
            {
                base.DoStateTransition(state, instant);
                return;
            }

            bool targeted =
                state is SelectionState.Highlighted or SelectionState.Pressed;
            this._relief.sharedMaterial = targeted ? this._lit : this._resting;
        }
    }
}
