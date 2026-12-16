using UnityEngine;

namespace GenericUIKit
{
    /// <summary>Add to any object (and everything below it) that a <see cref="UiThemeStyler"/> must leave alone.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Theme Ignore")]
    public class UiThemeIgnore : MonoBehaviour { }
}
