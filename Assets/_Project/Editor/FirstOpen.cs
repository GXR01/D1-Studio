using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;

namespace Game.Editor
{
    [InitializeOnLoad]
    static class FirstOpen
    {
        static FirstOpen()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.update+=Open;
        }
        static void Open()
        {
                if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<2)return;
                EditorApplication.update-=Open;
                if (File.Exists("Library/D1.initialized")) return;
                var scene=EditorSceneManager.GetActiveScene();
                var entry=EditorBuildSettings.scenes.FirstOrDefault(s=>s.enabled);
                if(string.IsNullOrEmpty(scene.path)&&!scene.isDirty&&entry!=null)
                    EditorSceneManager.OpenScene(entry.path);
                File.WriteAllText("Library/D1.initialized","1");
        }
    }
}
