namespace Project.Interface
{
    using System.Collections.Generic;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Interface.Constants.PuzzlePracticeConstants;

    /// <summary>Moves a practice fixture in the tracked floor frame.</summary>
    public sealed class PuzzlePracticePlacement : MonoBehaviour
    {
        private readonly List<Rigidbody> _bodies = new();
        private readonly List<Pose> _bodyPoses = new();

        [SerializeField]
        private Transform _focus;

        [SerializeField]
        private MeshFilter _bench;

        [SerializeField]
        private Transform _chainMount;

        [SerializeField]
        private float _hookOffset;

        /// <summary>Gets the position used to detect a turn away.</summary>
        internal Vector3 Focus => this._focus.position;

        /// <summary>Connects the controls to the matching support.</summary>
        /// <param name="focus">The authored centre of the puzzle.</param>
        /// <param name="bench">Optional fitted workbench.</param>
        /// <param name="chain">Optional mount and spring mechanism.</param>
        public void Configure(
            Transform focus,
            MeshFilter bench,
            SpringChainMotion chain
        )
        {
            this._focus = focus;
            this._bench = bench;
            ScrewCapContact[] caps =
                this.GetComponentsInChildren<ScrewCapContact>(true);
            foreach (ScrewCapContact cap in caps)
            {
                cap.BindReleaseFrame(this.transform);
            }

            if (chain)
            {
                this._chainMount = chain.transform;
                this._hookOffset = this
                    ._chainMount.InverseTransformPoint(chain.Hook.position)
                    .y;
            }
        }

        /// <summary>Sets the fixture height from the initial floor pose.</summary>
        /// <param name="floor">Floor-level pose underneath the player.</param>
        /// <param name="eyeHeight">Viewer height above the selected floor.</param>
        internal void Fit(Pose floor, float eyeHeight)
        {
            this.FitHeight(eyeHeight);
            this.Move(floor);
        }

        /// <summary>Repositions the room while keeping the fitted height.</summary>
        /// <param name="heading">The new horizontal headset frame.</param>
        internal void Recenter(Pose heading)
        {
            heading.position.y = this.transform.position.y;
            this.Move(heading);
        }

        /// <summary>Sets the fixture height within its floor frame.</summary>
        /// <param name="part">The part that can move vertically.</param>
        /// <param name="height">Height above its parent origin.</param>
        private static void SetLocalHeight(Transform part, float height)
        {
            Vector3 position = part.localPosition;
            position.y = height;
            part.localPosition = position;
        }

        /// <summary>Moves the floor and loose pieces as a single frame.</summary>
        /// <param name="target">Destination pose of the room.</param>
        private void Move(Pose target)
        {
            Vector3 origin = this.transform.position;
            Quaternion turn =
                target.rotation * Quaternion.Inverse(this.transform.rotation);
            this.GetComponentsInChildren(true, this._bodies);
            this._bodyPoses.Clear();
            foreach (Rigidbody body in this._bodies)
            {
                Transform part = body.transform;
                this._bodyPoses.Add(new Pose(part.position, part.rotation));
            }

            this.transform.SetPositionAndRotation(
                target.position,
                target.rotation
            );
            for (int i = 0; i < this._bodies.Count; i++)
            {
                Rigidbody body = this._bodies[i];
                if (!body.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // Use the poses saved before moving the parent hierarchy.
                Pose pose = this._bodyPoses[i];
                body.position =
                    target.position + (turn * (pose.position - origin));
                body.rotation = turn * pose.rotation;
                if (!body.isKinematic)
                {
                    body.linearVelocity = turn * body.linearVelocity;
                    body.angularVelocity = turn * body.angularVelocity;
                }
            }

            Physics.SyncTransforms();
        }

        /// <summary>Adjusts the reachable points above the floor.</summary>
        /// <param name="eyeHeight">Eye height relative to the floor.</param>
        private void FitHeight(float eyeHeight)
        {
            if (this._bench)
            {
                this.FitBench(
                    Mathf.Clamp(
                        eyeHeight - BenchDrop,
                        MinBenchHeight,
                        MaxBenchHeight
                    )
                );
                return;
            }

            if (this._chainMount)
            {
                float height = Mathf.Clamp(
                    eyeHeight - HookDrop,
                    MinHookHeight,
                    MaxHookHeight
                );
                SetLocalHeight(this._chainMount, height - this._hookOffset);
            }
        }

        /// <summary>Raises the surface with the legs on the floor.</summary>
        /// <param name="height">Target height of the tabletop.</param>
        private void FitBench(float height)
        {
            Bounds bounds = this._bench.sharedMesh.bounds;
            Transform frame = this._bench.transform;
            Vector3 scale = frame.localScale;
            scale.y = height / bounds.size.y;
            frame.localScale = scale;
            SetLocalHeight(frame, -bounds.min.y * scale.y);
            SetLocalHeight(this._focus, height);
        }
    }
}
