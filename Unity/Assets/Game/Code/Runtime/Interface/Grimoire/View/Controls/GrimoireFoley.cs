namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Short diegetic sounds shared by the main and puzzle books.</summary>
    internal static class GrimoireFoley
    {
        private const string Root = "Effects/Audio/Grimoire/";
        private const float NearDistance = .7f;
        private const float FarDistance = 4.5f;

        private static AudioClip _page;
        private static AudioClip _press;
        private static AudioClip _summon;
        private static AudioClip _dissolve;

        internal static AudioClip Page =>
            _page ??= Resources.Load<AudioClip>(Root + "ParchmentTurn");

        internal static AudioClip Press =>
            _press ??= Resources.Load<AudioClip>(Root + "SealPress");

        internal static AudioClip Summon =>
            _summon ??= Resources.Load<AudioClip>(Root + "DustGather");

        internal static AudioClip Dissolve =>
            _dissolve ??= Resources.Load<AudioClip>(Root + "DustDissolve");

        /// <summary>Plays at the book and keeps navigation audible during pause.</summary>
        internal static void Play(
            GameObject emitter,
            ref AudioSource source,
            AudioClip clip
        )
        {
            if (!clip || !Application.isPlaying)
            {
                return;
            }

            if (!source)
            {
                source = emitter.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.ignoreListenerPause = true;
                source.spatialBlend = 1f;
                source.minDistance = NearDistance;
                source.maxDistance = FarDistance;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.dopplerLevel = 0f;
                source.volume = GameConfiguration.Float(
                    SettingId.Ui_Book_FoleyVolume
                );
            }

            source.PlayOneShot(clip);
        }
    }
}
