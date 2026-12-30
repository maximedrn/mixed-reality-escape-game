namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Routes hand gestures to world-space buttons.</summary>
    internal sealed class GrimoirePointerController
    {
        private readonly HandPressState _press = new();
        private Button _hover;
        private Button _pressedButton;
        private Button _lastAim;
        private float _aimAt;
        private bool _pinch;
        private bool _rearm;
        private float _lastTrackedAt = float.NegativeInfinity;
        private bool _capturedPinch;
        private RectTransform _page;
        private Button[] _buttons;

        /// <summary>Gets the aim that actually acquired the button.</summary>
        internal Pose? ActiveAim { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this pointer targets a button.
        /// </summary>
        internal bool IsInteracting => this._hover || this._capturedPinch;

        /// <summary>Gets the target page while its button is pinned.</summary>
        internal RectTransform PinnedPage =>
            this._pinch
            && this._pressedButton
            && this._pressedButton.isActiveAndEnabled
                ? this._page
                : null;

        /// <summary>
        /// Finds where the shared laser meets a book control.
        /// </summary>
        /// <param name="aim">The pointing pose used to draw the beam.</param>
        /// <returns>The contact on the target plane, if visible.</returns>
        internal Vector3? BeamPoint(Pose? aim)
        {
            RectTransform target = this._hover
                ? (RectTransform)this._hover.transform
                : this._page;
            if (!aim.HasValue || !target)
            {
                return null;
            }

            Pose pose = aim.Value;
            Ray ray = new(pose.position, pose.rotation * Vector3.forward);
            Plane plane = new(target.forward, target.position);
            float reach = GameConfiguration.Float(SettingId.Ui_Hands_RayRange);
            if (!plane.Raycast(ray, out float travel) || travel > reach)
            {
                return this._hover ? target.position : null;
            }

            Vector3 local = target.InverseTransformPoint(ray.GetPoint(travel));
            Rect area = target.rect;
            if (!this._hover && !area.Contains(local))
            {
                return null;
            }

            return target.TransformPoint(
                Mathf.Clamp(local.x, area.xMin, area.xMax),
                Mathf.Clamp(local.y, area.yMin, area.yMax),
                0f
            );
        }

        /// <summary>Polls a hand against the current page.</summary>
        /// <param name="hand">The classified hand.</param>
        /// <param name="page">The active page or null when unavailable.</param>
        /// <param name="head">The tracked headset transform.</param>
        internal void Poll(IGameHand hand, RectTransform page, Transform head)
        {
            if (this._page != page)
            {
                this._page = page;
                this._pressedButton = null;
                this._lastAim = null;
                this.ActiveAim = null;
                this.UpdateHover(null);
                this._buttons = page
                    ? page.GetComponentsInChildren<Button>(true)
                    : null;
            }

            bool tracked = hand != null && hand.Tracked;
            if (!tracked && page && this._capturedPinch)
            {
                float loss = GameConfiguration.Float(
                    SettingId.Ui_Hands_BookTrackingGrace
                );
                if (Time.unscaledTime - this._lastTrackedAt <= loss)
                {
                    return;
                }

                this._rearm = true;
            }

            Button target = null;
            bool pressed = false;
            if (tracked && page)
            {
                this._lastTrackedAt = Time.unscaledTime;
                target = this.ReadAim(hand, head, out pressed);
            }
            else
            {
                this._pressedButton = null;
                this.ActiveAim = null;
                this._pinch =
                    tracked
                    && this._capturedPinch
                    && IsPinching(hand, held: true);
                this._capturedPinch = this._pinch;
            }

            this.UpdateHover(target);
            int identity = target ? target.GetInstanceID() : 0;
            bool accepted = this._press.Advance(
                tracked,
                pressed,
                identity,
                Time.unscaledTime,
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold)
            );
            if (
                accepted
                && target
                && target.isActiveAndEnabled
                && target.IsInteractable()
            )
            {
                target.onClick.Invoke();
            }
        }

        /// <summary>Checks pinch directly on the tracked finger pads.</summary>
        /// <param name="hand">The current tracked sample.</param>
        /// <returns>Whether thumb and index are pinching.</returns>
        /// <param name="held">Whether a pinch is already locked.</param>
        private static bool IsPinching(IGameHand hand, bool held)
        {
            if (hand.Fingertips.IsEmpty)
            {
                return hand.Gesture == HandGesture.PinchIndex;
            }

            float gap = GameConfiguration.Float(
                held
                    ? SettingId.Ui_Hands_BookPinchRelease
                    : SettingId.Ui_Hands_BookPinchGap
            );
            float margin = held
                ? 0f
                : GameConfiguration.Float(SettingId.Ui_Hands_PinchFingerMargin);
            if (hand.NearAim is Pose palm)
            {
                // A fixed gap feels different on small and large hands.
                float length = Vector3.Distance(
                    palm.position,
                    hand.Wrist.position
                );
                float unit = GameConfiguration.Float(
                    SettingId.Ui_Hands_PinchPalmLength
                );
                (float min, float max) = Constants
                    .GrimoireViewConstants
                    .PinchScale;
                gap *= Mathf.Clamp(length / unit, min, max);
            }

            return HandItemController.IsIndexContact(
                hand.Fingertips,
                gap,
                margin
            );
        }

        /// <summary>Reads the aim and locks a target while pinching.</summary>
        /// <param name="hand">The tracked hand.</param>
        /// <param name="head">The tracked headset transform.</param>
        /// <param name="pressed">Whether the current gesture selects.</param>
        /// <returns>The relevant grimoire button.</returns>
        private Button ReadAim(IGameHand hand, Transform head, out bool pressed)
        {
            if (!IsPinching(hand, this._pinch))
            {
                this._pinch = false;
                this._rearm = false;
                this._capturedPinch = false;
                Button target = this.FindTarget(hand, head, out bool contact);
                if (target)
                {
                    this._lastAim = target;
                    this._aimAt = Time.unscaledTime;
                }

                pressed = hand.Gesture == HandGesture.Point && contact;
                return target;
            }

            if (this._rearm)
            {
                pressed = false;
                return null;
            }

            if (!this._pinch)
            {
                this._pressedButton = this.PickButton(hand, head);
                this._capturedPinch = this._pressedButton;
            }

            this._pinch = true;
            pressed = true;
            return this._pressedButton;
        }

        /// <summary>
        /// Prefers the button aimed at before the finger bends.
        /// </summary>
        /// <param name="hand">The tracked hand.</param>
        /// <param name="head">The tracked headset transform.</param>
        /// <returns>The chosen button.</returns>
        private Button PickButton(IGameHand hand, Transform head)
        {
            float memory = GameConfiguration.Float(
                SettingId.Ui_Hands_BookAimMemory
            );
            if (this._lastAim && Time.unscaledTime - this._aimAt <= memory)
            {
                return this._lastAim;
            }

            Button intended = this.FindTarget(hand, head, out _);
            if (intended || !head || !hand.Fingertips.IsEmpty)
            {
                return intended;
            }

            return this.FindRayTarget(
                new Ray(head.position, head.forward),
                true
            );
        }

        /// <summary>Finds touch first, then a pointing ray.</summary>
        /// <param name="hand">The tracked hand.</param>
        /// <param name="head">The headset transform.</param>
        /// <param name="contact">Whether the fingertip touches.</param>
        /// <returns>The closest usable button.</returns>
        private Button FindTarget(
            IGameHand hand,
            Transform head,
            out bool contact
        )
        {
            contact = false;
            Pose? preferred = hand.Aim ?? hand.NearAim;
            this.ActiveAim = preferred;
            Button touched = this.FindContact(hand.IndexTip);
            contact = touched;
            if (touched)
            {
                return touched;
            }

            Button target = this.FindAimedButton(hand.Aim);
            if (!target)
            {
                target = this.FindAimedButton(hand.NearAim);
            }

            if (target || !head)
            {
                return target;
            }

            if (!hand.Fingertips.IsEmpty)
            {
                // Use the finger direction if native and palm rays miss.
                Vector3 index = hand.IndexTip - hand.Wrist.position;
                if (index.sqrMagnitude > Mathf.Epsilon)
                {
                    Pose finger = new(
                        hand.IndexTip,
                        Quaternion.LookRotation(index, head.up)
                    );
                    return this.FindAimedButton(finger);
                }

                return null;
            }

            Vector3 direction = hand.IndexTip - head.position;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return null;
            }

            return this.FindAimedButton(
                new Pose(
                    head.position,
                    Quaternion.LookRotation(direction, head.up)
                )
            );
        }

        /// <summary>
        /// Records the same aim used for hover and for the beam.
        /// </summary>
        /// <param name="aim">Candidate ray pose from the tracked hand.</param>
        /// <returns>The button intercepted by this ray.</returns>
        private Button FindAimedButton(Pose? aim)
        {
            if (!aim.HasValue)
            {
                return null;
            }

            Pose pose = aim.Value;
            Button target = this.FindRayTarget(
                new Ray(pose.position, pose.rotation * Vector3.forward),
                true
            );
            if (target)
            {
                this.ActiveAim = aim;
            }

            return target;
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

        /// <summary>Finds a page button along a tracked pointing ray.</summary>
        /// <param name="ray">Aim in the book's world frame.</param>
        /// <param name="padded">
        /// Whether to allow margin around the label.
        /// </param>
        /// <returns>The targeted button or null.</returns>
        private Button FindRayTarget(Ray ray, bool padded)
        {
            Button best = null;
            float bestError = float.PositiveInfinity;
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
                if (!plane.Raycast(ray, out float hit) || hit > distance)
                {
                    continue;
                }

                Vector3 point = ray.GetPoint(hit);
                Vector2 local = rect.InverseTransformPoint(point);
                Rect area = rect.rect;
                Vector3 closest = rect.TransformPoint(
                    Mathf.Clamp(local.x, area.xMin, area.xMax),
                    Mathf.Clamp(local.y, area.yMin, area.yMax),
                    0f
                );
                float margin = padded
                    ? GameConfiguration.Float(SettingId.Ui_Hands_BookAimPadding)
                    : 0f;
                float error = (closest - point).sqrMagnitude;
                if (error <= margin * margin && error < bestError)
                {
                    best = button;
                    bestError = error;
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

            if (this._hover)
            {
                this._hover.OnPointerExit(null);
            }

            this._hover = target;
            if (target)
            {
                target.OnPointerEnter(null);
            }
        }
    }
}
