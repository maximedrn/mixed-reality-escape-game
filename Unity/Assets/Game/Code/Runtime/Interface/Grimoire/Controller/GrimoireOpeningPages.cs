namespace Project.Interface
{
    using System;
    using Project.Core.Configuration;
    using TMPro;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireOpeningLayout;

    public sealed partial class GrimoireController
    {
        /// <summary>Typesets the title and entry actions.</summary>
        private void Home()
        {
            this.DrawMenuTips();
            GrimoireThemeConfig theme = this._view.Theme;
            if (theme && theme.Logo)
            {
                this._view.PrintSprite(
                    theme.Logo,
                    ScaleJournalRect(this._view.PageSize, Logo)
                );
            }
            else
            {
                this.PrintCrest(CoverCrest);
                this.PrintCrest(CoverTail);
                this.PrintTitle(TextId.Menu_BookTitle, CoverTitle, TitleSize);
                TMP_Text subtitle = this._view.TextAt(
                    GameConfiguration.Text(TextId.Menu_BookSubtitle),
                    ScaleJournalRect(this._view.PageSize, CoverSubtitle),
                    SubtitleSize
                );
                subtitle.fontStyle = FontStyles.Bold;
            }

            this.LeafButton(
                TextId.Menu_Play,
                Primary,
                () => this.Show(GrimoirePage.Preparation),
                primary: true
            );
            this.LeafButton(TextId.Menu_Quit, Footer, this.ConfirmQuit);
        }

        /// <summary>Places the dial above the start action.</summary>
        private void Preparation()
        {
            if (DifficultyOptions.IndexOf(this._difficulty) < 0)
            {
                this._difficulty = Difficulty.Normal;
            }

            this.DrawMenuTips();
            this.PrintCrest(PrepareCrest);
            this.PrintCrest(PrepareTail);
            this.PrintTitle(
                TextId.Prepare_Title,
                PrepareTitle,
                this._view.Theme ? this._view.Theme.TitleSize : HeadingSize
            );

            Rect dial = ScaleJournalRect(this._view.PageSize, Mode);
            TMP_Text displayed = this._view.DifficultyPlaque(
                DifficultyOptions.Name(this._difficulty),
                dial,
                DifficultySize
            );
            this.LeafButton(
                TextId.Menu_PreviousDifficulty,
                Previous,
                () => this.StepDifficulty(-1, displayed)
            );
            this.LeafButton(
                TextId.Menu_NextDifficulty,
                Next,
                () => this.StepDifficulty(1, displayed)
            );
            this.LeafButton(
                TextId.Menu_Start,
                Primary,
                this.StartGame,
                primary: true,
                enabled: this.IsLocalized && ConfigurationReady
            );
            this._view.TextAt(
                this.PreparationStatus(),
                ScaleJournalRect(this._view.PageSize, Status),
                StatusSize
            );
            this.LeafButton(
                TextId.Menu_Back,
                Footer,
                () => this.Show(GrimoirePage.Home, true)
            );
        }

        /// <summary>Updates the dial on the open page.</summary>
        /// <param name="step">Direction of the selected arrow.</param>
        /// <param name="caption">The live difficulty label.</param>
        private void StepDifficulty(int step, TMP_Text caption)
        {
            int current = DifficultyOptions.IndexOf(this._difficulty);
            int count = DifficultyOptions.All.Count;
            int next = (current + step + count) % count;
            this._difficulty = DifficultyOptions.All[next];
            caption.text = DifficultyOptions.Name(this._difficulty);
            if (this._view.Theme)
            {
                this._view.PlayFeedback(this._view.Theme.DifficultySound);
            }
        }

        /// <summary>Prints the illustrated advice on the left.</summary>
        private void DrawMenuTips()
        {
            this.PrintCrest(TipsCrest);
            if (this._view.PrintAdvice())
            {
                return;
            }

            this.PrintTitle(TextId.Menu_TipsTitle, TipsTitle, TipsHeadingSize);
            this.DrawTip(TextId.Menu_TipPinch, PinchText, PinchArt, PinchCell);
            this.DrawTip(TextId.Menu_TipBooks, BookText, BookArt, BookCell);
            this.DrawTip(TextId.Menu_TipKeys, KeyText, KeyArt, KeyCell);
        }

        /// <summary>Pairs an engraving with its caption.</summary>
        /// <param name="label">Caption key.</param>
        /// <param name="text">Relative caption rectangle.</param>
        /// <param name="art">Relative engraving rectangle.</param>
        /// <param name="cell">Engraving coordinates inside the atlas.</param>
        private void DrawTip(
            TextId label,
            (float X, float Y, float W, float H) text,
            (float X, float Y, float W, float H) art,
            Rect cell
        )
        {
            Vector2 page = this._view.PageSize;
            this._view.MenuEngraving(ScaleJournalRect(page, art), cell);
            this._view.TextAt(
                GameConfiguration.Text(label),
                ScaleJournalRect(page, text),
                TipSize,
                alignment: TextAnchor.MiddleLeft
            );
        }

        /// <summary>Prints a compact title in the display face.</summary>
        /// <param name="label">Localized title.</param>
        /// <param name="layout">Position on the spread.</param>
        /// <param name="size">Maximum title size.</param>
        private void PrintTitle(
            TextId label,
            (float X, float Y, float W, float H) layout,
            int size
        )
        {
            TMP_Text title = this._view.TextAt(
                GameConfiguration.Text(label),
                ScaleJournalRect(this._view.PageSize, layout),
                size,
                true
            );
            title.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Prints the thorn engraving beside a heading.</summary>
        /// <param name="layout">Position on the spread.</param>
        private void PrintCrest((float X, float Y, float W, float H) layout) =>
            this._view.MenuEngraving(
                ScaleJournalRect(this._view.PageSize, layout),
                CrestCell
            );

        /// <summary>Fits an opening-menu action to the right leaf.</summary>
        /// <param name="label">The localized button caption.</param>
        /// <param name="layout">Relative position and size.</param>
        /// <param name="click">The action selected by the hand.</param>
        /// <param name="primary">Whether to emphasize this action.</param>
        /// <param name="enabled">Whether the action is available.</param>
        private void LeafButton(
            TextId label,
            (float X, float Y, float W, float H) layout,
            Action click,
            bool primary = false,
            bool enabled = true
        )
        {
            Rect rect = ScaleJournalRect(this._view.PageSize, layout);
            this.B(
                GameConfiguration.Text(label),
                rect.position,
                click,
                primary,
                enabled,
                rect.height,
                rect.width
            );
        }
    }
}
