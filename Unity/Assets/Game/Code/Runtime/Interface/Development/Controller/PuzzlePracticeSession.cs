#if UNITY_EDITOR
namespace Project.Interface
{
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

        [SerializeField]
        private Camera _camera;

        [SerializeField]
        private Transform _room;

        [SerializeField]
        private EscapeMechanism _puzzle;

        private DesktopRoomInput _input;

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

        /// <summary>Starts input and a fresh puzzle variant.</summary>
        private void Start()
        {
            this._input = DesktopRoomInput.StartPractice(
                this._camera,
                this._room
            );
            this._right.PairWith(this._left);
            this.ResetPuzzle();
        }

        /// <summary>
        /// Samples both hands and advances the active mechanism.
        /// </summary>
        private void Update()
        {
            this._input.Poll(false, true);
            HandGrabInput.Poll(
                this._input.Primary,
                this._right,
                this._left.Held,
                false
            );
            HandGrabInput.Poll(
                this._input.Secondary,
                this._left,
                this._right.Held,
                true
            );
            this._right.UpdateSupport();
            this._left.UpdateSupport();
            this._puzzle.Tick(this._camera.transform, Time.deltaTime);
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
            this._input?.Dispose();
        }

        /// <summary>
        /// Shows the clues and restart button for this rehearsal.
        /// </summary>
        private void OnGUI()
        {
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

        /// <summary>Resets the mechanism after releasing both hands.</summary>
        private void ResetPuzzle()
        {
            this._right.Cancel();
            this._left.Cancel();
            this._puzzle.ResetRun(new System.Random());
            this._puzzle.SetPlaying(true);
        }
    }
}
#endif
