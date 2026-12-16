using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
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
            [Range(0.05f, 2f)] public float openDuration = 0.35f;
            [Tooltip("Easing for opening. Default overshoots slightly (out-back).")]
            public AnimationCurve openEase = UiEase.OutBack();

            [Header("Close")]
            public CloseAnimation closeAnimation = CloseAnimation.FadeScale;
            [Range(0.05f, 2f)] public float closeDuration = 0.25f;
            [Tooltip("Easing for closing. Default accelerates out (in-cubic).")]
            public AnimationCurve closeEase = UiEase.InCubic();

            [Header("Shared")]
            [Tooltip("FadeScale: scale the overlay starts from / shrinks to.")]
            [Range(0.1f, 3f)] public float startScale = 0.8f;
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

        // ---------------------------------------------------------- result sequence

        /// <summary>
        /// Intro for a result / victory screen. Plays when its overlay is opened through this handler:
        /// 1) the stars pop in one by one, 2) the score counts up, 3) the buttons fade in from the bottom.
        /// </summary>
        [Serializable]
        public class ResultSequenceEntry
        {
            [Tooltip("The overlay (must also be in the Overlays list), e.g. Overlay_Victory.")]
            public GameObject overlay;

            [Header("1. Stars")]
            [Tooltip("Star objects in the order they should pop in.")]
            public RectTransform[] stars;
            [Range(0f, 1.5f), Tooltip("Seconds between one star and the next.")] public float starInterval = 0.25f;
            [Range(0.05f, 2f)] public float starDuration = 0.45f;
            public AnimationCurve starEase = UiEase.OutBack();

            [Header("2. Score")]
            [Tooltip("A PointsHandler on the score text (Has Max off, Start Value 0, Label Format like +{0}).")]
            public PointsHandler score;
            [Min(0f)] public float scoreValue = 250f;
            [Range(0f, 3f)] public float scoreDelay = 0.15f;

            [Header("3. Buttons")]
            [Tooltip("The buttons row/panel. A CanvasGroup is added automatically.")]
            public RectTransform buttons;
            [Range(0.05f, 2f)] public float buttonsDuration = 0.4f;
            [Tooltip("Pixels the panel rises from.")]
            [Range(0f, 600f)] public float buttonsSlide = 160f;
            [Range(0f, 3f)] public float buttonsDelay = 0.1f;
        }

        [SerializeField] List<ResultSequenceEntry> resultSequences = new List<ResultSequenceEntry>();

        // ------------------------------------------------------------ scene loading

        [Serializable]
        public class SceneButtonEntry
        {
            [Tooltip("Button that loads the scene, e.g. the Next button in Overlay_Victory.")]
            public Button button;
            [Tooltip("Scene name or build path. It must be added to File > Build Settings.")]
            public string sceneName = "UIKit_Demo_Level";
        }

        [SerializeField] List<SceneButtonEntry> sceneButtons = new List<SceneButtonEntry>();

        readonly Dictionary<Transform, Coroutine> _helperRoutines = new Dictionary<Transform, Coroutine>();
        readonly Dictionary<ResultSequenceEntry, Coroutine> _sequenceRoutines = new Dictionary<ResultSequenceEntry, Coroutine>();
        readonly Dictionary<Transform, Vector3> _restScale = new Dictionary<Transform, Vector3>();
        readonly Dictionary<RectTransform, Vector2> _restPos = new Dictionary<RectTransform, Vector2>();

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

            foreach (var sb in sceneButtons)
            {
                var entry = sb;
                Listen(entry.button, () => LoadScene(entry.sceneName));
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
                var seq = FindSequence(overlay);
                if (seq != null)
                {
                    PrepareSequence(seq);                   // intro state before the first visible frame
                    s.callbacks.Add(() => PlaySequence(seq));
                }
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
            s.routine = StartCoroutine(Run(s, from, to, Mathf.Clamp(open ? e.openDuration : e.closeDuration, 0.05f, 5f),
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
                case 1: p.alpha = 0f; p.scale = s.shown.scale * Mathf.Clamp(Mathf.Abs(s.entry.startScale), 0.01f, 3f); break;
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

        // ------------------------------------------------------------ replay / scenes

        /// <summary>Replays the first Result Sequences entry (element 0). Wire it to a Replay button's OnClick().</summary>
        public void ReplayResultSequence() => ReplayResultSequence(0);

        /// <summary>
        /// Replays a result sequence from the start: resets the stars, score and buttons, then plays them again.
        /// Opens the overlay first if it is hidden.
        /// </summary>
        public void ReplayResultSequence(int index)
        {
            if (index < 0 || index >= resultSequences.Count)
            {
                Debug.LogWarning("UiClickHanlder: no Result Sequences entry at index " + index);
                return;
            }
            var q = resultSequences[index];
            if (q.overlay == null) return;

            if (!q.overlay.activeInHierarchy) { OpenOverlay(q.overlay); return; }   // opening plays the sequence itself

            PrepareSequence(q);
            PlaySequence(q);
        }

        /// <summary>
        /// Unloads the current scene and loads another one (Single mode).
        /// The scene must be listed in File > Build Settings.
        /// </summary>
        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) { Debug.LogWarning("UiClickHanlder.LoadScene: scene name is empty."); return; }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"UiClickHanlder: scene '{sceneName}' is not in Build Settings (File > Build Settings > Add Open Scenes).");
                return;
            }
            Time.timeScale = 1f;   // a paused game must not freeze the next scene
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }

        // ------------------------------------------------- scale / fade helpers

        /// <summary>
        /// Scale helper: pops <paramref name="target"/> from <paramref name="fromScale"/> (x its normal scale)
        /// up to normal. Default ease overshoots slightly. Great for stars, badges and rewards.
        ///   ui.ScaleIn(star, 0.45f, 0f, delay: 0.3f, onComplete: () => Debug.Log("popped"));
        /// </summary>
        public void ScaleIn(RectTransform target, float duration = 0.45f, float fromScale = 0f,
                            float delay = 0f, AnimationCurve ease = null, Action onComplete = null)
        {
            if (target == null) return;
            if (!_restScale.TryGetValue(target, out var rest)) _restScale[target] = rest = target.localScale;
            StopHelper(target);
            _helperRoutines[target] = StartCoroutine(ScaleRoutine(target, rest, fromScale, Mathf.Max(0.05f, duration), delay, ease ?? UiEase.OutBack(), onComplete));
        }

        /// <summary>Fade a panel in while it rises from below (slideUp pixels). Uses a CanvasGroup (added if missing).</summary>
        public void FadeInFromBottom(RectTransform target, float duration = 0.4f, float slideUp = 160f,
                                     float delay = 0f, AnimationCurve ease = null, Action onComplete = null)
        {
            if (target == null) return;
            if (!_restPos.TryGetValue(target, out var rest)) _restPos[target] = rest = target.anchoredPosition;
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
            StopHelper(target);
            _helperRoutines[target] = StartCoroutine(FadeRoutine(target, group, rest, slideUp, Mathf.Max(0.05f, duration), delay, ease ?? UiEase.OutCubic(), onComplete));
        }

        void StopHelper(Transform target)
        {
            if (_helperRoutines.TryGetValue(target, out var c) && c != null) StopCoroutine(c);
            _helperRoutines.Remove(target);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator ScaleRoutine(RectTransform target, Vector3 rest, float from, float duration,
                                        float delay, AnimationCurve ease, Action onComplete)
        {
            target.localScale = rest * from;
            if (delay > 0f) yield return Wait(delay);
            for (float t = 0f; t < 1f && target != null; t += Time.unscaledDeltaTime / duration)
            {
                target.localScale = Vector3.LerpUnclamped(rest * from, rest, ease.Evaluate(Mathf.Clamp01(t)));
                yield return null;
            }
            if (target != null) target.localScale = rest;
            onComplete?.Invoke();
        }

        static IEnumerator FadeRoutine(RectTransform target, CanvasGroup group, Vector2 rest, float slide, float duration,
                                       float delay, AnimationCurve ease, Action onComplete)
        {
            group.alpha = 0f;
            target.anchoredPosition = rest + Vector2.down * slide;
            if (delay > 0f) yield return Wait(delay);
            for (float t = 0f; t < 1f && target != null; t += Time.unscaledDeltaTime / duration)
            {
                float k = ease.Evaluate(Mathf.Clamp01(t));
                group.alpha = Mathf.Clamp01(k);
                target.anchoredPosition = Vector2.LerpUnclamped(rest + Vector2.down * slide, rest, k);
                yield return null;
            }
            if (target != null) { group.alpha = 1f; target.anchoredPosition = rest; }
            onComplete?.Invoke();
        }

        // ------------------------------------------------------- result sequence

        /// <summary>Plays the star, score, buttons intro for an overlay in the Result Sequences list.</summary>
        public void PlayResultSequence(GameObject overlay)
        {
            var seq = FindSequence(overlay);
            if (seq == null) { Debug.LogWarning("UiClickHanlder: overlay is not in the Result Sequences list.", overlay); return; }
            PrepareSequence(seq);
            PlaySequence(seq);
        }

        ResultSequenceEntry FindSequence(GameObject overlay)
        {
            foreach (var e in resultSequences) if (e.overlay == overlay) return e;
            return null;
        }

        void PrepareSequence(ResultSequenceEntry q)
        {
            foreach (var star in q.stars)
            {
                if (star == null) continue;
                StopHelper(star);                           // a running pop-in from an earlier play must not fight the reset
                if (!_restScale.ContainsKey(star)) _restScale[star] = star.localScale;
                star.localScale = Vector3.zero;
            }
            if (q.score != null) q.score.SetPoints(0f, true);
            if (q.buttons != null)
            {
                StopHelper(q.buttons);
                if (_restPos.TryGetValue(q.buttons, out var restPos)) q.buttons.anchoredPosition = restPos;
                else _restPos[q.buttons] = q.buttons.anchoredPosition;
                var g = q.buttons.GetComponent<CanvasGroup>();
                if (g == null) g = q.buttons.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                g.interactable = false;
                g.blocksRaycasts = false;
            }
        }

        void PlaySequence(ResultSequenceEntry q)
        {
            if (q.overlay == null || !q.overlay.activeInHierarchy) return;
            if (_sequenceRoutines.TryGetValue(q, out var running) && running != null) StopCoroutine(running);   // restart cleanly
            _sequenceRoutines[q] = StartCoroutine(SequenceRoutine(q));
        }

        IEnumerator SequenceRoutine(ResultSequenceEntry q)
        {
            // Clamp so a value dragged to something silly in the Inspector cannot break the sequence.
            float starDuration = Mathf.Clamp(q.starDuration, 0.05f, 3f);
            float starInterval = Mathf.Clamp(q.starInterval, 0f, 2f);
            float buttonsDuration = Mathf.Clamp(q.buttonsDuration, 0.05f, 3f);
            float buttonsSlide = Mathf.Clamp(q.buttonsSlide, 0f, 1000f);

            // The score label may have just been enabled for the first time (its own Start Value runs then): zero it again.
            if (q.score != null) q.score.SetPoints(0f, true);

            // 1. stars, one after the other
            foreach (var star in q.stars)
            {
                if (star == null) continue;
                ScaleIn(star, starDuration, 0f, 0f, q.starEase);
                yield return Wait(starInterval);
            }
            yield return Wait(starDuration * 0.6f);

            // 2. score counts up (PointsHandler lerp), wait until it has finished
            if (q.score != null)
            {
                yield return Wait(Mathf.Max(0f, q.scoreDelay));
                bool done = false;
                q.score.SetPoints(Mathf.Max(0f, q.scoreValue), false, () => done = true);
                while (!done) yield return null;
            }

            // 3. buttons fade in from the bottom, then become clickable
            if (q.buttons != null)
            {
                yield return Wait(Mathf.Max(0f, q.buttonsDelay));
                var group = q.buttons.GetComponent<CanvasGroup>();
                FadeInFromBottom(q.buttons, buttonsDuration, buttonsSlide, 0f, null, () =>
                {
                    if (group != null) { group.interactable = true; group.blocksRaycasts = true; }
                });
            }
            _sequenceRoutines[q] = null;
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
