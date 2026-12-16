using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Generic points/number animator. Put it on a bar (e.g. HealthBar) and call
    /// AddPoints / RemovePoints / SetPoints (e.g. from a "+10 Health" button's OnClick).
    /// The value is clamped to [minValue, maxValue] and eased with Mathf.Lerp.
    /// Drives a Slider (the kit's bars) and/or a RectTransform width, plus an optional label.
    /// </summary>
    [DisallowMultipleComponent]
    public class PointsHandler : MonoBehaviour
    {
        [Header("Targets (all optional, auto-found when empty)")]
        [Tooltip("Bar object (e.g. HealthBar). Its child Slider and Label are found automatically. Leave empty if this script is on the bar.")]
        [SerializeField] GameObject target;
        [Tooltip("Slider to animate (normalized 0-1). Auto-found in children.")]
        [SerializeField] Slider targetSlider;
        [Tooltip("Optional RectTransform whose width is animated from 0 to its starting width.")]
        [SerializeField] RectTransform targetRect;
        [Tooltip("Optional text showing the value. Auto-found in children.")]
        [SerializeField] TMP_Text label;
        [Tooltip("{0} = current value, {1} = max value. Use just {0} for a plain number, e.g. \"{0}\" or \"Coins: {0}\".")]
        [SerializeField] string labelFormat = "{0}/{1}";
        [Tooltip("Decimal places shown for {0}. 0 = whole numbers.")]
        [SerializeField, Range(0, 3)] int decimals = 0;

        [Header("Values")]
        [SerializeField] float minValue = 0f;
        [Tooltip("Off = no upper limit (text-only counters like coins or score; a bar then has nothing to fill).")]
        [SerializeField] bool hasMax = true;
        [SerializeField] float maxValue = 100f;
        [SerializeField] float startValue = 80f;

        [Header("Animation")]
        [SerializeField] float duration = 0.5f;
        [SerializeField] AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Play On Enable (loading bars)")]
        [Tooltip("When this object becomes active (e.g. its overlay opens) the bar restarts at Min and fills to Max by itself.")]
        [SerializeField] bool playOnEnable = false;
        [Tooltip("Seconds to wait before filling, so the bar starts after the overlay's open animation.")]
        [SerializeField, Min(0f)] float playDelay = 0.3f;
        [Tooltip("Seconds the fill takes from Min to Max.")]
        [SerializeField, Min(0.05f)] float playDuration = 2.5f;
        [SerializeField] AnimationCurve playEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Events")]
        public UnityEvent<float> onValueChanged;
        public UnityEvent onFull;
        public UnityEvent onEmpty;

        float _target;
        float _displayed;
        float _fullWidth;
        Coroutine _routine;
        readonly System.Collections.Generic.List<Action> _callbacks = new System.Collections.Generic.List<Action>();

        /// <summary>The value being animated towards.</summary>
        public float Value => _target;
        /// <summary>The value currently shown on screen.</summary>
        public float DisplayedValue => _displayed;
        public float Max => hasMax ? maxValue : float.PositiveInfinity;

        void Reset()
        {
            if (GetComponent<Selectable>() != null) return; // on a button: assign 'target' manually
            targetSlider = GetComponentInChildren<Slider>();
            label = GetComponentInChildren<TMP_Text>();
        }

        void Awake()
        {
            // Works when placed on the bar itself, or on a button with 'target' pointing at the bar.
            var root = target != null ? target : gameObject;
            if (targetSlider == null && targetRect == null) targetSlider = root.GetComponentInChildren<Slider>(true);
            // Only auto-find the label on the target, never on a button's own text.
            if (label == null && (target != null || GetComponent<Selectable>() == null)) label = root.GetComponentInChildren<TMP_Text>(true);
            // Never write the value into a button's text (stale references from older versions).
            if (label != null && label.GetComponentInParent<Button>() != null) label = null;
            if (targetSlider == null && targetRect == null && label == null)
                Debug.LogWarning("PointsHandler: nothing to animate. Assign 'target' (a bar or a text object) or a Label.", this);
            if (targetRect != null) _fullWidth = targetRect.sizeDelta.x;
            SetPoints(startValue, true);
        }

        void OnEnable()
        {
            if (playOnEnable && hasMax && Application.isPlaying) Play();
        }

        /// <summary>Restarts at Min and fills to Max over Play Duration (also callable from a UnityEvent).</summary>
        public void Play()
        {
            if (!isActiveAndEnabled || !hasMax) return;
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            _routine = StartCoroutine(PlayRoutine());
        }

        IEnumerator PlayRoutine()
        {
            _target = minValue;
            Apply(minValue);
            if (playDelay > 0f) yield return new WaitForSecondsRealtime(playDelay);
            _target = maxValue;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.05f, playDuration);
                Apply(Mathf.Lerp(minValue, maxValue, playEase.Evaluate(Mathf.Clamp01(t))));
                yield return null;
            }
            Apply(maxValue);
            _routine = null;
            onValueChanged?.Invoke(_target);
            onFull?.Invoke();
            FireCallbacks();
        }

        // Inspector / UnityEvent friendly (one float argument).
        public void AddPoints(float amount) => SetPoints(_target + amount, false, null);
        public void RemovePoints(float amount) => SetPoints(_target - amount, false, null);
        public void SetPoints(float value) => SetPoints(value, false, null);
        public void SetPoints(float value, bool instant) => SetPoints(value, instant, null);

        // Code API: pass an optional callback that runs when the animation has finished.
        //   healthBar.AddPoints(25f, () => Debug.Log("Health animation done"));
        public void AddPoints(float amount, Action onComplete) => SetPoints(_target + amount, false, onComplete);
        public void RemovePoints(float amount, Action onComplete) => SetPoints(_target - amount, false, onComplete);

        public void SetPoints(float value, bool instant, Action onComplete)
        {
            if (onComplete != null) _callbacks.Add(onComplete);
            float previous = _target;
            _target = hasMax ? Mathf.Clamp(value, minValue, maxValue) : Mathf.Max(value, minValue);

            if (_routine != null) { StopCoroutine(_routine); _routine = null; }

            if (instant || duration <= 0f || !isActiveAndEnabled)
            {
                Apply(_target);
                FireCallbacks();
            }
            else
            {
                _routine = StartCoroutine(Animate(_displayed, _target));
            }

            if (!Mathf.Approximately(previous, _target))
            {
                onValueChanged?.Invoke(_target);
                if (hasMax && Mathf.Approximately(_target, maxValue)) onFull?.Invoke();
                else if (Mathf.Approximately(_target, minValue)) onEmpty?.Invoke();
            }
        }

        IEnumerator Animate(float from, float to)
        {
            // Starts from the currently displayed value, so rapid clicks continue smoothly.
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                Apply(Mathf.Lerp(from, to, ease.Evaluate(Mathf.Clamp01(t))));
                yield return null;
            }
            Apply(to);
            _routine = null;
            FireCallbacks();
        }

        void FireCallbacks()
        {
            if (_callbacks.Count == 0) return;
            var pending = _callbacks.ToArray();
            _callbacks.Clear();
            foreach (var cb in pending) cb();
        }

        void Apply(float value)
        {
            _displayed = value;
            float normalized = hasMax ? Mathf.InverseLerp(minValue, maxValue, value) : 1f;

            if (hasMax && targetSlider != null) targetSlider.normalizedValue = normalized;

            if (hasMax && targetRect != null)
            {
                var size = targetRect.sizeDelta;
                size.x = Mathf.Lerp(0f, _fullWidth, normalized);
                targetRect.sizeDelta = size;
            }
  
            if (label != null)
            {
                float shown = (float)System.Math.Round(value, decimals);
                label.text = string.Format(labelFormat, shown.ToString("F" + decimals),
                    hasMax ? maxValue.ToString("F" + decimals) : "");
            }
        }

        void OnValidate()
        {
            if (maxValue < minValue) maxValue = minValue;
            startValue = hasMax ? Mathf.Clamp(startValue, minValue, maxValue) : Mathf.Max(startValue, minValue);
            duration = Mathf.Max(0f, duration);
        }
    }
} 
