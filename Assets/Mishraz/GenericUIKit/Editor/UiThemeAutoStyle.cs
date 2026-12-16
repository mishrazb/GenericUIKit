using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GenericUIKit.EditorTools
{
    /// <summary>Keeps standard Unity controls styled in edit mode: when a scene opens or the hierarchy changes.</summary>
    [InitializeOnLoad]
    static class UiThemeAutoStyle
    {
        static bool _queued;

        static UiThemeAutoStyle()
        {
            EditorApplication.hierarchyChanged += Queue;
            EditorSceneManager.sceneOpened += (_, __) => Queue();
            Queue();
        }

        static void Queue()
        {
            if (_queued || Application.isPlaying) return;
            _queued = true;
            EditorApplication.delayCall += () =>
            {
                _queued = false;
                if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
                UiThemeStyler.StyleAllCanvases();
            };
        }
    }
}
