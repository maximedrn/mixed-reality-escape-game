namespace Project.Interface
{
    using Project.Interactions;
    using Project.Monster;
    using UnityEngine;

    /// <summary>Restore room-owned gameplay objects for the next run.</summary>
    internal static class RoomSessionReset
    {
        /// <summary>
        /// Restore physics, snapped parts and light switches.
        /// </summary>
        /// <param name="room">Root of the aligned scene content.</param>
        internal static void Restore(Transform room)
        {
            if (!room)
            {
                return;
            }

            // Include broken items because they were disabled at impact.
            ItemImpactEmitter[] items =
                room.GetComponentsInChildren<ItemImpactEmitter>(true);
            foreach (ItemImpactEmitter item in items)
            {
                item.ResetForSession();
            }

            foreach (
                ItemContact point in room.GetComponentsInChildren<ItemContact>(
                    true
                )
            )
            {
                point.ResetForSession();
            }

            MonsterRoomContacts.ResetOpenings(room);
            Physics.SyncTransforms();
        }
    }
}
