namespace Project.Puzzles
{
    using Project.Interactions;
    using UnityEngine;

    /// <summary>
    /// One of the three floor hatches and its interaction feedback.
    /// </summary>
    public sealed class AlchemyTile : MonoBehaviour
    {
        [SerializeField]
        private Transform _lid;

        [SerializeField]
        private PuzzleReveal _hinge;

        [SerializeField]
        private Transform _reward;

        [SerializeField]
        private Renderer _engraving;

        private MaterialPropertyBlock _feedback;

        [SerializeField]
        private Transform _travel;

        [SerializeField]
        private ParticleSystem _dust;

        private Vector3 _rest;
        private float _depth;
        private bool _pressed;
        private float _pulse;
        private Color _result;

        [SerializeField]
        private AudioSource _speaker;

        /// <summary>
        /// Gets the point where a key falls out of the hatch.
        /// </summary>
        public Transform Reward => this._reward;

        /// <summary>Connects the visual and audible hatch feedback.</summary>
        /// <param name="hinge">The lid's moving part.</param>
        /// <param name="lid">Its solid surface in the rest pose.</param>
        /// <param name="reward">The point above the key compartment.</param>
        /// <param name="engraving">The lid's lit rune texture.</param>
        /// <param name="speaker">The position used for the note.</param>
        /// <param name="travel">
        /// The stationary parent of the moving slab.
        /// </param>
        /// <param name="dust">Dust thrown from the groove on contact.</param>
        public void Bind(
            PuzzleReveal hinge,
            Transform lid,
            Transform reward,
            Renderer engraving,
            AudioSource speaker,
            Transform travel,
            ParticleSystem dust
        )
        {
            this._hinge = hinge;
            this._lid = lid;
            this._reward = reward;
            this._engraving = engraving;
            this._speaker = speaker;
            this._travel = travel;
            this._dust = dust;
        }

        /// <summary>
        /// Checks the player's projected step on the virtual floor.
        /// </summary>
        /// <param name="head">The world-space tracked eye position.</param>
        /// <returns>Whether the step is inside the hatch footprint.</returns>
        public bool Contains(Vector3 head)
        {
            Vector3 local = this.transform.InverseTransformPoint(head);
            float half = EscapeMechanicConstants.HatchFootprint;
            return Mathf.Abs(local.x) <= half && Mathf.Abs(local.z) <= half;
        }

        /// <summary>Updates the colored inlay feedback.</summary>
        /// <param name="passed">Whether this step was accepted.</param>
        /// <param name="failed">
        /// Whether the last step reset the sequence.
        /// </param>
        public void Illuminate(bool passed, bool failed)
        {
            Color inactive = failed ? Color.red : Color.black;
            Color result = passed ? Color.green : inactive;
            if (this._result != result)
            {
                this._result = result;
                this.Paint();
            }
        }

        /// <summary>Depresses and lights the plate under a new step.</summary>
        public void Press()
        {
            this._pressed = true;
            this._pulse = 1f;
            this._dust.Play();
            this._dust.Emit(EscapeMechanicConstants.HatchDustPuff);
            InteractionAudio.Play(WorldCue.Hatch, this._lid.position);
            this.Paint();
        }

        /// <summary>Lets the stone rise after the player steps away.</summary>
        public void ReleaseFoot() => this._pressed = false;

        /// <summary>Plays the tile's short note in the room.</summary>
        /// <param name="clip">The common isolated tone.</param>
        /// <param name="pitch">The pitch associated with the tile.</param>
        public void Play(AudioClip clip, float pitch)
        {
            this._speaker.pitch = pitch;
            this._speaker.PlayOneShot(clip);
        }

        /// <summary>Opens the hatch at the end of the sequence.</summary>
        public void Open()
        {
            this.ReleaseFoot();
            this._hinge.Open();
        }

        /// <summary>Closes it and clears the feedback for a new run.</summary>
        public void ResetTile()
        {
            this._speaker.Stop();
            this._pulse = 0f;
            this._depth = 0f;
            this._pressed = false;
            this._travel.localPosition = this._rest;
            this._dust.Clear();

            this.Paint();
            this.Illuminate(false, false);
            this._hinge.Close();
        }

        /// <summary>
        /// Captures the unpressed position of the moving plate.
        /// </summary>
        private void Awake()
        {
            if (this._travel)
            {
                this._rest = this._travel.localPosition;
            }
        }

        /// <summary>
        /// Slides the heavy slab into its fixed stone border.
        /// </summary>
        private void Update()
        {
            float goal = this._pressed
                ? EscapeMechanicConstants.HatchTravel
                : 0f;
            if (!Mathf.Approximately(this._depth, goal))
            {
                this._depth = Mathf.MoveTowards(
                    this._depth,
                    goal,
                    Time.deltaTime * EscapeMechanicConstants.HatchSpeed
                );
                this._travel.localPosition =
                    this._rest - (Vector3.up * this._depth);
            }

            if (this._pulse > 0f)
            {
                this._pulse = Mathf.MoveTowards(
                    this._pulse,
                    0f,
                    Time.deltaTime * EscapeMechanicConstants.HatchRecovery
                );
                this.Paint();
            }
        }

        /// <summary>
        /// Composites the brief weight cue with sequence status.
        /// </summary>
        private void Paint()
        {
            if (this._engraving)
            {
                this._feedback ??= new MaterialPropertyBlock();
                (float r, float g, float b) =
                    EscapeMechanicConstants.HatchWeightGlow;
                Color source = new(r, g, b);
                Color glow = Color.Lerp(
                    this._result,
                    source,
                    this._pulse * EscapeMechanicConstants.HatchWeightMix
                );
                this._feedback.SetColor(
                    EscapeMechanicConstants.HatchEmission,
                    glow
                );
                this._engraving.SetPropertyBlock(this._feedback);
            }
        }
    }
}
