namespace Project.Interface
{
    using System;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireSessionLayout;

    public sealed partial class GrimoireController
    {
        /// <summary>Gets the default size of session copy.</summary>
        private int SessionBodySize =>
            this._view.Theme
                ? this._view.Theme.BodySize
                : GrimoireThemeDefaults.BodySize;

        /// <summary>Gets the size of session headings.</summary>
        private int SessionSubtitleSize =>
            this._view.Theme
                ? this._view.Theme.SubtitleSize
                : GrimoireThemeDefaults.SubtitleSize;

        /// <summary>
        /// Draws the pause state with the original session actions.
        /// </summary>
        private void PausePage()
        {
            TextId message = this._localizationPause switch
            {
                _ when this._menuPreview => TextId.Workspace_MenusResume,
                true when this.IsLocalized => TextId.Pause_Relocalized,
                true => TextId.Pause_CalibrationLost,
                _ => TextId.Pause_StayInside,
            };
            this.SessionLeft(
                TextId.Pause_Title,
                GameConfiguration.Text(message)
            );
            this.PrintClock();
            this.LeafButton(
                TextId.Menu_Resume,
                FirstAction,
                this.Resume,
                primary: true,
                enabled: this.CanResume
            );
            this.LeafButton(TextId.Menu_Quit, SecondAction, this.ConfirmQuit);
            this.LeafButton(
                TextId.Pause_Restart,
                ThirdAction,
                this.ConfirmRestart
            );
            this.LeafButton(
                TextId.Pause_MainMenu,
                FourthAction,
                () =>
                    this.Confirm(
                        GrimoirePage.ConfirmReturnToMenu,
                        () => this.Abandon(GrimoirePage.Home)
                    )
            );
        }

        /// <summary>
        /// Draws a confirmation with its distinct localized prompt.
        /// </summary>
        /// <param name="message">Prompt for the selected action.</param>
        private void ConfirmPage(TextId message)
        {
            this.SessionLeft(
                TextId.Confirm_Accept,
                GameConfiguration.Text(message),
                gothic: true
            );
            this.LeafButton(
                TextId.Confirm_Accept,
                Accept,
                () =>
                {
                    Action action = this._confirmAction;
                    this._confirmAction = null;
                    action?.Invoke();
                },
                primary: true
            );
            this.LeafButton(
                TextId.Confirm_Cancel,
                Cancel,
                () =>
                {
                    this._confirmAction = null;
                    this.Show(this._returnPage, true);
                }
            );
        }

        /// <summary>
        /// Prints the recorded or simulated outcome of the run.
        /// </summary>
        private void ResultPage()
        {
            bool won = this._menuPreview
                ? !this._showPreviewDefeat
                : this.State == GameState.Won;
            string reason = string.IsNullOrEmpty(this._resultReason)
                ? GameConfiguration.Text(TextId.Workspace_MenusSampleResult)
                : this._resultReason;
            if (!this._menuPreview && this._total >= 0)
            {
                reason += GameConfiguration.Format(
                    TextId.Result_Puzzles,
                    this._solved,
                    this._total
                );
            }

            this.SessionLeft(
                won ? TextId.Result_Win : TextId.Result_Lose,
                reason
            );
            this.PrintClock();
            Vector2 page = this._view.PageSize;
            this._view.SubtitleAt(
                DifficultyOptions.Name(this._difficulty),
                ScaleJournalRect(page, ResultMode),
                this.SessionSubtitleSize
            );
            this._view.TextAt(
                GameConfiguration.Format(
                    TextId.Result_Hints,
                    this._revealedHints
                ),
                ScaleJournalRect(page, ResultHints),
                this.SessionBodySize
            );
            this.LeafButton(
                TextId.Menu_Replay,
                ThirdAction,
                () => this.Abandon(GrimoirePage.Preparation),
                primary: true
            );
            this.LeafButton(
                TextId.Pause_MainMenu,
                FourthAction,
                () => this.Abandon(GrimoirePage.Home)
            );
        }

        /// <summary>
        /// Typesets the common heading, ornament and message.
        /// </summary>
        /// <param name="title">Localized heading.</param>
        /// <param name="message">Localized or session-specific message.</param>
        /// <param name="gothic">Whether to use the gothic title face.</param>
        private void SessionLeft(
            TextId title,
            string message,
            bool gothic = false
        )
        {
            Vector2 page = this._view.PageSize;
            GrimoireThemeConfig theme = this._view.Theme;
            if (gothic)
            {
                this.PrintTitle(
                    title,
                    SessionTitle,
                    theme ? theme.TitleSize : GrimoireThemeDefaults.TitleSize
                );
            }
            else
            {
                this._view.SubtitleAt(
                    GameConfiguration.Text(title),
                    ScaleJournalRect(page, SessionTitle),
                    this.SessionSubtitleSize
                );
            }

            this.PrintCrest(SessionCrest);
            this._view.TextAt(
                message,
                ScaleJournalRect(page, SessionNote),
                this.SessionBodySize
            );
        }

        /// <summary>
        /// Prints and caches the current second of the counter.
        /// </summary>
        private void PrintClock()
        {
            Vector2 page = this._view.PageSize;
            this._view.TextAt(
                GameConfiguration.Text(TextId.Pause_Elapsed),
                ScaleJournalRect(page, ElapsedLabel),
                this.SessionBodySize
            );
            this._clockSecond = (int)this._elapsed;
            this._clockLabel = this._view.TextAt(
                this.FormatTime(),
                ScaleJournalRect(page, Clock),
                ClockSize
            );
        }
    }
}
