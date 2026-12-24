using UnityEngine;
using UnityEngine.Events;

namespace GenericUIKit
{
    public enum UiIconEffect
    {
        [InspectorName("Spin (flat rotation)")] Spin,
        [InspectorName("Flip (3D rotation)")] Flip,
        [InspectorName("Move Vertical")] BobVertical,
        [InspectorName("Move Horizontal")] SwayHorizontal
    }

    public enum UiFlipAxis { Horizontal, Vertical }

    /// <summary>
    /// Animates a static icon: spin, flip, move up and down, or move side to side, once or in a loop.
    /// Works on UI Images and on world-space sprites. Start it with Play On Enable, from any UnityEvent
    /// (Play, PlayOnce, PlayLoop, Stop), or by a 2D collision or trigger.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Icon Animator")]
    public class UiIconAnimator : MonoBehaviour
    {
        [Tooltip("What to animate. Empty animates this object. Use a child to keep a collider on this object still.")]
        public Transform target;

        [Header("Effect")]
        public UiIconEffect effect = UiIconEffect.Spin;
        [Tooltip("Flip only. Horizontal turns like a coin; Vertical tumbles top over bottom.")]
        public UiFlipAxis flipAxis = UiFlipAxis.Horizontal;
        [Tooltip("Move only. Canvas units for UI, world units for sprites.")]
        public float distance = 10f;
        [Tooltip("Run the effect the other way round.")]
        public bool reverse;

        [Header("Timing")]
        [Min(0.05f), Tooltip("Seconds for one full cycle.")]
        public float duration = 1f;
        [Min(0f), Tooltip("Seconds to wait before starting. Use it to stagger a row of icons.")]
        public float delay;
        [Tooltip("Progress through one cycle. Keep the ends at 0 and 1 for a seamless loop.")]
        public AnimationCurve ease = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [Tooltip("Keep animating while the game is paused (Time.timeScale = 0).")]
        public bool useUnscaledTime = true;

        [Header("Playback")]
        public bool playOnEnable = true;
        [Tooltip("On: repeat until stopped. Off: one cycle.")]
        public bool loop = true;
        [Tooltip("Restart when a 2D collider or trigger touches this object. Needs a Collider2D, and a Rigidbody2D on one side.")]
        public bool playOnCollision;
        [Tooltip("Invoked when a single cycle finishes. Never invoked while looping.")]
        public UnityEvent onComplete = new UnityEvent();

        public bool IsPlaying { get; private set; }

        Transform _target;
        RectTransform _rect;
        UiIconEffect _effect;       // the effect that is running, so Stop restores the right thing
        Quaternion _restRotation;
        float _restPosition;        // along the moving axis only
        float _writtenPosition;
        float _elapsed;
        bool _settingsChanged;

        bool Moves => _effect == UiIconEffect.BobVertical || _effect == UiIconEffect.SwayHorizontal;
        int Axis => _effect == UiIconEffect.BobVertical ? 1 : 0;

        void OnEnable() { if (playOnEnable) Play(); }
        void OnDisable() { Stop(); }

        /// <summary>Starts from the rest pose using the current settings. Shows the object if it was hidden.</summary>
        [ContextMenu("Play")]
        public void Play()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Stop();
            _target = target != null ? target : transform;
            _rect = _target as RectTransform;
            _effect = effect;
            _restRotation = _target.localRotation;
            if (Moves) _restPosition = _writtenPosition = ReadPosition();
            _elapsed = -delay;
            IsPlaying = true;
        }

        public void PlayOnce() { loop = false; Play(); }

        public void PlayLoop() { loop = true; Play(); }

        /// <summary>Stops and puts the icon back in its rest pose.</summary>
        [ContextMenu("Stop")]
        public void Stop()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            if (_target != null) Pose(0f);
        }

#if UNITY_EDITOR
        // Effect and Target are read when playback starts, so restart to show Inspector edits made in Play mode.
        void OnValidate() { if (Application.isPlaying) _settingsChanged = true; }
#endif

        void Update()
        {
            if (_settingsChanged)
            {
                _settingsChanged = false;
                if (IsPlaying || playOnEnable) Play();
            }
            if (!IsPlaying) return;
            if (_target == null) { IsPlaying = false; return; }

            _elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (_elapsed < 0f) return;

            float cycle = _elapsed / Mathf.Max(0.05f, duration);
            if (!loop && cycle >= 1f)
            {
                Stop();
                onComplete.Invoke();
                return;
            }
            Pose(ease.Evaluate(Mathf.Repeat(cycle, 1f)));
        }

        // Every effect starts and ends on the rest pose, so progress 0 is also how it is restored.
        void Pose(float progress)
        {
            float direction = reverse ? -1f : 1f;
            if (Moves)
            {
                // A layout group or game code may have moved the icon since the last frame: follow it.
                float current = ReadPosition();
                if (Mathf.Abs(current - _writtenPosition) > 0.001f) _restPosition = current;
                _writtenPosition = _restPosition + Mathf.Sin(progress * Mathf.PI * 2f) * distance * direction;
                WritePosition(_writtenPosition);
                return;
            }
            Vector3 axis = _effect == UiIconEffect.Spin ? Vector3.back
                         : flipAxis == UiFlipAxis.Horizontal ? Vector3.up : Vector3.right;
            _target.localRotation = _restRotation * Quaternion.AngleAxis(progress * 360f * direction, axis);
        }

        float ReadPosition() => _rect != null ? _rect.anchoredPosition[Axis] : _target.localPosition[Axis];

        void WritePosition(float value)
        {
            if (_rect != null)
            {
                var p = _rect.anchoredPosition;
                p[Axis] = value;
                _rect.anchoredPosition = p;
            }
            else
            {
                var p = _target.localPosition;
                p[Axis] = value;
                _target.localPosition = p;
            }
        }

#if UIKIT_PHYSICS_2D
        void OnTriggerEnter2D(Collider2D other) { PlayFromCollision(); }
        void OnCollisionEnter2D(Collision2D collision) { PlayFromCollision(); }

        // Unity delivers these to disabled components too.
        void PlayFromCollision() { if (playOnCollision && isActiveAndEnabled) Play(); }
#endif
    }
}
