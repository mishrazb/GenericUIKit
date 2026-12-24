using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Shows a slider's value as text, e.g. "65%" on a health or progress bar.
    /// Put it on a Slider and it finds the Slider and a child Text / TMP label by itself.
    /// Works with both legacy Text and TextMeshPro.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Generic UI Kit/Ui Slider Label")]
    public class UiSliderLabel : MonoBehaviour
    {
        [Tooltip("Slider to read. Auto-found on this object.")]
        [SerializeField] Slider slider;
        [Tooltip("Legacy Text to write to. Auto-found in children when empty.")]
        [SerializeField] Text legacyLabel;
        [Tooltip("TextMeshPro label to write to. Auto-found in children when empty.")]
        [SerializeField] TMP_Text tmpLabel;
        [Tooltip("{0} = percent (0-100). Use \"{0}%\" for 65%, or \"HP {0}\" for a plain number.")]
        [SerializeField] string format = "{0}%";

        void Reset() => Find();
        void Awake() => Find();

        void Find()
        {
            if (slider == null) slider = GetComponent<Slider>();
            if (legacyLabel == null) legacyLabel = GetComponentInChildren<Text>(true);
            if (tmpLabel == null) tmpLabel = GetComponentInChildren<TMP_Text>(true);
        }

        void OnEnable()
        {
            if (slider == null) return;
            slider.onValueChanged.AddListener(Refresh);
            Refresh(slider.value);
        }

        void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(Refresh);
        }

        void Refresh(float _)
        {
            if (slider == null) return;
            string s = string.Format(format, Mathf.RoundToInt(slider.normalizedValue * 100f));
            if (legacyLabel != null) legacyLabel.text = s;
            if (tmpLabel != null) tmpLabel.text = s;
        }

        void OnValidate()
        {
            if (!Application.isPlaying) Refresh(0f);
        }
    }
}
