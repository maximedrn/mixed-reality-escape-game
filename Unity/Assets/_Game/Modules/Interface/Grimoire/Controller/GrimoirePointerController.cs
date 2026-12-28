namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    /// <summary>Routes hand gestures to world-space buttons.</summary>
    internal sealed class GrimoirePointerController
    {
        private readonly HandPressState _press = new();
        private Button _hover;
        private RectTransform _page;
        private Button[] _buttons;
        private PointerEventData _event;

        /// <summary>
        /// Gets a value indicating whether this pointer targets a button.
        /// </summary>
        internal bool IsInteracting => this._hover;

        /// <summary>Polls a hand against the current page.</summary>
        /// <param name="hand">The classified hand.</param>
        /// <param name="page">The active page or null when unavailable.</param>
        /// <param name="head">The tracked headset transform.</param>
        internal void Poll(
            GrimoireHandInput hand,
            RectTransform page,
            Transform head
        )
        {
            if (this._page != page)
            {
                this._page = page;
                this._buttons = page
                    ? page.GetComponentsInChildren<Button>(true)
                    : null;
            }

            bool tracked =
                hand
                && hand.Tracked
                && page
                && hand.Gesture != HandGesture.Unknown;
            Button target = null;
            bool pressed = false;
            if (tracked)
            {
                target = this.FindTarget(hand, head, out bool contact);
                pressed =
                    hand.Gesture == HandGesture.PinchIndex
                    || (hand.Gesture == HandGesture.Point && contact);
            }

            this.UpdateHover(target);
            int identity = target ? target.GetInstanceID() : 0;
            if (
                this._press.Advance(
                    tracked,
                    pressed,
                    identity,
                    Time.unscaledTime,
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold)
                )
            )
            {
                target.onClick.Invoke();
            }
        }

        /// <summary>Finds touch first, then a pointing ray.</summary>
        /// <param name="hand">The tracked hand.</param>
        /// <param name="head">The headset transform.</param>
        /// <param name="contact">Whether the fingertip touches.</param>
        /// <returns>The closest usable button.</returns>
        private Button FindTarget(
            GrimoireHandInput hand,
            Transform head,
            out bool contact
        )
        {
            contact = false;
            if (
                hand.Gesture != HandGesture.Point
                && hand.Gesture != HandGesture.PinchIndex
                && hand.Gesture != HandGesture.OpenHand
            )
            {
                return null;
            }

            Button touched = this.FindContact(hand.IndexTip);
            contact = touched;
            return touched || !head
                ? touched
                : this.FindRayTarget(head, hand.IndexTip);
        }

        /// <summary>Finds the closest touched button.</summary>
        /// <param name="tip">The fingertip in world coordinates.</param>
        /// <returns>The contacted button or null.</returns>
        private Button FindContact(Vector3 tip)
        {
            Button best = null;
            float depth = GameConfiguration.Float(
                SettingId.Ui_Hands_TouchDepth
            );
            foreach (Button button in this._buttons)
            {
                if (
                    !button
                    || !button.isActiveAndEnabled
                    || !button.IsInteractable()
                )
                {
                    continue;
                }

                RectTransform rect = (RectTransform)button.transform;
                Vector3 local = rect.InverseTransformPoint(tip);
                Vector3 onPlane = rect.TransformPoint(local.x, local.y, 0f);
                float gap = Vector3.Distance(onPlane, tip);
                if (rect.rect.Contains(local) && gap <= depth)
                {
                    best = button;
                    depth = gap;
                }
            }

            return best;
        }

        /// <summary>Finds the closest button on the pointing ray.</summary>
        /// <param name="head">The tracked headset transform.</param>
        /// <param name="tip">The fingertip in world coordinates.</param>
        /// <returns>The targeted button or null.</returns>
        private Button FindRayTarget(Transform head, Vector3 tip)
        {
            Button best = null;

            // Looking through the index fingertip gives a stable, natural
            // aiming ray even as the index bends to pinch.
            Ray ray = new(head.position, tip - head.position);
            float distance = GameConfiguration.Float(
                SettingId.Ui_Hands_RayRange
            );
            foreach (Button button in this._buttons)
            {
                if (
                    !button
                    || !button.isActiveAndEnabled
                    || !button.IsInteractable()
                )
                {
                    continue;
                }

                RectTransform rect = (RectTransform)button.transform;
                Plane plane = new(rect.forward, rect.position);
                if (
                    plane.Raycast(ray, out float hit)
                    && hit < distance
                    && rect.rect.Contains(
                        rect.InverseTransformPoint(ray.GetPoint(hit))
                    )
                )
                {
                    best = button;
                    distance = hit;
                }
            }

            return best;
        }

        /// <summary>Updates button hover feedback.</summary>
        /// <param name="target">The current target or null.</param>
        private void UpdateHover(Button target)
        {
            if (this._hover == target)
            {
                return;
            }

            if (this._event == null && EventSystem.current)
            {
                this._event = new PointerEventData(EventSystem.current);
            }

            if (this._event != null && this._hover)
            {
                this._hover.OnPointerExit(this._event);
            }

            this._hover = target;
            if (this._event != null && target)
            {
                target.OnPointerEnter(this._event);
            }
        }
    }
}
