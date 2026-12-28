namespace Project.Editor
{
    using System.Collections.Generic;
    using System.Linq;
    using UnityEngine;
    using static Project.Editor.Constants.ScanSpaceAlignmentConstants;
    using Wall = Project.Editor.ScanSpaceRoom.Wall;

    /// <summary>
    /// Registers wall segments using a rigid horizontal transform and a
    /// measured floor height.
    /// </summary>
    internal sealed class ScanSpaceAlignment
    {
        private readonly ScanSpaceRoom.Plan _source;

        private readonly ScanSpaceRoom.Plan _target;
        private readonly Sample[] _sourceSamples;
        private readonly Sample[] _targetSamples;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScanSpaceAlignment"/>
        /// class.
        /// </summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="target">The destination of the operation.</param>
        public ScanSpaceAlignment(
            ScanSpaceRoom.Plan source,
            ScanSpaceRoom.Plan target
        )
        {
            this._source = source;
            this._target = target;
            this._sourceSamples = SampleWalls(source.Walls);
            this._targetSamples = SampleWalls(target.Walls);
        }

        /// <summary>Finds candidates.</summary>
        /// <returns>The resulting fit array.</returns>
        public Fit[] FindCandidates()
        {
            List<Fit> candidates = new List<Fit>();
            this.CollectWallCandidates(candidates);

            List<Fit> seeds = new List<Fit>();
            foreach (Fit fit in candidates.OrderBy(candidate => candidate.Cost))
            {
                if (
                    seeds.Any(candidate =>
                        Similar(
                            candidate.Pose,
                            fit.Pose,
                            FindCandidatesSimilarArgument3,
                            FindCandidatesSimilarArgument4
                        )
                    )
                )
                {
                    continue;
                }

                seeds.Add(fit);
                if (seeds.Count == FindCandidatesValue2)
                {
                    break;
                }
            }

            List<Fit> result = new List<Fit>();
            foreach (
                Fit fit in seeds
                    .Select(seed => this.Refine(seed))
                    .OrderBy(candidate => candidate.Cost)
            )
            {
                if (
                    result.Any(candidate =>
                        Similar(
                            candidate.Pose,
                            fit.Pose,
                            FindCandidatesSimilarArgument32,
                            FindCandidatesSimilarArgument4
                        )
                    )
                )
                {
                    continue;
                }

                result.Add(fit);
                if (result.Count == FindCandidatesValue3)
                {
                    break;
                }
            }

            return result.ToArray();
        }

        /// <summary>Computes evaluate.</summary>
        /// <param name="pose">The pose.</param>
        /// <returns>The resulting fit.</returns>
        public Fit Evaluate(Pose pose)
        {
            float total = 0f;
            float matched = 0f;
            float matchedError = 0f;
            float error = 0f;
            Accumulate(
                this._sourceSamples,
                this._target.Walls,
                pose.Yaw,
                Flat(pose.Offset)
            );
            Accumulate(
                this._targetSamples,
                this._source.Walls,
                -pose.Yaw,
                Rotate(-Flat(pose.Offset), -pose.Yaw)
            );
            return new Fit
            {
                Pose = pose,
                Coverage = matched / total,
                Rms =
                    matched > 0f
                        ? Mathf.Sqrt(matchedError / matched)
                        : float.PositiveInfinity,
                Cost = Mathf.Sqrt(error / total),
            };

            void Accumulate(
                Sample[] samples,
                List<Wall> walls,
                float yaw,
                Vector2 translation
            )
            {
                foreach (Sample sample in samples)
                {
                    Vector2 point = Rotate(sample.Point, yaw) + translation;
                    float squared = Nearest(
                        point,
                        Rotate(sample.Direction, yaw),
                        walls,
                        out _
                    );
                    total += sample.Weight;
                    error +=
                        Mathf.Min(squared, MaximumDistance * MaximumDistance)
                        * sample.Weight;
                    if (squared > MatchDistance * MatchDistance)
                    {
                        continue;
                    }

                    matched += sample.Weight;
                    matchedError += squared * sample.Weight;
                }
            }
        }

        /// <summary>Samples walls.</summary>
        /// <param name="walls">The walls.</param>
        /// <returns>The resulting sample array.</returns>
        private static Sample[] SampleWalls(IEnumerable<Wall> walls)
        {
            List<Sample> samples = new List<Sample>();
            foreach (Wall wall in walls)
            {
                int count = Mathf.Clamp(
                    Mathf.CeilToInt(wall.Length / MatchDistance),
                    FindCandidatesValue,
                    SampleWallsCount
                );
                for (int i = 0; i < count; i++)
                {
                    samples.Add(
                        new Sample(
                            Vector2.Lerp(
                                wall.Start,
                                wall.End,
                                (i + SampleWallsLerpArgument3) / count
                            ),
                            wall.Direction,
                            wall.Length / count
                        )
                    );
                }
            }

            return samples.ToArray();
        }

        /// <summary>Computes nearest.</summary>
        /// <param name="point">The point being evaluated.</param>
        /// <param name="direction">The direction.</param>
        /// <param name="walls">The walls.</param>
        /// <param name="closest">Receives the closest.</param>
        /// <returns>The resulting float.</returns>
        private static float Nearest(
            Vector2 point,
            Vector2 direction,
            List<Wall> walls,
            out Vector2 closest
        )
        {
            float error = float.PositiveInfinity;
            closest = default;
            foreach (Wall wall in walls)
            {
                Vector2 segment = wall.End - wall.Start;
                if (
                    Mathf.Abs(Vector2.Dot(direction, wall.Direction))
                    < MinimumDirectionDot
                )
                {
                    continue;
                }

                float t = Mathf.Clamp01(
                    Vector2.Dot(point - wall.Start, segment)
                        / segment.sqrMagnitude
                );
                Vector2 projected = wall.Start + (segment * t);
                float squared = (point - projected).sqrMagnitude;
                if (squared >= error)
                {
                    continue;
                }

                error = squared;
                closest = projected;
            }

            return error;
        }

        /// <summary>Computes similar.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <param name="distance">The distance.</param>
        /// <param name="degrees">The degrees.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool Similar(
            Pose a,
            Pose b,
            float distance,
            float degrees
        ) =>
            Vector3.Distance(a.Offset, b.Offset) < distance
            && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, b.Yaw)) < degrees;

        /// <summary>Computes flat.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting vector 2.</returns>
        private static Vector2 Flat(Vector3 value) => new(value.x, value.z);

        /// <summary>Computes angle.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting float.</returns>
        private static float Angle(Vector2 value)
        {
            float east = value.x;
            float north = value.y;
            return Mathf.Atan2(east, north) * Mathf.Rad2Deg;
        }

        /// <summary>Rotates.</summary>
        /// <param name="value">The value.</param>
        /// <param name="yaw">The yaw.</param>
        /// <returns>The resulting vector 2.</returns>
        private static Vector2 Rotate(Vector2 value, float yaw)
        {
            float angle = yaw * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(angle);
            float sine = Mathf.Sin(angle);
            return new Vector2(
                (cosine * value.x) + (sine * value.y),
                (-sine * value.x) + (cosine * value.y)
            );
        }

        /// <summary>Computes refine.</summary>
        /// <param name="initial">The initial.</param>
        /// <returns>The resulting fit.</returns>
        private Fit Refine(Fit initial)
        {
            Fit best = initial;
            List<Pair> pairs = new List<Pair>();
            this.RefineWallPairs(ref best, pairs);

            return best;
        }

        /// <summary>
        /// Generates candidate transforms from matching wall orientations.
        /// </summary>
        /// <param name="candidates">The candidates.</param>
        private void CollectWallCandidates(List<Fit> candidates)
        {
            foreach (Wall a in this._source.Walls)
            {
                foreach (Wall b in this._target.Walls)
                {
                    for (
                        int direction = 0;
                        direction < FindCandidatesValue;
                        direction++
                    )
                    {
                        float target2 =
                            Angle(b.Direction)
                            - Angle(a.Direction)
                            + (direction * FindCandidatesYaw);
                        float yaw = Mathf.DeltaAngle(0f, target2);
                        Vector2 bStart = direction == 0 ? b.Start : b.End;
                        Vector2 bEnd = direction == 0 ? b.End : b.Start;
                        Add(a.Center, b.Center);
                        Add(a.Start, bStart);
                        Add(a.End, bEnd);

                        void Add(Vector2 from, Vector2 to)
                        {
                            Vector2 offset = to - Rotate(from, yaw);
                            float pointY =
                                this._target.Floor - this._source.Floor;
                            candidates.Add(
                                this.Evaluate(
                                    new Pose
                                    {
                                        Yaw = yaw,
                                        Offset = new Vector3(
                                            offset.x,
                                            pointY,
                                            offset.y
                                        ),
                                    }
                                )
                            );
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Iteratively improves the alignment using matched wall pairs.
        /// </summary>
        /// <param name="best">The best updated by this operation.</param>
        /// <param name="pairs">The pairs.</param>
        private void RefineWallPairs(ref Fit best, List<Pair> pairs)
        {
            for (
                int iteration = 0;
                iteration < FindCandidatesValue3;
                iteration++
            )
            {
                Pose pose = best.Pose;
                Vector2 offset = Flat(pose.Offset);
                pairs.Clear();
                this.CollectRefinementPairs(pose, offset, pairs);

                if (pairs.Count < RefineValue)
                {
                    break;
                }

                float weight = pairs.Sum(pair => pair.Weight);
                Vector2 fromCenter = Vector2.zero;
                Vector2 toCenter = Vector2.zero;
                foreach (Pair pair in pairs)
                {
                    fromCenter += pair.From * pair.Weight;
                    toCenter += pair.To * pair.Weight;
                }

                fromCenter /= weight;
                toCenter /= weight;
                float dot = 0f;
                float cross = 0f;
                foreach (Pair pair in pairs)
                {
                    Vector2 from = pair.From - fromCenter;
                    Vector2 to = pair.To - toCenter;
                    dot += Vector2.Dot(from, to) * pair.Weight;
                    cross += ((from.y * to.x) - (from.x * to.y)) * pair.Weight;
                }

                float yaw = Mathf.Atan2(cross, dot) * Mathf.Rad2Deg;
                Vector2 translation = toCenter - Rotate(fromCenter, yaw);
                Fit refined = this.Evaluate(
                    new Pose
                    {
                        Yaw = yaw,
                        Offset = new Vector3(
                            translation.x,
                            pose.Offset.y,
                            translation.y
                        ),
                    }
                );
                if (refined.Cost >= best.Cost - RefineValue2)
                {
                    break;
                }

                best = refined;
            }
        }

        /// <summary>
        /// Collects nearby wall sample correspondences in both scan directions.
        /// </summary>
        /// <param name="pose">The pose.</param>
        /// <param name="offset">The offset.</param>
        /// <param name="pairs">The pairs.</param>
        private void CollectRefinementPairs(
            Pose pose,
            Vector2 offset,
            List<Pair> pairs
        )
        {
            foreach (Sample sample in this._sourceSamples)
            {
                Vector2 point = Rotate(sample.Point, pose.Yaw) + offset;
                if (
                    Nearest(
                        point,
                        Rotate(sample.Direction, pose.Yaw),
                        this._target.Walls,
                        out Vector2 closest
                    )
                    < FindCandidatesSimilarArgument3
                        * FindCandidatesSimilarArgument3
                )
                {
                    pairs.Add(new Pair(sample.Point, closest, sample.Weight));
                }
            }

            foreach (Sample sample in this._targetSamples)
            {
                Vector2 point = Rotate(sample.Point - offset, -pose.Yaw);
                if (
                    Nearest(
                        point,
                        Rotate(sample.Direction, -pose.Yaw),
                        this._source.Walls,
                        out Vector2 closest
                    )
                    < FindCandidatesSimilarArgument3
                        * FindCandidatesSimilarArgument3
                )
                {
                    pairs.Add(new Pair(closest, sample.Point, sample.Weight));
                }
            }
        }

        /// <summary>Represents pose data.</summary>
        internal struct Pose
        {
            /// <summary>Stores the yaw.</summary>
            public float Yaw;

            /// <summary>Stores the offset.</summary>
            public Vector3 Offset;

            /// <summary>Gets the rotation.</summary>
            public Quaternion Rotation => Quaternion.Euler(0f, this.Yaw, 0f);

            /// <summary>Applies.</summary>
            /// <param name="point">The point being evaluated.</param>
            /// <returns>The resulting vector 3.</returns>
            public Vector3 Apply(Vector3 point) =>
                (this.Rotation * point) + this.Offset;
        }

        /// <summary>Represents fit data.</summary>
        internal struct Fit
        {
            /// <summary>Stores the pose.</summary>
            public Pose Pose;

            /// <summary>Stores the coverage.</summary>
            public float Coverage;

            /// <summary>Stores the RMS.</summary>
            public float Rms;

            /// <summary>Stores the cost.</summary>
            public float Cost;

            /// <summary>Gets a value indicating whether good.</summary>
            public bool Good =>
                this.Coverage >= MaximumDistance && this.Rms <= GoodValue2;
        }

        /// <summary>Represents sample data.</summary>
        private readonly struct Sample
        {
            /// <summary>Stores the point.</summary>
            public readonly Vector2 Point;

            /// <summary>Stores the direction.</summary>
            public readonly Vector2 Direction;

            /// <summary>Stores the weight.</summary>
            public readonly float Weight;

            /// <summary>
            /// Initializes a new instance of the <see cref="Sample"/> struct.
            /// </summary>
            /// <param name="point">The point being evaluated.</param>
            /// <param name="direction">The direction.</param>
            /// <param name="weight">The weight.</param>
            public Sample(Vector2 point, Vector2 direction, float weight)
            {
                this.Point = point;
                this.Direction = direction;
                this.Weight = weight;
            }
        }

        /// <summary>Represents pair data.</summary>
        private readonly struct Pair
        {
            /// <summary>Stores the from.</summary>
            public readonly Vector2 From;

            /// <summary>Stores the to.</summary>
            public readonly Vector2 To;

            /// <summary>Stores the weight.</summary>
            public readonly float Weight;

            /// <summary>
            /// Initializes a new instance of the <see cref="Pair"/> struct.
            /// </summary>
            /// <param name="from">The from.</param>
            /// <param name="to">The to.</param>
            /// <param name="weight">The weight.</param>
            public Pair(Vector2 from, Vector2 to, float weight)
            {
                this.From = from;
                this.To = to;
                this.Weight = weight;
            }
        }
    }
}
