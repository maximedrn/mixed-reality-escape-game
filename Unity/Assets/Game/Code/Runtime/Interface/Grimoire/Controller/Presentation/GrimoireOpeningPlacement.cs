namespace Project.Interface
{
    using Project.Core;
    using Project.Core.Configuration;
    using UnityEngine;

    public sealed partial class GrimoireController
    {
        private const string OpeningCue = "Effects/Audio/GrimoireCall";
        private const float NearCueDistance = .7f;
        private const float FarCueDistance = 5f;

        private bool _openingBookPending = true;
        private bool _hasOpeningPose;
        private Pose _openingPose;
        private AudioSource _openingAudio;

        /// <summary>Places the book once when the starting view is ready.</summary>
        /// <param name="head">The localized player view.</param>
        private void UpdateOpeningBook(Transform head)
        {
            if (
                !this._openingBookPending
                || this._menuPreview
                || !head
                || !this._prop
                || this.State != GameState.Ready
                || !this.IsLocalized
                || !ConfigurationReady
            )
            {
                return;
            }

            this._openingBookPending = false;
            this._hasOpeningPose = this._pauseZone.TryPlaceOpening(
                this._alignment,
                head,
                out this._openingPose
            );
            this.AnchorOpeningPage();
            this.PlayOpeningCue();
        }

        /// <summary>Keeps the selected stand anchored across page changes.</summary>
        private void AnchorOpeningPage()
        {
            if (this.State == GameState.Ready && this._hasOpeningPose)
            {
                this._prop.SetRuntimeAnchor(this._openingPose);
            }
            else
            {
                this._prop.UseAuthoredAnchor();
            }
        }

        /// <summary>Plays the discovery motif from the selected stand.</summary>
        private void PlayOpeningCue()
        {
            if (!this._openingAudio)
            {
                AudioClip cue = Resources.Load<AudioClip>(OpeningCue);
                if (!cue)
                {
                    return;
                }

                this._openingAudio =
                    this._prop.gameObject.AddComponent<AudioSource>();
                this._openingAudio.clip = cue;
                this._openingAudio.playOnAwake = false;
                this._openingAudio.spatialBlend = 1f;
                this._openingAudio.minDistance = NearCueDistance;
                this._openingAudio.maxDistance = FarCueDistance;
                this._openingAudio.rolloffMode = AudioRolloffMode.Linear;
                this._openingAudio.dopplerLevel = 0f;
                this._openingAudio.volume = GameConfiguration.Float(
                    SettingId.Ui_Book_OpeningCueVolume
                );
            }

            this._openingAudio.Play();
        }

        /// <summary>Ends the discovery sound on leaving the opening menu.</summary>
        private void StopOpeningCue()
        {
            if (this._openingAudio && this._openingAudio.isPlaying)
            {
                this._openingAudio.Stop();
            }
        }
    }
}
