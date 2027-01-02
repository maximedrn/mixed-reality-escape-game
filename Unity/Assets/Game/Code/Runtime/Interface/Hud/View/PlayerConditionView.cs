namespace Project.Interface
{
    using UnityEngine;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Connects the player's remaining hearts to the injury prefab.</summary>
    public sealed class PlayerConditionView : MonoBehaviour
    {
        private PlayerInjuryEffect _effect;

        /// <summary>Prepares one reusable instance before the first hit.</summary>
        private void Awake()
        {
            GameObject prefab = Resources.Load<GameObject>(PrefabResource);
            if (prefab)
            {
                this._effect = Instantiate(prefab, this.transform)
                    .GetComponent<PlayerInjuryEffect>();
            }
        }

        /// <summary>Updates the active camera and injury severity.</summary>
        /// <param name="view">The camera that is rendering gameplay.</param>
        /// <param name="hearts">The player's remaining hearts.</param>
        internal void Show(Camera view, int hearts)
        {
            if (!this._effect)
            {
                return;
            }

            if (view && hearts is BloodHearts or CriticalHearts)
            {
                this._effect.Show(view, hearts == CriticalHearts);
            }
            else
            {
                this._effect.Hide();
            }
        }

        /// <summary>Clears the effect when gameplay feedback is disabled.</summary>
        private void OnDisable()
        {
            if (this._effect)
            {
                this._effect.Hide();
            }
        }
    }
}
