namespace Project.Editor
{
    using System.Linq;
    using Project.Interactions;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.RoomDecorationConstants;

    /// <summary>Binds the local Foley library to the fitted room.</summary>
    internal static class RoomSoundInstaller
    {
        /// <summary>
        /// Installs the shared voice pool and floor sampling.
        /// </summary>
        /// <param name="session">The scene's grimoire controller.</param>
        /// <param name="room">The calibrated architecture.</param>
        internal static void Configure(GameObject session, Transform room)
        {
            if (!session.TryGetComponent(out InteractionAudio sound))
            {
                sound = session.AddComponent<InteractionAudio>();
            }

            AudioClip[] clips = RoomSoundFiles
                .Select(file =>
                    SalonPuzzleArt.Load<AudioClip>(RoomSoundPath + file)
                )
                .ToArray();
            MeshCollider floor = room.GetComponentsInChildren<MeshCollider>(
                    true
                )
                .FirstOrDefault(candidate => candidate.name == Floor);
            sound.Bind(clips, floor);
            EditorUtility.SetDirty(sound);
            if (!session.TryGetComponent(out RoomAmbience ambience))
            {
                ambience = session.AddComponent<RoomAmbience>();
            }

            AudioClip[] noises = RoomNoises
                .Select(file =>
                    SalonPuzzleArt.Load<AudioClip>(AtmospherePath + file)
                )
                .ToArray();
            ambience.Bind(
                SalonPuzzleArt.Load<AudioClip>(AtmospherePath + RoomScore),
                noises,
                floor
            );
            EditorUtility.SetDirty(ambience);
        }
    }
}
