namespace Project.Monster
{
    using System;
    using Project.Core.Constants;
    using Project.Monster.Constants;
    using Unity.Collections;
    using UnityEngine;
    using UnityEngine.Animations.Rigging;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;

    /// <summary>Retargets the arm after ground and torso corrections.</summary>
    internal sealed class MonsterStrikeArm : IDisposable
    {
        private readonly Transform _shoulder;
        private readonly Transform _elbow;
        private readonly Transform _wrist;
        private readonly Transform _knuckle;
        private readonly MonsterFingerContact[] _digits;
        private readonly float _response;
        private readonly float _reserve;
        private readonly float _bias;
        private readonly float _tolerance;
        private readonly int _iterations;
        private NativeArray<Vector3> _links;
        private NativeArray<float> _lengths;
        private Transform _headset;
        private Vector3 _aim;
        private bool _committed;
        private bool _grip;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterStrikeArm"/>
        /// class from the avatar's right arm.
        /// </summary>
        /// <param name="animator">Animator owning the imported bones.</param>
        internal MonsterStrikeArm(Animator animator)
        {
            Transform[] bones = animator.GetComponentsInChildren<Transform>(
                true
            );
            const string side = MonsterContactConstants.Right;
            this._shoulder = MonsterLimbSolver.Find(
                bones,
                side + MonsterContactConstants.Arm
            );
            this._elbow = MonsterLimbSolver.Find(
                bones,
                side + MonsterContactConstants.ForeArm
            );
            this._wrist = MonsterLimbSolver.Find(
                bones,
                side + MonsterContactConstants.Hand
            );
            this._knuckle = MonsterLimbSolver.Find(
                bones,
                side + MonsterContactConstants.Middle
            );
            this._digits = MonsterFingerContact.BindHand(bones, side);
            this._response = Float(Monster_Animation_Strike_AimResponse);
            this._reserve = Float(Monster_Animation_Strike_ReachReserve);
            this._bias = Float(Monster_Animation_Strike_ElbowBias);
            this._tolerance = Float(Monster_Animation_Strike_SolverTolerance);
            this._iterations = Integer(
                Monster_Animation_Strike_SolverIterations
            );
            if (this._shoulder && this._elbow && this._wrist && this._knuckle)
            {
                this._links = new NativeArray<Vector3>(
                    MonsterStrikeConstants.Joints,
                    Allocator.Persistent
                );
                this._lengths = new NativeArray<float>(
                    MonsterStrikeConstants.Joints,
                    Allocator.Persistent
                );
            }
        }

        /// <summary>Releases the reusable buffers owned by the arm.</summary>
        public void Dispose()
        {
            if (this._links.IsCreated)
            {
                this._links.Dispose();
                this._lengths.Dispose();
            }
        }

        /// <summary>Begins tracking the next swing's target.</summary>
        /// <param name="headset">Player's tracked head position.</param>
        /// <param name="grip">Whether the action is the neck grab.</param>
        internal void Begin(Transform headset, bool grip)
        {
            this._headset = headset;
            this._aim = headset.position;
            this._grip = grip;
            this._committed = false;
        }

        /// <summary>Stops corrections for the old action.</summary>
        internal void Clear() => this._headset = null;

        /// <summary>
        /// Samples aim and plans the planted-foot stance of the final grip.
        /// </summary>
        /// <param name="timing">Strike timing shared with playback.</param>
        /// <param name="phase">Clip phase sampled by the Animator.</param>
        /// <param name="dt">Elapsed time in seconds.</param>
        /// <returns>A reach request for the final grip.</returns>
        internal MonsterReach Prepare(
            MonsterStrikeTiming timing,
            float phase,
            float dt
        )
        {
            if (!this._headset || !this._links.IsCreated)
            {
                return default;
            }

            // Regular strikes commit before impact. Only a hold tracks again.
            if (!this._committed)
            {
                this._aim = Vector3.Lerp(
                    this._aim,
                    this._headset.position,
                    1f - Mathf.Exp(-this._response * dt)
                );
                this._committed = !this._grip && phase >= timing.AimStart;
            }

            if (!this._grip)
            {
                return default;
            }

            // Start the crouch before the hand has to reach the neck.
            float lead = Float(Monster_Animation_Reach_Anticipation);
            float weight = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(timing.AimStart - lead, timing.Impact, phase)
            );
            Vector3 shoulder = this._shoulder.position;
            Vector3 elbow = this._elbow.position;
            Vector3 wrist = this._wrist.position;
            float reach =
                Vector3.Distance(shoulder, elbow)
                + Vector3.Distance(elbow, wrist);
            return new MonsterReach(
                this.Neck(),
                Vector3.Lerp(wrist, this._knuckle.position, UnitConstants.Half),
                shoulder,
                reach,
                weight,
                float.PositiveInfinity
            );
        }

