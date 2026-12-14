using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using MCPForUnity.Editor.Tools;
using MCPForUnity.Editor.Helpers;
using Newtonsoft.Json.Linq;
using Object=UnityEngine.Object;

namespace D1.Codex
{
    [McpForUnityTool("d1_scene",Description="Tuanjie scene operations under Assets. action: create/open/save. path: Assets/.../Name.scene. Never replaces a dirty scene.")]
    public static class D1Scene
    {
        public static object HandleCommand(JObject args)
        {
            string action=(string)args["action"],path=(string)args["path"]??"";
            Scene active=SceneManager.GetActiveScene();
            if(action=="save" && path=="")path=active.path;
            if(EditorApplication.isPlayingOrWillChangePlaymode||!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".scene",StringComparison.Ordinal)||
                path.Contains("..")||path.Contains("\\")||path.Contains(":")||!Directory.Exists(Path.GetDirectoryName(path)))
                return new ErrorResponse("请使用编辑模式和已有目录中的 Assets/.../Name.scene 路径");
            if(action!="save" && Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))return new ErrorResponse("请先保存场景");
            if(action=="open" && File.Exists(path))EditorSceneManager.OpenScene(path);
            else if(action=="create" && !File.Exists(path)){
                var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
                if(!EditorSceneManager.SaveScene(scene,path))return new ErrorResponse("创建失败");
            }
            else if(action=="save"&&path==active.path){if(!EditorSceneManager.SaveScene(active))return new ErrorResponse("保存失败");}
            else return new ErrorResponse("路径不存在、文件已存在或不是当前场景");
            return new SuccessResponse(path);
        }
    }

    [InitializeOnLoad]
    internal static class Context
    {
        static readonly Queue<string> errors=new Queue<string>();
        static Context()
        {
            Application.logMessageReceived+=(msg,stack,type)=>{
                if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){
                    if(errors.Count>=8)errors.Dequeue();
                    errors.Enqueue(msg+"\n"+stack);
                }
            };
        }
        internal static void Attach(string name,string text,string file=null)
        {
            if(string.IsNullOrWhiteSpace(text)){Session.Status("没有可附加的内容");return;}
            if(Session.Get("attach").Count>=10){Session.Status("最多 10 个附件");return;}
            Session.Get("attach").Add(new JObject{["name"]=name,["text"]=text.Length>6000?text.Substring(0,6000)+"…":text,["path"]=file});
            Session.Status("已附加 "+name);
        }
        internal static void Pick(Object obj)
        {
            if(!obj)return;
            string file=AssetDatabase.GetAssetPath(obj);
            if(!string.IsNullOrEmpty(file)){
                string ext=Path.GetExtension(file).ToLowerInvariant();
                Attach(obj.name,file,ext==".png"||ext==".jpg"||ext==".jpeg"?Path.GetFullPath(file):null);return;
            }
            if(obj is GameObject go) {
                var t=go.transform;
                var sb=new StringBuilder(go.scene.path+" / "+AnimationUtility.CalculateTransformPath(t,null)+"\nPosition "+t.position+" | Rotation "+t.eulerAngles+" | Scale "+t.localScale);
                foreach(var c in go.GetComponents<Component>()){
                    if(!c)continue;
                    sb.Append("\n"+c.GetType().Name);
                    if(c is MonoBehaviour mb)sb.Append(" "+AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(mb)));
                    var prop=new SerializedObject(c).GetIterator();int n=0;
                    while(n++<24&&prop.NextVisible(false)){
                        if(prop.propertyType==SerializedPropertyType.Float)sb.Append(" "+prop.name+"="+prop.floatValue);
                        if(prop.propertyType==SerializedPropertyType.Boolean)sb.Append(" "+prop.name+"="+prop.boolValue);
                    }
                }
                Attach(go.name,sb.ToString());
            }
        }
        internal static void Scene()
        {
            var scene=SceneManager.GetActiveScene();
            var sb=new StringBuilder(scene.path+"\n");
            foreach(var root in scene.GetRootGameObjects())
                foreach(var t in root.GetComponentsInChildren<Transform>(true).Take(120)){
                    sb.AppendLine(AnimationUtility.CalculateTransformPath(t,null)+" ["+string.Join(",",t.GetComponents<Component>().Where(c=>c).Select(c=>c.GetType().Name))+"]");
                    if(sb.Length>6000)break;
                }
            Attach("场景",sb.ToString());
        }
        internal static void Errors()
        {
            var payload=JObject.FromObject(ReadConsole.HandleCommand(new JObject{
                ["action"]="get",["types"]=new JArray("error"),["count"]=6,["format"]="detailed",["includeStacktrace"]=true
            }));
            var rows=payload["data"] as JArray;
            Attach("报错",rows!=null&&rows.Count>0?rows.ToString():string.Join("\n",errors));
        }
        internal static void Shot(bool scene)
        {
            var source=scene?SceneView.lastActiveSceneView?.camera:Camera.main;
            if(!source){Session.Status("未找到相机");return;}
            var dir=Path.Combine(Session.Root,"Library","D1");
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,Guid.NewGuid().ToString("N")+".png");
            if(!scene&&Application.isPlaying){
                ScreenCapture.CaptureScreenshot(path);
                int attempts=0;
                void Check(){
                    if(File.Exists(path)&&new FileInfo(path).Length>0){EditorApplication.update-=Check;Attach("游戏截图","Game View",path);}
                    else if(++attempts>500){EditorApplication.update-=Check;Session.Status("截图超时");}
                }
                EditorApplication.update+=Check;return;
            }
            var old=RenderTexture.active;
            var target=source.targetTexture;
            var rt=RenderTexture.GetTemporary(1024,Mathf.Clamp((int)(1024/Mathf.Max(.1f,source.aspect)),256,1536),24);
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try{
                source.targetTexture=rt;source.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG());
                Attach(scene?"场景截图":"相机截图",source.name,path);
            }finally{source.targetTexture=target;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);}
        }
        [MenuItem("Assets/D1 Codex/添加到对话",false,2020)]
        [MenuItem("GameObject/D1 Codex/添加到对话",false,20)]
        static void Selected()=>Prompt("");
        [MenuItem("GameObject/D1 Codex/分析选中物体",false,21)]static void Analyze()=>Prompt("分析选中物体的结构和行为。");
        [MenuItem("GameObject/D1 Codex/检查组件问题",false,22)]static void Components()=>Prompt("检查缺失组件、引用和配置问题。");
        [MenuItem("GameObject/D1 Codex/为物体创建脚本",false,23)]static void Create()=>Prompt("为这个对象创建并挂载脚本，实现 ");
        [MenuItem("Assets/D1 Codex/解释代码")]static void Explain()=>Prompt("解释这段代码。");
        [MenuItem("Assets/D1 Codex/优化代码")]static void Optimize()=>Prompt("分析并优化这段代码。");
        [MenuItem("Assets/D1 Codex/生成测试")]static void Test()=>Prompt("为选中的代码生成并运行测试。");
        static void Prompt(string prompt){
            if(prompt!="")Session.Data["draft"]=prompt;
            Panel.Open();
            foreach(var o in Selection.objects)Pick(o);
        }
    }
}
