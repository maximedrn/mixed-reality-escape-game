namespace Project.Spatial.Infrastructure
{
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// Slow-moving low mist and suspended debris sampled inside the localized
    /// room.
    /// </summary>
    public sealed class RoomAtmosphere : MonoBehaviour
    {
        private readonly System.Random _random = new();
        private MRUKRoom _room;
        private Bounds _bounds;
        private Transform _sampleFrame;
        private ParticleSystem _mist;
        private ParticleSystem _dust;
        private int _mistCount;
        private int _dustCount;
        private float _nextRefill;

        /// <summary>
        /// Assigns the dependencies and settings used by the room atmosphere.
        /// </summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="mistMaterial">The mist material.</param>
        /// <param name="dustMaterial">The dust material.</param>
        internal void Configure(
            MRUKRoom room,
            Material mistMaterial,
            Material dustMaterial
        )
        {
            this._room = room;
            this.Configure(room.GetRoomBounds(), mistMaterial, dustMaterial);
        }

        /// <summary>
        /// Assigns the dependencies and settings used by the room atmosphere.
        /// </summary>
        /// <param name="worldBounds">The world bounds.</param>
        /// <param name="mistMaterial">The mist material.</param>
        /// <param name="dustMaterial">The dust material.</param>
        internal void Configure(
            Bounds worldBounds,
            Material mistMaterial,
            Material dustMaterial,
            Transform sampleFrame = null
        )
        {
            this._bounds = worldBounds;
            this._sampleFrame = sampleFrame;
            float area = this._bounds.size.x * this._bounds.size.z;
            this._mistCount = Mathf.Clamp(
                Mathf.RoundToInt(
                    area
                        * GameConfiguration.Float(
                            Room_Atmosphere_Configure_MistCount
                        )
                ),
                GameConfiguration.Integer(Room_Atmosphere_Configure_MistCount2),
                GameConfiguration.Integer(Room_Atmosphere_Configure_MistCount3)
            );
            this._dustCount = Mathf.Clamp(
                Mathf.RoundToInt(
                    area
                        * GameConfiguration.Float(
                            Room_Atmosphere_Configure_DustCount
                        )
                ),
                GameConfiguration.Integer(Room_Atmosphere_Configure_DustCount2),
                GameConfiguration.Integer(Room_Atmosphere_Configure_DustCount3)
            );
            this._mist = this.CreateSystem(
                RoomAtmosphereConstants.DriftingDirtyFog,
                mistMaterial,
                this._mistCount,
                true
            );
            this._dust = this.CreateSystem(
                RoomAtmosphereConstants.SuspendedDustAndAsh,
                dustMaterial,
                this._dustCount,
                false
            );
            if (!this._mist || !this._dust)
            {
                this.enabled = false;
                return;
            }

            this.Refill(this._mist, this._mistCount, true);
            this.Refill(this._dust, this._dustCount, false);
            this.StaggerAge(this._mist);
            this.StaggerAge(this._dust);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Atmosphere_Summary,
                    this._mist.particleCount,
                    this._dust.particleCount
                )
            );
        }

        /// <summary>
        /// Computes the anisotropic mist or spherical dust size.
        /// </summary>
        /// <param name="haze">Whether the particle represents mist.</param>
        /// <param name="size">The configured base size.</param>
        /// <returns>The particle dimensions.</returns>
        private static Vector3 ParticleSize(bool haze, float size)
        {
            if (!haze)
            {
                return Vector3.one * size;
            }

            float x =
                size
                * GameConfiguration.Float(Room_Atmosphere_Refill_StartSize3D_X);
            float y =
                size
                * GameConfiguration.Float(Room_Atmosphere_Refill_StartSize3D_Y);
            return new Vector3(x, y, size);
        }

        /// <summary>Creates system.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        /// <param name="maximum">The maximum.</param>
        /// <param name="haze">Whether to use haze.</param>
        /// <returns>The resulting particle system.</returns>
        private ParticleSystem CreateSystem(
            string name,
            Material material,
            int maximum,
            bool haze
        )
        {
            ParticleSystem particles = ParticleEffects.Create(
                haze
                    ? ParticleEffectKind.RoomMist
                    : ParticleEffectKind.RoomDust,
                this.transform
            );
            if (!particles)
            {
                return null;
            }

            particles.name = name;
            particles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles =
                maximum
                + GameConfiguration.Integer(
                    Room_Atmosphere_CreateSystem_MaxParticles
                );
            main.startSize3D = true;
            main.startSpeed = 0f;
            main.startLifetime = haze switch
            {
                true => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_StartLifetime
                ),
                false => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_StartLifetime2
                ),
            };
            main.gravityModifier = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.strength = haze switch
            {
                true => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_Strength
                ),
                false => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_Strength2
                ),
            };
            noise.frequency = haze switch
            {
                true => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_Frequency
                ),
                false => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_Frequency2
                ),
            };
            noise.scrollSpeed = haze switch
            {
                true => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_ScrollSpeed
                ),
                false => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_ScrollSpeed2
                ),
            };
            noise.damping = true;
            noise.octaveCount = 1;

            Gradient lifetime = new Gradient();
            lifetime.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(
                        1f,
                        GameConfiguration.Float(
                            Room_Atmosphere_CreateSystem_SetKeysArg2
                        )
                    ),
                    new GradientAlphaKey(
                        GameConfiguration.Float(
                            Room_Atmosphere_CreateSystem_SetKeysArg1
                        ),
                        GameConfiguration.Float(
                            Room_Atmosphere_CreateSystem_SetKeysArg22
                        )
                    ),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            ParticleSystem.ColorOverLifetimeModule color =
                particles.colorOverLifetime;
            color.enabled = true;
            color.color = lifetime;
            if (haze)
            {
                ParticleSystem.SizeOverLifetimeModule size =
                    particles.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(
                    1f,
                    AnimationCurve.Linear(
                        0f,
                        GameConfiguration.Float(
                            Room_Atmosphere_CreateSystem_Size
                        ),
                        1f,
                        GameConfiguration.Float(
                            Room_Atmosphere_CreateSystem_Size2
                        )
                    )
                );
            }

            ParticleSystem.RotationOverLifetimeModule rotation =
                particles.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(
                -GameConfiguration.Float(Room_Atmosphere_CreateSystem_Z),
                GameConfiguration.Float(Room_Atmosphere_CreateSystem_Z2)
            );

            ParticleSystemRenderer renderer =
                particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = haze switch
            {
                true => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_MaxParticleSize
                ),
                false => GameConfiguration.Float(
                    Room_Atmosphere_CreateSystem_MaxParticleSize2
                ),
            };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            return particles;
        }

        /// <summary>
        /// Updates the room atmosphere for the current frame.
        /// </summary>
        private void Update()
        {
            if (
                !this._mist
                || !this._dust
                || Time.unscaledTime < this._nextRefill
            )
            {
                return;
            }

            this._nextRefill =
                Time.unscaledTime
                + GameConfiguration.Float(Room_Atmosphere_Update_NextRefill);
            this.Refill(
                this._mist,
                Mathf.Min(
                    GameConfiguration.Integer(Room_Atmosphere_Update_MinArg1),
                    this._mistCount - this._mist.particleCount
                ),
                true
            );
            this.Refill(
                this._dust,
                Mathf.Min(
                    GameConfiguration.Integer(Room_Atmosphere_Update_MinArg12),
                    this._dustCount - this._dust.particleCount
                ),
                false
            );
        }

        /// <summary>Computes refill.</summary>
        /// <param name="particles">The particles.</param>
        /// <param name="count">The count.</param>
        /// <param name="haze">Whether to use haze.</param>
        private void Refill(ParticleSystem particles, int count, bool haze)
        {
            for (int i = 0; i < count; i++)
            {
                if (!this.TryPosition(haze, out Vector3 world))
                {
                    continue;
                }

                float size = haze switch
                {
                    true => this.Range(
                        GameConfiguration.Float(Room_Atmosphere_Refill_Size),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Size2)
                    ),
                    false => this.Range(
                        GameConfiguration.Float(Room_Atmosphere_Refill_Size3),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Size4)
                    ),
                };
                float opacity = haze switch
                {
                    true => this.Range(
                        GameConfiguration.Float(Room_Atmosphere_Refill_Opacity),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Opacity2)
                    ),
                    false => this.Range(
                        GameConfiguration.Float(
                            Room_Atmosphere_Refill_Opacity3
                        ),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Opacity4)
                    ),
                };
                Color tint = Color.Lerp(
                    new Color(
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_R),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_G),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_B)
                    ),
                    new Color(
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_R2),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_G2),
                        GameConfiguration.Float(Room_Atmosphere_Refill_Tint_B2)
                    ),
                    this.Range(0f, 1f)
                );
                tint.a = opacity;
                ParticleSystem.EmitParams sample = new ParticleSystem.EmitParams
                {
                    position = particles.transform.InverseTransformPoint(world),
                    velocity = new Vector3(
                        this.Range(
                            -GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity2
                            )
                        ),
                        this.Range(
                            -GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity3
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity4
                            )
                        ),
                        this.Range(
                            -GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity5
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_Velocity6
                            )
                        )
                    ),
                    startLifetime = haze switch
                    {
                        true => this.Range(
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_StartLifetime
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_StartLifetime2
                            )
                        ),
                        false => this.Range(
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_StartLifetime3
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_StartLifetime4
                            )
                        ),
                    },
                    startSize3D = ParticleSize(haze, size),
                    startColor = tint,
                    rotation = haze switch
                    {
                        true => this.Range(
                            -GameConfiguration.Float(
                                Room_Atmosphere_Refill_Rotation
                            ),
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_Rotation2
                            )
                        ),
                        false => this.Range(
                            0f,
                            GameConfiguration.Float(
                                Room_Atmosphere_Refill_Rotation3
                            )
                        ),
                    },
                    randomSeed = (uint)this._random.Next(1, int.MaxValue),
                };
                particles.Emit(sample, 1);
            }
        }

        /// <summary>Attempts to position.</summary>
        /// <param name="haze">Whether to use haze.</param>
        /// <param name="point">Receives the point.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private bool TryPosition(bool haze, out Vector3 point)
        {
            // Use the room polygon rather than scattering into the bounding
            // box's concave corners.
            for (
                int attempt = 0;
                attempt < RoomAtmosphereConstants.TryPositionValue;
                attempt++
            )
            {
                float height = haze switch
                {
                    true => this.Range(
                        GameConfiguration.Float(
                            Room_Atmosphere_TryPosition_Height
                        ),
                        Mathf.Min(
                            this._bounds.size.y
                                * GameConfiguration.Float(
                                    Room_Atmosphere_TryPosition_Height2
                                ),
                            GameConfiguration.Float(
                                Room_Atmosphere_TryPosition_Height3
                            )
                        )
                    ),
                    false => this.Range(
                        GameConfiguration.Float(
                            Room_Atmosphere_TryPosition_Height4
                        ),
                        this.MaximumDustHeight()
                    ),
                };
                point = new Vector3(
                    this.Range(this._bounds.min.x, this._bounds.max.x),
                    this._bounds.min.y + height,
                    this.Range(this._bounds.min.z, this._bounds.max.z)
                );
                if (this._sampleFrame)
                {
                    point = this._sampleFrame.TransformPoint(point);
                }

                if (!this._room || this._room.IsPositionInRoom(point, true))
                {
                    return true;
                }
            }

            point = default;
            return false;
        }

        /// <summary>Computes stagger age.</summary>
        /// <param name="particles">The particles.</param>
        private void StaggerAge(ParticleSystem particles)
        {
            ParticleSystem.Particle[] live = new ParticleSystem.Particle[
                particles.particleCount
            ];
            int count = particles.GetParticles(live);
            for (int i = 0; i < count; i++)
            {
                live[i].remainingLifetime *= this.Range(
                    GameConfiguration.Float(
                        Room_Atmosphere_StaggerAge_RemainingLifetime
                    ),
                    GameConfiguration.Float(
                        Room_Atmosphere_StaggerAge_RemainingLifetime2
                    )
                );
            }

            particles.SetParticles(live, count);
        }

        /// <summary>Computes range.</summary>
        /// <param name="min">The min.</param>
        /// <param name="max">The max.</param>
        /// <returns>The resulting float.</returns>
        private float Range(float min, float max) =>
            Mathf.Lerp(min, max, (float)this._random.NextDouble());

        /// <summary>
        /// Computes the highest eligible dust position above the room floor.
        /// </summary>
        /// <returns>The maximum dust height.</returns>
        private float MaximumDustHeight()
        {
            float clearance = GameConfiguration.Float(
                Room_Atmosphere_TryPosition_Height6
            );
            return Mathf.Max(
                GameConfiguration.Float(Room_Atmosphere_TryPosition_Height5),
                this._bounds.size.y - clearance
            );
        }
    }
}