        /// <summary>Retargets a single frame of the authored strike.</summary>
        /// <param name="body">The monster's stable facing frame.</param>
        /// <param name="timing">Strike timing shared with playback.</param>
        /// <param name="phase">Clip phase sampled by the Animator.</param>
        internal void Apply(
            Transform body,
            MonsterStrikeTiming timing,
            float phase
        )
        {
            if (!this._headset || !this._links.IsCreated)
            {
                return;
            }

            float weight = timing.AimWeight(phase, this._grip);
            if (weight <= 0f)
            {
                return;
            }

            Vector3 point = this._grip ? this.Neck() : this._aim;

            Vector3 normal = point - this._shoulder.position;
            if (this._grip)
            {
                normal = Vector3.ProjectOnPlane(normal, Vector3.up);
            }

            float clearance = this._grip
                ? Float(Monster_Animation_Contact_NeckRadius)
                : Float(Monster_Animation_Strike_HelmetMargin);
            normal = -normal.normalized;
            Vector3 contact = point + (normal * clearance);
            Vector3 palm = this._knuckle.position - this._wrist.position;
            if (this._grip)
            {
                palm *= UnitConstants.Half;
            }

            Vector3 target = Vector3.Lerp(
                this._wrist.position,
                contact - palm,
                weight
            );
            if (!this.Solve(body, target, weight) || !this._grip)
            {
                return;
            }

            foreach (MonsterFingerContact digit in this._digits)
            {
                digit.Fit(contact, normal, Vector3.up, clearance, weight);
            }
        }

        /// <summary>Finds the neck beneath the tracked headset.</summary>
        /// <returns>The grip point in world space.</returns>
        private Vector3 Neck() =>
            this._aim
            - (Vector3.up * Float(Monster_Animation_Contact_NeckOffset));

        /// <summary>Solves the fixed arm chain with Unity's library.</summary>
        /// <param name="body">Frame for the outward elbow hint.</param>
        /// <param name="target">Weighted wrist position in world space.</param>
        /// <param name="weight">Blend from the authored pose.</param>
        /// <returns>Whether a pose was applied to the bones.</returns>
        private bool Solve(Transform body, Vector3 target, float weight)
        {
            Vector3 shoulder = this._shoulder.position;
            Vector3 elbow = this._elbow.position;
            Vector3 wrist = this._wrist.position;
            float upper = Vector3.Distance(shoulder, elbow);
            float lower = Vector3.Distance(elbow, wrist);
            float reach = upper + lower;
            Vector3 offset = target - shoulder;
            float distance = offset.magnitude;
            if (
                Mathf.Min(upper, lower) <= this._tolerance
                || distance <= this._tolerance
            )
            {
                return false;
            }

            float reserve =
                weight
                * Mathf.Min(
                    reach * this._reserve,
                    Mathf.Min(upper, lower) * UnitConstants.Half
                );
            Vector3 axis = offset / distance;
            target =
                shoulder
                + (
                    axis
                    * Mathf.Clamp(
                        distance,
                        Mathf.Abs(upper - lower) + reserve,
                        reach - reserve
                    )
                );
            Vector3 outside = Vector3
                .ProjectOnPlane(body.right + Vector3.down, axis)
                .normalized;
            Vector3 authored = Vector3.ProjectOnPlane(elbow - shoulder, axis);
            Vector3 pole =
                authored.magnitude <= this._tolerance
                    ? outside
                    : Vector3
                        .Lerp(authored.normalized, outside, this._bias * weight)
                        .normalized;
            this._links[MonsterStrikeConstants.Shoulder] = shoulder;
            this._links[MonsterStrikeConstants.Elbow] = elbow;
            this._links[MonsterStrikeConstants.Wrist] = wrist;
            this._lengths[MonsterStrikeConstants.Shoulder] = upper;
            this._lengths[MonsterStrikeConstants.Elbow] = lower;
            bool moved = AnimationRuntimeUtils.SolveFABRIK(
                ref this._links,
                ref this._lengths,
                target,
                this._tolerance,
                reach,
                this._iterations
            );
            if (!moved)
            {
                return true;
            }

            Vector3 solved = this._links[MonsterStrikeConstants.Wrist];
            Vector3 middle =
                this._links[MonsterStrikeConstants.Elbow] - shoulder;
            Vector3 span = solved - shoulder;
            Vector3 bend = Vector3.ProjectOnPlane(pole, span).normalized;
            Vector3 along = Vector3.Project(middle, span);

            // Rotate the bend around the solved axis to preserve both lengths.
            Vector3 joint =
                bend.sqrMagnitude > 0f
                    ? shoulder + along + (bend * (middle - along).magnitude)
                    : shoulder + middle;
            MonsterLimbSolver.Apply(
                this._shoulder,
                this._elbow,
                this._wrist,
                joint,
                solved,
                this._wrist.rotation
            );
            return true;
        }
    }
}
