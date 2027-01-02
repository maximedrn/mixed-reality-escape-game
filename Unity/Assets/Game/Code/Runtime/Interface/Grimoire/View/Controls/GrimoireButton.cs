namespace Project.Interface
{
    using System.Collections;
    using Project.Interface.Constants;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Lights the sculpted face of a button when targeted.</summary>
    internal sealed class GrimoireButton : Button
    {
        private MeshRenderer _relief;
        private Material[] _resting;
        private Material[] _hover;
        private Material[] _pressed;
        private ResponsiveButtonMesh _fit;
        private TMP_Text _caption;
        private GrimoireView _view;
        private SelectionState _visualState;
        private Coroutine _transition;
        private float _scale = 1f;

        /// <summary>Associates the button with its real geometry.</summary>
        /// <param name="relief">The beveled metal face.</param>
        /// <param name="fit">Fixed-size button hitbox and relief fit.</param>
        /// <param name="caption">Text on the button.</param>
        /// <param name="view">The shared theme and audio source owner.</param>
        /// <param name="materials">Cache of the illuminated finishes.</param>
        internal void BindRelief(
            MeshRenderer relief,
            ResponsiveButtonMesh fit,
            TMP_Text caption,
            GrimoireView view,
            GrimoireButtonMaterialFactory materials
        )
        {
            this._relief = relief;
            this._fit = fit;
            this._caption = caption;
            this._view = view;
            this._resting = relief.sharedMaterials;
            this._hover = new Material[this._resting.Length];
            this._pressed = new Material[this._resting.Length];
            GrimoireThemeConfig theme = view.Theme;
            Color hover = theme ? theme.Hover : GrimoireThemeDefaults.Amber;
            Color pressed = theme
                ? theme.Pressed
                : GrimoireThemeDefaults.Pressed;
            for (int i = 0; i < this._resting.Length; ++i)
            {
                Material source = this._resting[i];
                this._hover[i] = materials.Highlight(source, hover);
                this._pressed[i] = materials.Highlight(source, pressed);
            }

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

            GrimoireThemeConfig theme = this._view.Theme;
            bool hover =
                state is SelectionState.Highlighted or SelectionState.Selected;
            if (hover && this._visualState == SelectionState.Normal && theme)
            {
                this._view.PlayFeedback(theme.HoverSound);
            }

            this._visualState = state;
            this._relief.sharedMaterials = state switch
            {
                SelectionState.Pressed => this._pressed,
                _ when hover => this._hover,
                _ => this._resting,
            };
            Color disabled = theme
                ? theme.Disabled
                : GrimoireThemeDefaults.Disabled;
            Color ivory = theme ? theme.Ivory : GrimoireThemeDefaults.Ivory;
            this._caption.color =
                state == SelectionState.Disabled ? disabled : ivory;

            float hoverScale = theme
                ? theme.HoverScale
                : GrimoireThemeDefaults.HoverScale;
            float pressedScale = theme
                ? theme.PressedScale
                : GrimoireThemeDefaults.PressedScale;
            float scale = state switch
            {
                SelectionState.Pressed => pressedScale,
                _ when hover => hoverScale,
                _ => 1f,
            };
            this.SetScale(scale, instant);
        }

        /// <summary>Eases toward the new scale.</summary>
        /// <param name="scale">Desired visual scale.</param>
        /// <param name="instant">Whether the change should skip easing.</param>
        private void SetScale(float scale, bool instant)
        {
            if (this._transition != null)
            {
                this.StopCoroutine(this._transition);
                this._transition = null;
            }

            if (instant || !Application.isPlaying || !this.isActiveAndEnabled)
            {
                this.ApplyScale(scale);
            }
            else
            {
                this._transition = this.StartCoroutine(
                    this.AnimateScale(scale)
                );
            }
        }

        /// <summary>
        /// Eases only the visual parts, keeping the hitbox fixed.
        /// </summary>
        /// <param name="target">Requested visual size multiplier.</param>
        /// <returns>The brief unscaled animation.</returns>
        private IEnumerator AnimateScale(float target)
        {
            float from = this._scale;
            float age = 0f;
            while (age < GrimoireThemeDefaults.FeedbackSeconds)
            {
                age += Time.unscaledDeltaTime;
                this.ApplyScale(
                    Mathf.Lerp(
                        from,
                        target,
                        age / GrimoireThemeDefaults.FeedbackSeconds
                    )
                );
                yield return null;
            }

            this.ApplyScale(target);
            this._transition = null;
        }

        /// <summary>Changes the scale of the relief and its label.</summary>
        /// <param name="scale">Visual multiplier.</param>
        private void ApplyScale(float scale)
        {
            this._scale = scale;
            this._fit.SetEmphasis(scale);
            this._caption.transform.localScale = Vector3.one * scale;
        }
    }
}
