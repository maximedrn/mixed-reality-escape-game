namespace Project.Puzzles
{
    using System;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>
    /// Mixes the recipe to reveal the key in the cauldron.
    /// </summary>
    public sealed class AlchemyLab : EscapeMechanism
    {
        [SerializeField]
        private PuzzlePiece[] _ingredients;

        [SerializeField]
        private Transform _cauldron;

        [SerializeField]
        private Renderer _mix;

        [SerializeField]
        private ParticleSystem _bubbles;

        [SerializeField]
        private ParticleSystem _splash;

        [SerializeField]
        private ParticleSystem _smoke;

        [SerializeField]
        private ParticleSystem _shards;

        [SerializeField]
        private AlchemyRecipe _recipe;
        private ItemImpactEmitter[] _ingredientImpacts;
        private VialLiquid[] _liquid;
        private MaterialPropertyBlock _color;
        private Color _lastPigment;
        private Color _failedSmoke;
        private int _ingredient;
        private float _dose;
        private bool _doseAccepted;
        private float _volume;
        private float _emptyDoseLeeway;
        private int _earlyVial = -1;
        private Vector3 _fullPoolPosition;
        private Vector3 _fullPoolScale;
        private Random _random;

        /// <summary>Signals that the station must print a new recipe.</summary>
        public event Action RecipeChanged;

        /// <summary>
        /// Gets the three ingredients for the current recipe.
        /// </summary>
        public AlchemyRecipe Recipe => this._recipe;

        /// <summary>Gets the room's reusable glass fragment effect.</summary>
        public ParticleSystem GlassShards => this._shards;

        /// <summary>Returns the shared liquid color for a vial.</summary>
        /// <param name="index">Index of its pigment in the set.</param>
        /// <returns>The color of the ingredient.</returns>
        public static Color Dye(int index)
        {
            (float r, float g, float b) = AlchemyPalette.Pigment(index);
            return new Color(r, g, b);
        }

        /// <summary>Assigns the table stages of the mechanism.</summary>
        /// <param name="ingredients">The pouring props in symbol order.</param>
        /// <param name="cauldron">The mixing point.</param>
        /// <param name="mix">The material surface showing progress.</param>
        /// <param name="bubbles">
        /// The visible bursts for individual doses.
        /// </param>
        public void BindTable(
            PuzzlePiece[] ingredients,
            Transform cauldron,
            Renderer mix,
            ParticleSystem bubbles
        )
        {
            this._ingredients = ingredients;
            this._cauldron = cauldron;
            this._mix = mix;
            this._bubbles = bubbles;
        }

        /// <summary>Assigns reusable reaction and shatter effects.</summary>
        /// <param name="splash">Heavy drops cast out of the cauldron.</param>
        /// <param name="smoke">Short plume over the vessel.</param>
        /// <param name="shards">Glass fragments for broken vials.</param>
        public void BindReaction(
            ParticleSystem splash,
            ParticleSystem smoke,
            ParticleSystem shards
        )
        {
            this._splash = splash;
            this._smoke = smoke;
            this._shards = shards;
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this._random = random;
            this.SelectRecipe(null);
            this.ResetMixture();
            this._smoke?.Clear();
            this._splash?.Clear();
            this._shards?.Clear();
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            if (!this.Solved)
            {
                this.Pour();
            }
        }

        /// <summary>Caches the glassware and its material properties.</summary>
        private void Awake()
        {
            this._color = new MaterialPropertyBlock();
            this._failedSmoke = this._smoke.main.startColor.color;
            this._ingredientImpacts = this
                ._ingredients.Select(vial =>
                    vial.GetComponent<ItemImpactEmitter>()
                )
                .ToArray();
            this._liquid = this
                ._ingredients.Select(vial => vial.GetComponent<VialLiquid>())
                .ToArray();
            this._emptyDoseLeeway = GameConfiguration.Float(
                SettingId.Escape_EmptyDoseLeeway
            );
            this._fullPoolPosition = this._mix.transform.localPosition;
            this._fullPoolScale = this._mix.transform.localScale;
            float radius = GameConfiguration.Float(SettingId.Escape_PourRadius);
            float depth = GameConfiguration.Float(SettingId.Escape_PourDepth);
            float pourTime = GameConfiguration.Float(SettingId.Escape_PourTime);
            foreach (VialLiquid vial in this._liquid)
            {
                vial.BindReceiver(this._cauldron, radius, depth, pourTime);
            }
        }

        /// <summary>
        /// Reads the liquid that reached the cauldron this frame.
        /// </summary>
        private void Pour()
        {
            int current = this._recipe.Ingredients[this._ingredient];
            if (!this.Collect(current) || !this.ConfirmDose())
            {
                return;
            }

            for (int i = 0; i < this._liquid.Length; i++)
            {
                if (i != current && !this.Collect(i))
                {
                    return;
                }
            }

            if (
                this.ConfirmDose()
                && this._ingredient == this._recipe.Ingredients.Length - 1
                && this._doseAccepted
            )
            {
                this.FinishMixture();
            }
        }

        /// <summary>Applies this frame's stream sample for one vial.</summary>
        /// <param name="vial">Which bottle reached the cauldron.</param>
        /// <returns>Whether the mixture is still valid.</returns>
        private bool Collect(int vial)
        {
            float received = this._liquid[vial].TakeCollected();
            if (received <= 0f || this.AddVolume(vial, received))
            {
                return true;
            }

            this.RejectMixture(vial);
            return false;
        }

        /// <summary>Checks the ingredient and measures its volume.</summary>
        /// <param name="vial">Which bottle actually reached the pot.</param>
        /// <param name="received">Measured fraction of that bottle.</param>
        /// <returns>Whether the added volume fits the current recipe.</returns>
        private bool AddVolume(int vial, float received)
        {
            int next = this._ingredient + 1;
            if (
                next < this._recipe.Ingredients.Length
                && vial == this._recipe.Ingredients[next]
            )
            {
                if (!this._doseAccepted)
                {
                    // Preserve the next dose while the current one is short.
                    this._liquid[vial].ReturnCollected(received);
                    if (this._earlyVial != vial)
                    {
                        this._earlyVial = vial;
                        InteractionAudio.Play(
                            WorldCue.Glass,
                            this._cauldron.position
                        );
                    }

                    return true;
                }

                this._ingredient = next;
                this._dose = 0f;
                this._doseAccepted = false;
            }

            if (
                vial != this._recipe.Ingredients[this._ingredient]
                || this._dose + received > 1f + AlchemyConstants.VolumeEpsilon
            )
            {
                return false;
            }

            this._earlyVial = -1;
            if (this._dose == 0f)
            {
                this.ColorMixture(vial);
                this._bubbles.Emit(AlchemyConstants.ReadyPuffs);
                InteractionAudio.Play(WorldCue.Pour, this._cauldron.position);
            }

            this._dose += received;
            this._volume += received;
            this.UpdatePool();
            return true;
        }

        /// <summary>
        /// Verifies the dose once the expected vial is empty.
        /// </summary>
        /// <returns>Whether the current mixture remains valid.</returns>
        private bool ConfirmDose()
        {
            int vial = this._recipe.Ingredients[this._ingredient];
            if (this._doseAccepted || this._liquid[vial].HasLiquid)
            {
                return true;
            }

            float volume = this._dose + AlchemyConstants.VolumeEpsilon;
            if (volume < 1f - this._emptyDoseLeeway)
            {
                this.RejectMixture(vial);
                return false;
            }

            this._doseAccepted = true;
            this._bubbles.Emit(AlchemyConstants.DosePuffs);
            InteractionAudio.Play(WorldCue.Latch, this._cauldron.position);
            return true;
        }

        /// <summary>
        /// Raises the liquid as measured ingredient is added.
        /// </summary>
        private void UpdatePool()
        {
            float fill = Mathf.Clamp01(
                this._volume / this._recipe.Ingredients.Length
            );
            Vector3 position = this._fullPoolPosition;
            position.y = Mathf.Lerp(
                AlchemyConstants.PoolBottom,
                position.y,
                fill
            );
            Vector3 scale = this._fullPoolScale;
            float width = Mathf.Lerp(AlchemyConstants.PoolBaseWidth, 1f, fill);
            scale.x *= width;
            scale.z *= width;
            this._mix.transform.localPosition = position;
            this._mix.transform.localScale = scale;
            this._mix.enabled = true;
        }

        /// <summary>
        /// Draws a different recipe from the run's random stream.
        /// </summary>
        /// <param name="previous">The rejected recipe, if any.</param>
        private void SelectRecipe(AlchemyRecipe previous)
        {
            this._recipe = new AlchemyRecipe(this._random);
            while (
                previous != null
                && this._recipe.Ingredients.SequenceEqual(previous.Ingredients)
            )
            {
                this._recipe = new AlchemyRecipe(this._random);
            }
        }

        /// <summary>Evaporates the mixture and exposes the key.</summary>
        private void FinishMixture()
        {
            Color cloud = this._lastPigment;
            cloud.a = this._failedSmoke.a;
            this._mix.enabled = false;
            this._bubbles.Clear();
            this.EmitSmoke(cloud);
            this.EarnKey();
            InteractionAudio.Play(WorldCue.Latch, this._cauldron.position);
        }

        /// <summary>Colours the smoke from this reaction.</summary>
        /// <param name="tint">Colour of the reaction in the vessel.</param>
        private void EmitSmoke(Color tint)
        {
            ParticleSystem.MainModule particles = this._smoke.main;
            particles.startColor = tint;
            this._smoke.Play();
            this._smoke.Emit(AlchemyConstants.SmokeCount);
        }

        /// <summary>
        /// Empties the cauldron and plays the failed brew once.
        /// </summary>
        /// <param name="vial">The ingredient that spoiled the mixture.</param>
        private void RejectMixture(int vial)
        {
            Color splash = this._mix.enabled ? this._lastPigment : Dye(vial);
            this.SelectRecipe(this._recipe);
            this.ResetMixture();
            this.RecipeChanged?.Invoke();
            if (this._splash)
            {
                ParticleSystem.MainModule drops = this._splash.main;
                drops.startColor = splash;
                this._splash.Play();
                this._splash.Emit(AlchemyConstants.SplashCount);
            }

            this.EmitSmoke(this._failedSmoke);
            InteractionAudio.Play(WorldCue.Reject, this._cauldron.position);
        }

        /// <summary>Empties the pot and refreshes the ingredients.</summary>
        private void ResetMixture()
        {
            this._ingredient = 0;
            this._dose = 0f;
            this._doseAccepted = false;
            this._volume = 0f;
            this._earlyVial = -1;
            this._mix.enabled = false;
            foreach (ItemImpactEmitter vial in this._ingredientImpacts)
            {
                vial.ResetForSession();
            }

            this._mix.SetPropertyBlock(null);
            this._bubbles.Clear();
            this._bubbles.Play();
        }

        /// <summary>
        /// Brings the surface closer to the latest ingredient color.
        /// </summary>
        /// <param name="vial">The ingredient just added.</param>
        private void ColorMixture(int vial)
        {
            Color next = Dye(vial);
            bool first = this._volume == 0f;
            Color blended = Color.Lerp(
                this._lastPigment,
                next,
                AlchemyConstants.DyeBlend
            );
            this._lastPigment = first ? next : blended;
            ParticleSystem.MainModule bubbles = this._bubbles.main;
            bubbles.startColor = this._lastPigment;
            this._color.SetColor(AlchemyConstants.BaseColor, this._lastPigment);
            this._color.SetFloat(
                AlchemyConstants.Style,
                AlchemyConstants.PoolStyle
            );
            this._mix.SetPropertyBlock(this._color);
        }
    }
}
