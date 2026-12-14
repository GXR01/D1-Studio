using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Newtonsoft.Json.Linq;
using static D1.Codex.Session;

namespace D1.Codex
{
    internal sealed class Panel : EditorWindow
    {
        const string Base="#191B22",Card="#252833",Tint="#ADAAFF",Ink="#DDE1F0",Dim="#9FA7BC",Accent="#6658E8";
        static Color C(string s){ColorUtility.TryParseHtmlString(s,out Color c);return c;}
        Label state;
        ListView messages;
        TextField draft;
        VisualElement info,extras,footer,drawer;
        bool refresh,follow=true;
        double last;
        [MenuItem("Window/D1 Codex %#j")]
        internal static void Open()
        {
            var inspector=typeof(EditorWindow).Assembly.GetType("UnityEditor.InspectorWindow");
            var w=inspector!=null?GetWindow<Panel>("D1 Codex",true,inspector):GetWindow<Panel>("D1 Codex");
            w.minSize=new Vector2(320,360);w.Show();
        }
        static void Surface(VisualElement e,string color,int pad=6,int radius=8)
        {
            var s=e.style;s.backgroundColor=C(color);
            s.paddingLeft=s.paddingTop=s.paddingRight=s.paddingBottom=pad;
            s.borderBottomLeftRadius=s.borderBottomRightRadius=s.borderTopLeftRadius=s.borderTopRightRadius=radius;
        }
        static VisualElement Row(VisualElement parent,bool wrap=true)
        {
            var r=new VisualElement();parent.Add(r);
            r.style.flexDirection=FlexDirection.Row;r.style.alignItems=Align.Center;
            r.style.flexWrap=wrap?Wrap.Wrap:Wrap.NoWrap;return r;
        }
        static Label L(VisualElement p,string text,string color=Ink,int size=13)
        {
            var l=new Label(text);p.Add(l);l.enableRichText=false;
            l.style.fontSize=size;l.style.color=C(color);l.style.whiteSpace=WhiteSpace.Normal;l.style.marginTop=3;l.style.marginBottom=3;
            l.selection.isSelectable=true;return l;
        }
        static Button B(VisualElement p,string name,Action action,string color=Card)
        {
            var b=new Button(action){text=name};p.Add(b);
            Surface(b,color,5,6);b.style.color=C(Ink);b.style.fontSize=12;b.style.height=27;
            b.style.borderBottomWidth=b.style.borderLeftWidth=b.style.borderRightWidth=b.style.borderTopWidth=0;
            b.style.paddingLeft=b.style.paddingRight=8;b.style.marginRight=3;
            b.RegisterCallback<MouseEnterEvent>(_=>b.style.backgroundColor=C("#504C78"));
            b.RegisterCallback<MouseLeaveEvent>(_=>b.style.backgroundColor=C(color));return b;
        }
        void OnEnable(){Changed+=Mark;}
        void OnDisable(){Changed-=Mark;}
        void Mark()=>refresh=true;
        void Update(){if(refresh&&draft!=null&&EditorApplication.timeSinceStartup-last>.10){last=EditorApplication.timeSinceStartup;refresh=false;Refresh();}}
        public void CreateGUI()
        {
            var root=rootVisualElement;root.Clear();Surface(root,Base,9,0);
            var head=Row(root,false);
            var logo=L(head,"D1   /   Codex",Ink,16);logo.style.unityFontStyleAndWeight=FontStyle.Bold;logo.style.flexGrow=1;
            B(head,"＋",()=>{if(!Busy){Reset();Data["draft"]="";drawer.Clear();}});
            B(head,"历史",()=>{Threads();Show("history");});
            B(head,"设置",()=>Show("settings"));
            state=L(root,"",Dim,11);state.tooltip=Root;
            drawer=new VisualElement();root.Add(drawer);drawer.style.maxHeight=Length.Percent(45);
            messages=new ListView{virtualizationMethod=CollectionVirtualizationMethod.DynamicHeight,selectionType=SelectionType.None};
            messages.style.flexGrow=1;messages.style.minHeight=60;messages.makeItem=()=>new VisualElement();
            messages.bindItem=(row,n)=>{
                row.Clear();var item=(JToken)messages.itemsSource[n];string role=(string)item["role"],text=(string)item["text"]??"";
                Surface(row,role=="user"?"#30304A":Base,9);row.style.marginTop=5;
                if(role=="tool"){
                    var chunks=text.Split(new[]{'\n'},2);var f=new Foldout{text=chunks[0],value=false};row.Add(f);
                    f.tooltip=chunks[0];if(chunks.Length>1)f.RegisterValueChangedCallback(e=>{f.Clear();if(e.newValue)L(f,chunks[1].Substring(0,Math.Min(6000,chunks[1].Length)),Dim,11);});
                }else{
                    var h=Row(row);L(h,role=="user"?"你":"✦  Codex",Tint,12).style.flexGrow=1;
                    B(h,"复制",()=>EditorGUIUtility.systemCopyBuffer=text,Base);
                    Markdown(row,text);
                }
            };
            messages.RegisterCallback<WheelEvent>(e=>{if(e.delta.y<0)follow=false;});
            root.Add(messages);
            info=new VisualElement();root.Add(info);
            var box=new VisualElement();root.Add(box);Surface(box,Card,6);
            extras=new VisualElement();box.Add(extras);
            draft=new TextField{multiline=true};box.Add(draft);
            draft.style.minHeight=60;draft.style.maxHeight=125;draft.style.fontSize=14;
            draft.RegisterValueChangedCallback(e=>Data["draft"]=e.newValue);
            draft.RegisterCallback<KeyDownEvent>(e=>{
                if(e.keyCode==KeyCode.V && e.ctrlKey && string.IsNullOrEmpty(EditorGUIUtility.systemCopyBuffer)){Paste();return;}
                if(e.keyCode==KeyCode.Return && e.ctrlKey){e.StopImmediatePropagation();e.PreventDefault();Submit(false);}
            },TrickleDown.TrickleDown);
            footer=new VisualElement();box.Add(footer);
            root.RegisterCallback<DragUpdatedEvent>(_=>DragAndDrop.visualMode=DragAndDropVisualMode.Copy);
            root.RegisterCallback<DragPerformEvent>(_=>{
                DragAndDrop.AcceptDrag();foreach(var o in DragAndDrop.objectReferences)Context.Pick(o);
                foreach(var path in DragAndDrop.paths)if(Path.IsPathRooted(path)&&File.Exists(path)&&Regex.IsMatch(path,@"(?i)\.(png|jpg|jpeg)$"))Context.Attach(Path.GetFileName(path),path,path);
            });
            Refresh();
        }
        static void Markdown(VisualElement row,string text)
        {
            int i=0;
            foreach(var piece in text.Split(new[]{"```"},StringSplitOptions.None)){
                if((i++%2)==0){
                    var l=L(row,piece.Trim());
                    l.enableRichText=true;
                    l.text=Regex.Replace(Regex.Replace(l.text.Replace("<","＜"),@"\*\*(.+?)\*\*","<b>$1</b>"),"`([^`]+)`","<color=#BBB9FF>$1</color>");
                }else{
                    var code=piece.Substring(piece.IndexOf('\n')+1);
                    var pane=new VisualElement();row.Add(pane);Surface(pane,"#11131A",8);
                    B(pane,"复制代码",()=>EditorGUIUtility.systemCopyBuffer=code);
                    var l=L(pane,code,Ink,12); l.enableRichText=true;
                    l.text=Regex.Replace(code.Replace("<","＜"),@"\b(public|class|static|new|int|void|using|return|var|if|else|async|await|private)\b","<color=#C4A0FF>$1</color>");
                }
            }
        }
        void Refresh()
        {
            state.text=(Online?"●  ":"○  ")+Path.GetFileName(Root)+"    ·    "+(Bridge?"MCP 在线":"MCP 离线")+"    ·    "+Notice;
            state.style.color=C(Online&&Bridge?"#76DFCA":Dim);
            if(draft.value!=Text("draft"))draft.SetValueWithoutNotify(Text("draft"));
            messages.itemsSource=Get("messages").ToArray();
            messages.Rebuild();
            if(follow&&messages.itemsSource.Count>0)messages.schedule.Execute(()=>messages.ScrollToItem(-1));
            info.Clear();extras.Clear();footer.Clear();
            if(messages.itemsSource.Count==0){
                L(info,"从当前场景开始",Ink,17).style.unityFontStyleAndWeight=FontStyle.Bold;
                L(info,"拖入物体、脚本或截图，描述你希望实现的功能。",Dim,12);
                var hints=Row(info);
                B(hints,"分析场景",()=>{Context.Scene();draft.value="检查当前场景并给出改进建议";});
                B(hints,"排查报错",()=>{Context.Errors();draft.value="定位控制台报错并修复";});
            }
            var quick=Row(info);
            if(!follow)B(quick,"↓ 最新",()=>{follow=true;Mark();});
            if(Text("turnCursor")!="")B(quick,"更早记录",Older);
            if(Text("diff")!="")B(quick,"变更  "+Regex.Matches(Text("diff"),@"(?m)^\+\+\+ ").Count,()=>Show("diff"));
            if(!Busy&&Text("last")!="")B(quick,"重试",()=>{draft.value=Text("last");});
            if(!Bridge||!Online)B(quick,"重新连接",Reconnect);
            if(Get("asks").Count>0){
                var ask=Get("asks").First;
                var sv=new ScrollView();info.Add(sv);sv.style.maxHeight=130;
                L(sv,ask["method"]+"\n"+ask["params"],"#FFD494",12);
                var field=new TextField();if((string)ask["method"]=="tool/requestUserInput")info.Add(field);
                var actions=Row(info);B(actions,"拒绝",()=>Reply(false,""));B(actions,"确认本次",()=>Reply(true,field.value),Accent);
            }
            var q=Row(extras);
            B(q,"＋",()=>{var menu=new GenericMenu();
                menu.AddItem(new GUIContent("附加图片"),false,()=>{string p=EditorUtility.OpenFilePanelWithFilters("附加图片","",new[]{"图片","png,jpg,jpeg"});if(File.Exists(p))Context.Attach(Path.GetFileName(p),p,p);});
                menu.AddItem(new GUIContent("场景截图"),false,()=>Context.Shot(true));
                menu.AddItem(new GUIContent("粘贴剪贴板图片"),false,Paste);
                menu.AddItem(new GUIContent("游戏截图"),false,()=>Context.Shot(false));
                menu.AddItem(new GUIContent("仅代码新对话"),false,()=>Submit(true));menu.ShowAsContext();});
            B(q,"@",()=>Show("files"));B(q,"选中",()=>{foreach(var o in Selection.objects)Context.Pick(o);});
            B(q,"场景",Context.Scene);B(q,"截图",()=>Context.Shot(false));B(q,"报错",Context.Errors);
            var attachments=Row(extras);
            foreach(var t in Get("attach")) B(attachments,t["name"]+" ×",()=>{t.Remove();Mark();},"#474563").tooltip=(string)t["text"];
            var f=Row(footer);
            B(f,Text("model")==""?"默认模型":Text("model"),()=>Show("models"));
            B(f,Text("effort")==""?"推理":Text("effort"),()=>Show("effort"));
            B(f,Data.Value<bool>("plan")?"规划":Data.Value<bool>("readOnly")?"只读":"权限",()=>Show("settings"));
            if(Busy)B(f,"停止",Stop,"#A44662");else {var send=B(f,"发送 ↑",()=>Submit(false),Accent);send.tooltip="Ctrl + Enter";send.SetEnabled(Online);}
            if(drawer.name=="history")Show("history",true);
        }
        void Submit(bool code)
        {
            if(Busy||!Online||string.IsNullOrWhiteSpace(draft.value))return;
            follow=true;drawer.Clear();drawer.name="";
            string input=draft.value;var pics=new JArray();
            foreach(var a in Get("attach")){input+="\n\n["+a["name"]+"] "+a["text"];if(!string.IsNullOrEmpty((string)a["path"]))pics.Add(a["path"]);}
            if(code||Data.Value<bool>("plan")||Data.Value<bool>("readOnly"))CodeOnly(input);else Send(input,pics);
        }
        void Show(string tab,bool force=false)
        {
            if(tab==drawer.name&&!force)tab="";
            drawer.Clear();drawer.name=tab;if(tab=="")return;
            var list=new ScrollView();drawer.Add(list);Surface(list,Card,5);
            var head=Row(list);L(head,tab.ToUpperInvariant(),Tint,11).style.flexGrow=1;B(head,"×",()=>Show(""));
            if(tab=="files"||tab=="history"){
                var search=new TextField();list.Add(search);
                if(tab=="files"){
                    var hits=new VisualElement();list.Add(hits);
                    search.RegisterValueChangedCallback(e=>{hits.Clear();if(e.newValue.Length==0)return;
                        foreach(var guid in AssetDatabase.FindAssets(e.newValue,new[]{"Assets"}).Take(25)){
                            var path=AssetDatabase.GUIDToAssetPath(guid);
                            B(hits,Path.GetFileName(path),()=>{Context.Attach(Path.GetFileName(path),path);Show("");}).tooltip=path;
                        }});
                }else{
                    search.SetValueWithoutNotify(Text("query"));B(list,"搜索",()=>Threads(search.value));
                    foreach(var t in Get("history")){
                        string id=(string)t["id"],title=(string)t["name"]??(string)t["preview"]??id;
                        var row=Row(list,false);
                        B(row,title.Substring(0,Math.Min(title.Length,24)),()=>{Show("");Resume(t);},Base).style.flexGrow=1;
                        B(row,"改名",()=>{if(!string.IsNullOrWhiteSpace(search.value))Rename(id,search.value);}).tooltip="在上方输入新标题";
                        B(row,"归档",()=>{if(EditorUtility.DisplayDialog("归档",title,"归档","返回"))Archive(id);});
                    }
                    if(Text("cursor")!="")B(list,"更多",()=>Threads(Text("query"),Text("cursor")));
                }
            }
            if(tab=="settings"){
                L(list,Root,Dim,11);
                B(list,"遵循 Codex 项目权限",()=>Mode(false,false));
                B(list,"仅代码 · 只读新对话",()=>Mode(true,false));
                B(list,"仅代码 · 规划新对话",()=>Mode(true,true));
                B(list,"重新启动会话进程",()=>{Show("");Reconnect();});
            }
            if(tab=="models"||tab=="effort"){
                B(list,"自动",()=>{Data[tab=="models"?"model":"effort"]="";Show("");Mark();});
                foreach(var m in Get("models")){
                    string name=(string)m["id"];
                    if(tab=="models")B(list,name,()=>{Data["model"]=name;Data["effort"]="";Show("");Mark();});
                    else if(Text("model")==name || Text("model")==""&&m.Value<bool>("isDefault"))
                        foreach(var v in (JArray)m["supportedReasoningEfforts"]??new JArray()){
                            string level=(string)v["reasoningEffort"];B(list,level,()=>{Data["effort"]=level;Show("");Mark();});
                        }
                }
            }
            if(tab=="diff"){
                foreach(var line in Text("diff").Split('\n')){
                    if(line.StartsWith("+++ b/")){
                        var file=line.Substring(6);B(list,file,()=>AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(file)));
                    }
                    L(list,line,line.StartsWith("+")?"#7EE5BB":line.StartsWith("-")?"#FF96A8":Dim,11);
                }
            }
        }
        void Mode(bool read,bool plan){Data["readOnly"]=read;Data["plan"]=plan;Show("");Mark();}
    }
}
