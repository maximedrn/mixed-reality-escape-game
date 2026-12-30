#if UNITY_EDITOR
namespace Project.Interface
{
    using System;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Interface.Constants.MonsterObservationConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Moves a simulated player while preserving a separate camera.
    /// </summary>
    internal sealed class DesktopMonsterObserver : IDisposable
    {
        private readonly Transform _camera;
        private readonly DesktopRoomWalker _walker;
        private readonly float _initialYaw;
        private float _elapsed;

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="DesktopMonsterObserver"/>
        /// class with a separate visible dummy.
        /// </summary>
        /// <param name="camera">The spectator camera in the room.</param>
        /// <param name="room">The calibrated architecture for movement.</param>
        internal DesktopMonsterObserver(Transform camera, Transform room)
        {
            this._camera = camera;
            this.Target = new GameObject(
                nameof(DesktopMonsterObserver)
            ).transform;
            this.Target.SetPositionAndRotation(
                camera.position,
                camera.rotation
            );
            this._initialYaw = camera.eulerAngles.y;
            this._walker = new DesktopRoomWalker(this.Target, room);
            GameObject avatar = GameObject.CreatePrimitive(
                PrimitiveType.Capsule
            );
            Object.Destroy(avatar.GetComponent<Collider>());
            avatar.transform.SetParent(this.Target, false);
            avatar.transform.localPosition =
                Vector3.down * (AvatarHeight * UnitConstants.Half);
            avatar.transform.localScale = new Vector3(
                AvatarWidth,
                AvatarHeight * UnitConstants.Half,
                AvatarWidth
            );
            camera.position +=
                (camera.right * SpectatorOffset) + (Vector3.up * SpectatorRise);
        }

        /// <summary>Gets the target seen by the production AI.</summary>
        internal Transform Target { get; }

        /// <inheritdoc/>
        public void Dispose() => Object.Destroy(this.Target.gameObject);

        /// <summary>
        /// Moves the dummy and turns the camera to follow it.
        /// </summary>
        /// <param name="playing">Whether the round is active.</param>
        /// <param name="delta">Unscaled simulation step in seconds.</param>
        internal void Tick(bool playing, float delta)
        {
            if (playing)
            {
                this._elapsed += delta;
                float segment = this._elapsed / Segment;
                float yaw = this._initialYaw + (Mathf.Floor(segment) * Corner);
                this.Target.rotation = Quaternion.RotateTowards(
                    this.Target.rotation,
                    Quaternion.Euler(0f, yaw, 0f),
                    TurnRate * delta
                );
                bool moving = segment - Mathf.Floor(segment) < Rest;
                this._walker.Move(
                    moving ? Vector2.up * Stride : Vector2.zero,
                    false,
                    delta
                );
            }

            Vector3 aim = this.Target.position - this._camera.position;
            if (aim.sqrMagnitude > Mathf.Epsilon)
            {
                this._camera.rotation = Quaternion.Slerp(
                    this._camera.rotation,
                    Quaternion.LookRotation(aim),
                    ViewSmoothing * delta
                );
            }
        }
    }
}
#endif
