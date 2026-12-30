#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Project.Interface
{
    using Project.Core;
    using UnityEngine;
    using static Project.Interface.Constants.FrameBenchmarkConstants;

    /// <summary>Records a warmed gameplay run in an opt-in benchmark.</summary>
    internal sealed class SessionPerformanceCapture : MonoBehaviour
    {
        private GrimoireController _grimoire;
        private FrameBudgetProbe _probe;
        private FrameBudgetSample[] _samples;
        private int _count;
        private Difficulty _difficulty;
        private float _start;
        private bool _autoStart;

        /// <summary>
        /// Gets a value indicating whether this is the Quest benchmark.
        /// </summary>
        internal static bool IsQuestBenchmark { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad
        )]
        private static void ReadLaunchIntent()
        {
            using AndroidJavaObject intent =
                UnityEngine.Android.AndroidApplication.currentActivity
                    ?.Call<AndroidJavaObject>(GetIntent);
            IsQuestBenchmark = intent?.Call<bool>(
                GetBooleanExtra,
                Project.Core.Constants.GameProduct.BenchmarkExtra,
                false
            ) ?? false;
        }
#endif

        /// <summary>Attaches the capture to an opt-in session.</summary>
        /// <param name="session">The active grimoire controller.</param>
        /// <param name="desktop">Whether to auto-start a PC replay.</param>
        internal static void Attach(GrimoireController session, bool desktop)
        {
            if (!desktop && !IsQuestBenchmark)
            {
                return;
            }

            SessionPerformanceCapture capture =
                session.gameObject.AddComponent<SessionPerformanceCapture>();
            capture._grimoire = session;
            capture._autoStart = desktop || IsQuestBenchmark;
            session.WhenSessionStarted += capture.Begin;
            session.WhenSessionStateChanged += capture.HandleState;
        }

        /// <summary>Starts timing a newly launched run.</summary>
        /// <param name="difficulty">The selected session difficulty.</param>
        private void Begin(Difficulty difficulty)
        {
            this._probe = new FrameBudgetProbe();
            this._samples = new FrameBudgetSample[Capacity];
            this._difficulty = difficulty;
            this._start = Time.unscaledTime;
            this._count = 0;
        }

        /// <summary>Samples after the session and input have updated.</summary>
        private void LateUpdate()
        {
            if (this._autoStart && this._grimoire.IsLocalized)
            {
                this._grimoire.StartGame();
                this._autoStart = this._grimoire.State != GameState.Playing;
            }

            if (this._probe == null || Time.unscaledDeltaTime <= 0f)
            {
                return;
            }

            float age = Time.unscaledTime - this._start;
            FrameBudgetSample sample = this._probe.Read(Time.unscaledDeltaTime);
            if (age < WarmupSeconds)
            {
                return;
            }

            this._samples[this._count++] = sample;
            bool complete = age >= WarmupSeconds + CaptureSeconds;
            if (complete || this._count == Capacity)
            {
                this.Finish(complete);
            }
        }

        /// <summary>
        /// Ends an incomplete capture on pause or calibration loss.
        /// </summary>
        /// <param name="state">The current session state.</param>
        private void HandleState(GameState state)
        {
            if (state != GameState.Playing)
            {
                this.Finish(false);
            }
        }

        /// <summary>Releases counters and writes the buffered report.</summary>
        /// <param name="complete">Whether the full timer elapsed.</param>
        private void Finish(bool complete)
        {
            if (this._probe == null)
            {
                return;
            }

            this._probe.Dispose();
            this._probe = null;
            if (this._count > 0)
            {
                FrameBudgetExport.Write(
                    this._samples,
                    this._count,
                    this._difficulty,
                    complete
                );
            }

            this._samples = null;
        }

        /// <summary>
        /// Releases profiling resources when the scene closes.
        /// </summary>
        private void OnDestroy()
        {
            if (this._grimoire)
            {
                this._grimoire.WhenSessionStarted -= this.Begin;
                this._grimoire.WhenSessionStateChanged -= this.HandleState;
            }

            this.Finish(false);
        }
    }
}
#endif
