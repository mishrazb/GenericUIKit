using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GenericUIKit.EditorTools
{
    /// <summary>Keeps standard Unity controls styled in edit mode: when a scene opens or the hierarchy changes.</summary>
    [InitializeOnLoad]
    static class UiThemeAutoStyle
    {
        static UiThemeAutoStyle()
        {
            EditorApplication.hierarchyChanged += Queue;
            EditorSceneManager.sceneOpened += (_, __) => Queue();
            Queue();
        }

        static void Queue()
        {
            if (Application.isPlaying) return;
            // Removing before adding keeps exactly one pending call, so no static flag is needed.
            EditorApplication.delayCall -= Run;
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            UiThemeStyler.StyleAllCanvases();
        }
    }
}
