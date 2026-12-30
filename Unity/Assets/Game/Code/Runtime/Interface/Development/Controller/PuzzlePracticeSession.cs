namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Interface.Constants.PuzzlePracticeConstants;

    /// <summary>
    /// Runs a single production puzzle with simulated desktop hands.
    /// </summary>
    public sealed class PuzzlePracticeSession : MonoBehaviour
    {
        private readonly HandItemController _right = new();
        private readonly HandItemController _left = new();

        private readonly GrimoirePointerController _leftPointer = new();
        private readonly GrimoirePointerController _rightPointer = new();

        [SerializeField]
        private Camera _camera;

        [SerializeField]
        private Transform _room;

        [SerializeField]
        private EscapeMechanism _puzzle;

        [SerializeField]
        private QuestWorkshopRig _quest;

        [SerializeField]
        private PuzzleFolio _folio;

        [SerializeField]
        private LineRenderer _leftBeam;

        [SerializeField]
        private LineRenderer _rightBeam;

#if UNITY_EDITOR
        private DesktopRoomInput _input;
#endif
        private bool _ready;

        /// <summary>Binds the room and the single playable station.</summary>
        /// <param name="camera">The desktop player viewpoint.</param>
        /// <param name="room">The practice floor and props.</param>
        /// <param name="puzzle">The original authored puzzle mechanism.</param>
        public void Configure(
            Camera camera,
            Transform room,
            EscapeMechanism puzzle
        )
        {
            this._camera = camera;
            this._room = room;
            this._puzzle = puzzle;
        }

        /// <summary>
        /// Installs the tracked viewer and its physical book.
        /// </summary>
        /// <param name="quest">The shared test viewer.</param>
        /// <param name="folio">The real puzzle grimoire.</param>
        /// <param name="leftBeam">Reach guide for the left hand.</param>
        /// <param name="rightBeam">Reach guide for the right hand.</param>
        public void BindQuest(
            QuestWorkshopRig quest,
            PuzzleFolio folio,
            LineRenderer leftBeam,
            LineRenderer rightBeam
        )
        {
            this._quest = quest;
            this._folio = folio;
            this._leftBeam = leftBeam;
            this._rightBeam = rightBeam;
        }

        /// <summary>Starts input and a fresh puzzle variant.</summary>
        private void Start()
        {
            this._right.PairWith(this._left);
            if (this._quest && this._quest.Tracked)
            {
                this._right.BindReach(this._rightBeam);
                this._left.BindReach(this._leftBeam);
                this._room.gameObject.SetActive(false);
            }
#if UNITY_EDITOR
            else
            {
                this._input = DesktopRoomInput.StartPractice(
                    this._camera,
                    this._room
                );
            }
#endif
        }

        /// <summary>
        /// Samples both hands and advances the active mechanism.
        /// </summary>
        private void Update()
        {
            if (!this._ready)
            {
                if (this._quest && !this._quest.Align(this._room))
                {
                    return;
                }

                this._room.gameObject.SetActive(true);
                this.ResetPuzzle();
                this._ready = true;
            }

            if (this._quest && this._quest.Tracked)
            {
                this._quest.Poll(
                    HandFinger.Index,
                    this._left.Busy,
                    this._right.Busy
                );
                Transform eye = this._quest.Eye;
                this.SampleHands(this._quest.Left, this._quest.Right, eye);
            }
#if UNITY_EDITOR
            else if (this._input != null)
            {
                this._input.Poll(false, true);
                this.SampleHands(
                    this._input.Secondary,
                    this._input.Primary,
                    this._camera.transform
                );
            }
#endif
        }

        /// <summary>
        /// Uses the shared grimoire and item input on both hands.
        /// </summary>
        /// <param name="left">Left hand in world space.</param>
        /// <param name="right">Right hand in world space.</param>
        /// <param name="eye">The active player viewpoint.</param>
        private void SampleHands(IGameHand left, IGameHand right, Transform eye)
        {
            RectTransform page = this._folio ? this._folio.Page : null;
            this._leftPointer.Poll(left, page, eye);
            this._rightPointer.Poll(right, page, eye);
            HandGrabInput.Poll(
                left,
                this._left,
                this._right.Held,
                true,
                this._leftPointer
            );
            HandGrabInput.Poll(
                right,
                this._right,
                this._left.Held,
                false,
                this._rightPointer
            );
            this._right.UpdateSupport();
            this._left.UpdateSupport();
            this._puzzle.Tick(eye, Time.deltaTime);
        }

        /// <summary>Moves held objects in the physics step.</summary>
        private void FixedUpdate()
        {
            this._right.Move();
            this._left.Move();
        }

        /// <summary>Releases held props and restores the cursor.</summary>
        private void OnDestroy()
        {
            this._right.Cancel();
            this._left.Cancel();
#if UNITY_EDITOR
            this._input?.Dispose();
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Shows the clues and restart button for this rehearsal.
        /// </summary>
        private void OnGUI()
        {
            if (!this._ready || (this._quest && this._quest.Tracked))
            {
                return;
            }

            Rect area = new(GuideInset, GuideInset, GuideWidth, GuideHeight);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(this._puzzle.Title);
            GUILayout.Label(this._puzzle.Instructions);
            this.DrawRecipe();
            string clues = this._puzzle.JournalClues;
            if (!string.IsNullOrEmpty(clues))
            {
                GUILayout.Label(clues);
            }

            if (this._puzzle.Solved)
            {
                GUILayout.Label(
                    GameConfiguration.Text(TextId.Workspace_PracticeStatus)
                );
            }

            if (
                GUILayout.Button(
                    GameConfiguration.Text(TextId.Workspace_PracticeReset)
                )
            )
            {
                this.ResetPuzzle();
            }

            GUILayout.EndArea();
        }

        /// <summary>
        /// Shows the recipe in pouring order for the lab rehearsal.
        /// </summary>
        private void DrawRecipe()
        {
            if (this._puzzle is AlchemyLab { Recipe: AlchemyRecipe recipe })
            {
                foreach (int pigment in recipe.Ingredients)
                {
                    GUILayout.Label(
                        GameConfiguration.Text(PracticePigments[pigment])
                    );
                }
            }
        }
#endif

        /// <summary>Resets the mechanism after releasing both hands.</summary>
        private void ResetPuzzle()
        {
            this._right.Cancel();
            this._left.Cancel();
            this._puzzle.ResetRun(new System.Random());
            this._puzzle.SetPlaying(true);
            if (this._folio)
            {
                this._folio.ResetBook(false, false);
            }
        }
    }
}
