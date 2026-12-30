namespace Project.Puzzles
{
    using UnityEngine;

    /// <summary>Builds isolated notes for live game events.</summary>
    internal static class EscapeTone
    {
        /// <summary>
        /// Produces a short envelope without a recorded tune.
        /// </summary>
        /// <param name="frequency">The frequency in hertz.</param>
        /// <returns>A local, mono gameplay cue.</returns>
        internal static AudioClip Create(float frequency)
        {
            int sampleRate = AlchemyConstants.ToneSampleRate;
            float[] data = new float[
                Mathf.RoundToInt(sampleRate * AlchemyConstants.ToneLength)
            ];
            for (int i = 0; i < data.Length; i++)
            {
                float seconds = (float)i / sampleRate;
                float age = (float)i / data.Length;
                data[i] =
                    AlchemyConstants.ToneVolume
                    * Mathf.Sin(Mathf.PI * age)
                    * Mathf.Sin(seconds * frequency * (Mathf.PI + Mathf.PI));
            }

            AudioClip clip = AudioClip.Create(
                nameof(EscapeTone),
                data.Length,
                1,
                sampleRate,
                false
            );
            clip.SetData(data, 0);
            return clip;
        }
    }
}
