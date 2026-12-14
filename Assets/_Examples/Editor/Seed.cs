using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;

namespace D1.Examples
{
    public static class Seed
    {
        public static void Generate()
        {
            string[] paths={"Assets/_Examples/Demo2D/Orbit2D.scene","Assets/_Examples/Demo3D/Orbit3D.scene","Assets/_Project/Scenes/Main2D.scene","Assets/_Project/Scenes/Main3D.scene"};
            foreach (string path in paths) {
                bool flat=path.Contains("2D");
                bool demo=path.Contains("Orbit");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject(demo?"Orbit Run":"World");
                if(demo)root.AddComponent<OrbitRun>().flat=flat;
                var cam=new GameObject("Main Camera").AddComponent<Camera>();
                cam.gameObject.tag="MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
                cam.transform.SetParent(root.transform);
                cam.orthographic=flat;
                cam.orthographicSize=7;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.055f,.068f,.14f);
                cam.transform.position=flat?new Vector3(0,0,-12):new Vector3(0,10,-7);
                if(!flat) {
                    cam.transform.rotation=Quaternion.Euler(55,0,0);
                    var sun=new GameObject("Sun").AddComponent<Light>(); sun.type=LightType.Directional;
                    sun.transform.rotation=Quaternion.Euler(55,-26,0); sun.intensity=1.25f;
                    sun.shadows=LightShadows.Soft;
                }
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException(path);
            }
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes=paths.Select((p,i)=>new EditorBuildSettingsScene(p,i==0)).ToArray();
        }
    }
}
