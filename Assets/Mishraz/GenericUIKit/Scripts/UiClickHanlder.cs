using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// One place to wire UI clicks, no Inspector OnClick needed:
    ///  - "pointsHandler": a button adds/removes points on a PointsHandler (bar or plain number).
    ///  - "overlays": a button animates an overlay screen in, and the overlay's close button animates it out.
    /// Put this on any object, e.g. an empty "ClickHandler". Overlay methods are also public
    /// (OpenOverlay / CloseOverlay / ToggleOverlay) if you prefer a normal OnClick() call.
    /// </summary>
    public class UiClickHanlder : MonoBehaviour
    {
        // ---------------------------------------------------------- points handler

        [Serializable]
        public class PointsHandlerEntry
        {
            public Button button;
            public PointsHandler handler;
            [Tooltip("Positive adds points, negative removes them.")]
            public float amount = 10f;
        }

        [Header("Points Handler")]
        [FormerlySerializedAs("entries")]
        [SerializeField] List<PointsHandlerEntry> pointsHandler = new List<PointsHandlerEntry>();

        // -------------------------------------------------------------- overlays

        // Same order in both enums: Fade, FadeScale, then Left, Right, Top, Bottom.
        public enum OpenAnimation { Fade, FadeScale, SlideInFromLeft, SlideInFromRight, SlideInFromTop, SlideInFromBottom }
        public enum CloseAnimation { Fade, FadeScale, SlideOutToLeft, SlideOutToRight, SlideOutToTop, SlideOutToBottom }

        [Serializable]
        public class OverlayEntry
        {
            [Tooltip("Button that opens the overlay (optional if you call OpenOverlay yourself).")]
            public Button openButton;
            [Tooltip("The overlay screen (root object). A CanvasGroup is added automatically.")]
            public GameObject overlay;
            [Tooltip("Button inside the overlay that plays the close animation and hides it.")]
            public Button closeButton;

            [Header("Open")]
            public OpenAnimation openAnimation = OpenAnimation.FadeScale;
            public float openDuration = 0.35f;
            [Tooltip("Easing for opening. Default overshoots slightly (out-back).")]
            public AnimationCurve openEase = UiEase.OutBack();

            [Header("Close")]
            public CloseAnimation closeAnimation = CloseAnimation.FadeScale;
            public float closeDuration = 0.25f;
            [Tooltip("Easing for closing. Default accelerates out (in-cubic).")]
            public AnimationCurve closeEase = UiEase.InCubic();

            [Header("Shared")]
            [Tooltip("FadeScale: scale the overlay starts from / shrinks to.")]
            public float startScale = 0.8f;
            [Tooltip("Hide the overlay when the scene starts.")]
            public bool startHidden = true;
        }

        [SerializeField] List<OverlayEntry> overlays = new List<OverlayEntry>();

        /// <summary>Ready-made easing curves for the Inspector fields (also usable from code).</summary>
        public static class UiEase
        {
            public static AnimationCurve OutBack() => Build(t => { t -= 1f; return 1f + 2.70158f * t * t * t + 1.70158f * t * t; });
            public static AnimationCurve InBack() => Build(t => 2.70158f * t * t * t - 1.70158f * t * t);
            public static AnimationCurve OutCubic() => Build(t => { t -= 1f; return t * t * t + 1f; });
            public static AnimationCurve InCubic() => Build(t => t * t * t);
            public static AnimationCurve InOut() => AnimationCurve.EaseInOut(0, 0, 1, 1);

            static AnimationCurve Build(Func<float, float> f)
            {
                var c = new AnimationCurve();
                for (int i = 0; i <= 16; i++) { float t = i / 16f; c.AddKey(t, f(t)); }
                for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
                return c;
            }
        }

        struct Pose
        {
            public Vector2 position;
            public Vector3 scale;
            public float alpha;

            public static Pose Lerp(Pose a, Pose b, float t) => new Pose
            {
                position = Vector2.LerpUnclamped(a.position, b.position, t),
                scale = Vector3.LerpUnclamped(a.scale, b.scale, t),
                alpha = Mathf.Clamp01(Mathf.LerpUnclamped(a.alpha, b.alpha, t))
            };
        }

        class OverlayState
        {
            public OverlayEntry entry;
            public CanvasGroup group;
            public RectTransform rect;
            public Pose shown;          // resting pose
            public Pose current;
            public bool open;
            public Coroutine routine;
            public readonly List<Action> callbacks = new List<Action>();
        }

        readonly Dictionary<GameObject, OverlayState> _states = new Dictionary<GameObject, OverlayState>();
        readonly List<KeyValuePair<Button, UnityAction>> _listeners = new List<KeyValuePair<Button, UnityAction>>();

        // ------------------------------------------------------------- lifecycle

        void OnEnable()
        {
            foreach (var e in pointsHandler)
            {
                var entry = e; // capture per entry
                Listen(entry.button, () => OnClick(entry));
            }

            foreach (var o in overlays)
            {
                var entry = o;
                if (entry.overlay == null) continue;
                var state = GetState(entry);
                if (entry.startHidden) ApplyInstant(state, false);
                Listen(entry.openButton, () => OpenOverlay(entry.overlay));
                Listen(entry.closeButton, () => CloseOverlay(entry.overlay));
            }
        }

        void OnDisable()
        {
            foreach (var pair in _listeners)
                if (pair.Key != null) pair.Key.onClick.RemoveListener(pair.Value);
            _listeners.Clear();
        }

        void Listen(Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.AddListener(action);
            _listeners.Add(new KeyValuePair<Button, UnityAction>(button, action));
        }

        static void OnClick(PointsHandlerEntry e)
        {
            if (e.handler == null) { Debug.LogWarning("UiClickHanlder: entry has no PointsHandler."); return; }
            e.handler.AddPoints(e.amount);
        }

        // ------------------------------------------------- code API (no buttons needed)

        /// <summary>
        /// Real-game use: call from your own code and supply the parameters, with an optional callback.
        ///   clickHandler.ChangePoints(healthBar, -15f, () => Debug.Log("done"));
        /// </summary>
        public static void ChangePoints(PointsHandler handler, float amount, Action onComplete = null)
        {
            if (handler == null) { Debug.LogWarning("UiClickHanlder.ChangePoints: handler is null."); return; }
            handler.AddPoints(amount, onComplete);
        }

        // ------------------------------------------------------- public overlay API

        /// <summary>Animate the overlay in. Safe to wire from a normal Button OnClick().</summary>
        public void OpenOverlay(GameObject overlay) => Animate(overlay, true, null);

        /// <summary>Code API: same as OpenOverlay, with a callback when the animation has finished.</summary>
        public void OpenOverlay(GameObject overlay, Action onComplete) => Animate(overlay, true, onComplete);

        /// <summary>Reverse-animate the overlay out, then deactivate it.</summary>
        public void CloseOverlay(GameObject overlay) => Animate(overlay, false, null);

        /// <summary>Code API: same as CloseOverlay, with a callback when the overlay is fully hidden.</summary>
        public void CloseOverlay(GameObject overlay, Action onComplete) => Animate(overlay, false, onComplete);

        public void ToggleOverlay(GameObject overlay)
        {
            var state = FindState(overlay);
            if (state == null) return;
            Animate(overlay, !state.open, null);
        }

        /// <summary>Closes every overlay that is open.</summary>
        public void CloseAllOverlays()
        {
            foreach (var o in overlays)
                if (o.overlay != null && o.overlay.activeSelf) CloseOverlay(o.overlay);
        }

        public void ShowLogMessage()
        {
            Debug.Log("UiClickHanlder: ShowLogMessage called.");
        }

        // ------------------------------------------------------------ animation

        void Animate(GameObject overlay, bool open, Action onComplete)
        {
            var s = FindState(overlay);
            if (s == null)
            {
                Debug.LogWarning("UiClickHanlder: overlay is not in the Overlays list.", overlay);
                return;
            }
            if (onComplete != null) s.callbacks.Add(onComplete);
            if (!open && !overlay.activeSelf) { FireCallbacks(s); return; }   // already hidden
            if (s.routine != null) StopCoroutine(s.routine);

            Pose from;
            if (open && !overlay.activeSelf)
            {
                from = HiddenPose(s, (int)s.entry.openAnimation);
                ApplyPose(s, from);                         // no one-frame flash
                overlay.SetActive(true);
            }
            else from = s.current;                          // interrupted: continue from where it is

            s.open = open;
            s.group.blocksRaycasts = open;
            s.group.interactable = open;

            var e = s.entry;
            Pose to = open ? s.shown : HiddenPose(s, (int)e.closeAnimation);
            s.routine = StartCoroutine(Run(s, from, to, open ? e.openDuration : e.closeDuration,
                                           open ? e.openEase : e.closeEase, !open));
        }

        IEnumerator Run(OverlayState s, Pose from, Pose to, float duration, AnimationCurve ease, bool closing)
        {
            duration = Mathf.Max(0.0001f, duration);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                float k = ease != null && ease.length > 0 ? ease.Evaluate(Mathf.Clamp01(t)) : Mathf.Clamp01(t);
                ApplyPose(s, Pose.Lerp(from, to, k));
                yield return null;
            }
            ApplyPose(s, to);
            if (closing) s.entry.overlay.SetActive(false);
            s.routine = null;
            FireCallbacks(s);
        }

        static void FireCallbacks(OverlayState s)
        {
            if (s.callbacks.Count == 0) return;
            var pending = s.callbacks.ToArray();
            s.callbacks.Clear();
            foreach (var cb in pending) cb();
        }

        void ApplyInstant(OverlayState s, bool open)
        {
            if (s.routine != null) { StopCoroutine(s.routine); s.routine = null; }
            s.open = open;
            ApplyPose(s, open ? s.shown : HiddenPose(s, (int)s.entry.openAnimation));
            s.group.interactable = open;
            s.group.blocksRaycasts = open;
            s.entry.overlay.SetActive(open);
        }

        static void ApplyPose(OverlayState s, Pose p)
        {
            s.current = p;
            s.group.alpha = p.alpha;
            s.rect.anchoredPosition = p.position;
            s.rect.localScale = p.scale;
        }

        // kind: 0 Fade, 1 FadeScale, 2 Left, 3 Right, 4 Top, 5 Bottom
        static Pose HiddenPose(OverlayState s, int kind)
        {
            var p = s.shown;
            switch (kind)
            {
                case 0: p.alpha = 0f; break;
                case 1: p.alpha = 0f; p.scale = s.shown.scale * s.entry.startScale; break;
                default:
                    var parent = s.rect.parent as RectTransform;
                    float w = Mathf.Max(parent != null ? parent.rect.width : 0f, s.rect.rect.width);
                    float h = Mathf.Max(parent != null ? parent.rect.height : 0f, s.rect.rect.height);
                    Vector2 dir = kind == 2 ? Vector2.left : kind == 3 ? Vector2.right : kind == 4 ? Vector2.up : Vector2.down;
                    p.position = s.shown.position + new Vector2(dir.x * w, dir.y * h);
                    break;
            }
            return p;
        }

        // --------------------------------------------------------------- lookup

        OverlayState FindState(GameObject overlay)
        {
            if (overlay == null) return null;
            if (_states.TryGetValue(overlay, out var state)) return state;
            foreach (var o in overlays)
                if (o.overlay == overlay) return GetState(o);
            return null;
        }

        OverlayState GetState(OverlayEntry entry)
        {
            if (_states.TryGetValue(entry.overlay, out var state)) return state;

            var go = entry.overlay;
            var group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            var rect = (RectTransform)go.transform;

            state = new OverlayState
            {
                entry = entry,
                group = group,
                rect = rect,
                shown = new Pose { position = rect.anchoredPosition, scale = rect.localScale, alpha = 1f },
                open = go.activeSelf
            };
            state.current = state.shown;
            _states[go] = state;
            return state;
        }
    }
}
