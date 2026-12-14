using System;
using System.IO;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using MCPForUnity.Editor.Services;

namespace D1.Codex
{
    [InitializeOnLoad]
    internal static class Session
    {
        internal static readonly string Root=Directory.GetParent(Application.dataPath).FullName;
        internal static string Id => new DirectoryInfo(Root).Name+"@"+Hash(Application.dataPath);
        internal static string Hash(string path)
        {
            using(var hash=System.Security.Cryptography.SHA1.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path))).Replace("-","").ToLowerInvariant().Substring(0,16);
        }
        internal static bool Matches(string cwd) => !string.IsNullOrEmpty(cwd) &&
            string.Equals(Path.GetFullPath(cwd).TrimEnd('\\','/'),Root,StringComparison.OrdinalIgnoreCase);
        static string Key="D1.Session";
        internal static JObject Data = JObject.Parse(SessionState.GetString(Key,"{}"));
        static ConcurrentQueue<string> incoming=new ConcurrentQueue<string>();
        static BlockingCollection<string> outgoing=new BlockingCollection<string>();
        static NamedPipeClientStream pipe;
        static string token;
        static bool closing, connecting;
        static double next;
        internal static bool Online, Bridge;
        internal static string Notice="正在连接 Codex…";
        internal static event Action Changed;
        internal static JArray Get(string name)
        {
            if(!(Data[name] is JArray a))Data[name]=a=new JArray();
            return a;
        }
        internal static string Text(string name)=>(string)Data[name]??"";
        internal static bool Busy=>Data.Value<bool>("busy");
        internal static string ThreadId=>Text("thread");
        internal static void Status(string s){Notice=s;Changed?.Invoke();}
        static Session()
        {
            if(Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess() || Application.platform!=RuntimePlatform.WindowsEditor)return;
            // MCP 10.3's startup sweep also edits unrelated clients. This host has its own process-scoped config.
            SessionState.SetBool("MCPForUnity.StartupConfigRewrite.Ran",true);
            EditorApplication.update+=Boot;
            AssemblyReloadEvents.beforeAssemblyReload+=()=>Disconnect(false);
            EditorApplication.quitting+=()=>Disconnect(true);
        }
        static void Boot()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup<2)return;
            EditorApplication.update-=Boot;
            EditorApplication.update+=Tick;
            Start();
            if(!SessionState.GetBool("D1.Opened",false)){
                SessionState.SetBool("D1.Opened",true); Panel.Open();
            }
        }
        static void Disconnect(bool quit)
        {
            closing=true;
            SessionState.SetString(Key,Data.ToString(Formatting.None));
            outgoing.CompleteAdding();
            pipe?.Dispose();
        }
        static void Start()
        {
            token=Text("token");
            if(token==""){
                token=Guid.NewGuid().ToString("N"); Data["token"]=token;
                var pkg=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Session).Assembly);
                var path=Path.Combine(pkg.resolvedPath,"Tools~","D1CodexHost.exe");
                try {
                    var p=Process.Start(new ProcessStartInfo(path,Process.GetCurrentProcess().Id+" "+token){UseShellExecute=false,WorkingDirectory=Root,CreateNoWindow=true});
                    Data["pid"]=p.Id;
                }catch(Exception e){Status(e.Message);return;}
            }
            var queue=outgoing;
            var inbox=incoming;
            var stream=pipe=new NamedPipeClientStream(".","D1-"+token,PipeDirection.InOut,PipeOptions.Asynchronous);
            new Thread(()=>{
                try{
                    stream.Connect(12000);
                    var writer=new StreamWriter(stream,new UTF8Encoding(false)){AutoFlush=true};
                    var reader=new StreamReader(stream,Encoding.UTF8);
                    new Thread(()=>{
                        try {foreach(var msg in queue.GetConsumingEnumerable())writer.WriteLine(msg);}
                        catch(Exception){stream.Dispose();}
                    }){IsBackground=true}.Start();
                    inbox.Enqueue("READY");
                    string line;
                    while((line=reader.ReadLine())!=null)inbox.Enqueue(line);
                }catch(Exception e){inbox.Enqueue("FAIL "+e.Message);}
                finally {inbox.Enqueue("END");}
            }){IsBackground=true}.Start();
        }
        internal static void Reconnect()
        {
            if(Busy && Online){Status("请先停止当前任务");return;}
            if (Online)outgoing.Add("STOP");
            outgoing.CompleteAdding();
            var old=pipe;
            EditorApplication.delayCall+=()=>old?.Dispose();
            incoming=new ConcurrentQueue<string>();outgoing=new BlockingCollection<string>();
            Data=new JObject {["model"]=Text("model"),["effort"]=Text("effort"),["draft"]=Text("draft")};
            Online=Bridge=false;next=0;Status("重新连接…");Start();
        }
        static async void ConnectBridge()
        {
            connecting=true;
            try{
                string url=EditorPrefs.GetString("MCPForUnity.HttpUrl","http://127.0.0.1:8080").TrimEnd('/');
                if(!EditorPrefs.GetBool("MCPForUnity.UseHttpTransport",true) || EditorPrefs.GetString("MCPForUnity.HttpTransportScope","local")!="local" ||
                    (url!="http://127.0.0.1:8080" && url!="http://localhost:8080" && url!="")){
                    Status("请将 MCP 设置为本地 HTTP 127.0.0.1:8080");return;
                }
                var service=MCPServiceLocator.Bridge;
                bool up=service.IsRunning || (MCPServiceLocator.Server.IsLocalHttpServerReachable() && await service.StartAsync());
                bool connected=up && (await service.VerifyAsync()).Success;
                if(connected!=Bridge){
                    Bridge=connected; Data["bound"]=false;
                    if(Bridge && Online){Rpc("config/mcpServer/reload",new {},"reload");}
                    Changed?.Invoke();
                }
            }catch(Exception){Bridge=false;Data["bound"]=false;}
            finally{connecting=false;}
        }
        static void Tick()
        {
            if(closing)return;
            if(!connecting && EditorApplication.timeSinceStartup>next && !EditorApplication.isCompiling && !EditorApplication.isUpdating){
                next=EditorApplication.timeSinceStartup+(Bridge?30:6);ConnectBridge();
            }
            long last=0;
            for(int i=0;i<150 && incoming.TryDequeue(out var s);i++){
                if(s=="READY"){
                    if(Data.Value<bool>("init")){Online=true;Status("已恢复连接");}
                    else Rpc("initialize",new{clientInfo=new{name="d1_unity",title="D1 Codex",version="1.0.0"},capabilities=new{experimentalApi=true}},"init");
                }else if(s=="END"||s.StartsWith("FAIL ")){
                    Online=false; Data["busy"]=false;
                    string path="Library/D1/host-error.txt";
                    Status("连接中断 · 请重连 "+(File.Exists(path)?File.ReadAllText(path):s));
                }else{
                    int sep=s.IndexOf('\t');if(sep<0)continue;
                    last=long.Parse(s.Substring(0,sep));
                    if(last<=Data.Value<long>("seq"))continue;
                    try { Handle(JObject.Parse(s.Substring(sep+1))); }
                    catch(Exception e){Status("协议错误 "+e.Message);}
                    Data["seq"]=last;
                }
            }
            if(last>0){outgoing.Add("ACK "+last);Changed?.Invoke();}
        }
        static void Write(object value)=>outgoing.Add(JsonConvert.SerializeObject(value,Formatting.None));
        internal static void Paste(){if(Online)outgoing.Add("PASTE_IMAGE");}
        static void Rpc(string method,object args,string key)=>Write(new{id=key+"."+Guid.NewGuid().ToString("N"),method,@params=args});
        internal static void Threads(string query="",string cursor=null)
        {
            if(cursor==null)Data["history"]=new JArray();
            Data["query"]=query;
            Rpc("thread/list",new{cwd=Root,limit=30,cursor,searchTerm=query,sortKey="updated_at",sourceKinds=new[]{"cli","vscode","appServer"}},"list");
        }
        internal static void Rename(string id,string title)=>Rpc("thread/name/set",new{threadId=id,name=title},"refresh");
        internal static void Archive(string id)=>Rpc("thread/archive",new{threadId=id},"refresh");
        internal static void Reset()
        {
            if(Busy)return;
            Data["thread"]="";Data["messages"]=new JArray();Data["diff"]="";Data["bound"]=false;Data["turn"]="";Data["turnCursor"]="";
            Changed?.Invoke();
        }
        internal static void Resume(JToken item)
        {
            if(!Matches((string)item["cwd"])||Busy)return;
            Reset();Data["busy"]=true;
            Rpc("thread/resume",new{threadId=(string)item["id"],cwd=Root,excludeTurns=true},"resume");
        }
        internal static void Older()=>Rpc("thread/turns/list",new{threadId=ThreadId,limit=15,cursor=Text("turnCursor")==""?null:Text("turnCursor"),itemsView="full",sortDirection="desc"},"turns:"+ThreadId);
        internal static void Send(string prompt,JArray pictures)
        {
            if(!Online||Busy||string.IsNullOrWhiteSpace(prompt))return;
            Data["busy"]=true;Data["last"]=prompt; Data["pics"]=pictures;
            Data["pending"]=true;Data["diff"]="";
            if(Data.Value<bool>("code")) {Data["thread"]="";Data["code"]=false;}
            if(ThreadId=="") Rpc("thread/start",new{cwd=Root},"new"); else Bind();
            Status("正在准备任务…");
        }
        static void Bind()
        {
            if(ThreadId=="")return;
            if(!Bridge){
                if(Data.Value<bool>("pending")) Abort("MCP 未连接。可用「仅代码」模式，或等待重连");
                return;
            }
            Rpc("mcpServer/tool/call",new{threadId=ThreadId,server="unityMCP",tool="set_active_instance",arguments=new{instance=Id}},"bind:"+ThreadId);
        }
        internal static void CodeOnly(string prompt)
        {
            if(!Online||Busy||string.IsNullOrWhiteSpace(prompt))return;
            Reset();Data["busy"]=true;Data["pending"]=true;Data["pics"]=new JArray();Data["last"]=prompt;
            Rpc("thread/start",new{cwd=Root,config=new {mcp_servers=new {unityMCP=new {enabled=false}}}},"code");
        }
        static void Turn()
        {
            Data["pending"]=false;
            var input=new JArray(new JObject{["type"]="text",["text"]=Text("last")});
            foreach(var path in Get("pics"))input.Add(new JObject{["type"]="localImage",["path"]=path.ToString()});
            var p=new JObject{["threadId"]=ThreadId,["cwd"]=Root,["input"]=input};
            if(Text("model")!="")p["model"]=Text("model");
            if(Text("effort")!="")p["effort"]=Text("effort");
            if(Data.Value<bool>("readOnly"))p["sandboxPolicy"]=new JObject{["type"]="readOnly",["networkAccess"]=false};
            if(Data.Value<bool>("plan"))((JObject)input[0])["text"]="请只分析和制定计划，禁止改动文件和编辑器。\n"+Text("last");
            Add("user",Text("last"));Data["draft"]=""; Data["attach"]=new JArray();
            Rpc("turn/start",p,"send");Status("正在处理…");
        }
        internal static void Stop()
        {
            if(Text("turn")!="")Rpc("turn/interrupt",new{threadId=ThreadId,turnId=Text("turn")},"stop");
            else if(Data.Value<bool>("pending"))Abort("已取消");
        }
        static void Abort(string info){Data["busy"]=false;Data["turn"]="";Data["pending"]=false;Status(info);}
        static void Add(string role,string text,string id=null,JArray list=null)
        {
            var a=list??Get("messages");
            if(id!=null)foreach(JObject old in a)if((string)old["id"]==id){old["text"]=text;return;}
            a.Add(new JObject{["role"]=role,["text"]=text,["id"]=id});
        }
        static void Handle(JObject msg)
        {
            string method=(string)msg["method"];
            JToken p=msg["params"]??new JObject();
            if(method==null){
                string k=((string)msg["id"]??"").Split('.')[0];
                var r=msg["result"];
                if(k.Contains(":") && k.Substring(k.IndexOf(':')+1)!=ThreadId)return;
                if(msg["error"]!=null){
                    var e=(string)msg["error"]["message"];
                    if(k=="new"||k=="resume"||k=="code"||k=="send"||k.StartsWith("bind:")&&Data.Value<bool>("pending"))Abort(e);
                    else Status(e);
                    return;
                }
                if(k=="init"){
                    Write(new{method="initialized"});Data["init"]=true; Online=true;
                    Rpc("account/read",new {},"account");Rpc("model/list",new{},"models"); Threads();
                }
                if(k=="account")Status(r["account"] is JObject?"已登录 · "+r["account"]["type"]:"请先在终端执行 codex login");
                if(k=="models")Data["models"]=r["data"];
                if(k=="refresh")Threads();
                if(k=="list"){
                    foreach(var t in r["data"])if(Matches((string)t["cwd"]))Get("history").Add(t);
                    Data["cursor"]=r["nextCursor"];
                }
                if(k=="new"||k=="resume"||k=="code"){
                    if(!Matches((string)r["thread"]["cwd"])){Abort("会话目录不匹配");return;}
                    Data["thread"]=r["thread"]["id"];Data["code"]=k=="code";
                    if(k=="resume"){Older();Abort("已打开历史");}
                    else if(Data.Value<bool>("pending")){if(k=="code")Turn();else Bind();}
                }
                if(k.StartsWith("turns:")){
                    var a=new JArray();
                    foreach(var t in ((JArray)r["data"]).ReverseItems()){
                        foreach(var i in t["items"]){
                            if((string)i["type"]=="userMessage")foreach(var c in i["content"])if(c["text"]!=null)Add("user",(string)c["text"],null,a);
                            if((string)i["type"]=="agentMessage")Add("assistant",(string)i["text"],null,a);
                        }
                    }
                    foreach(var m in Get("messages"))a.Add(m);
                    Data["messages"]=a;Data["turnCursor"]=r["nextCursor"];
                }
                if(k=="send" && Busy)Data["turn"]=r["turn"]["id"];
                if(k.StartsWith("bind:")){
                    bool ok=r.Value<bool>("isError")==false && r["structuredContent"]?["success"]?.Value<bool>()==true &&
                        (string)r["structuredContent"]?["data"]?["instance"]==Id;
                    Data["bound"]=ok;
                    if(Data.Value<bool>("pending")){if(ok)Turn();else Abort("无法绑定当前 Unity 实例，请重连");}
                }
                return;
            }
            if(method=="d1/status"){Status((string)msg["message"]);return;}
            if(method=="d1/image"){Context.Attach("剪贴板","图片",(string)msg["path"]);return;}
            if(msg["id"]!=null){
                if(method.EndsWith("/requestApproval")||method=="tool/requestUserInput"||method=="mcpServer/elicitation/request") Get("asks").Add(msg);
                else Write(new{id=msg["id"],error=new{code=-32601,message="Unsupported client request"}});
                return;
            }
            if((string)p["threadId"]!=ThreadId||ThreadId=="")return;
            switch(method){
                case "turn/started": Data["turn"]=p["turn"]["id"]; Data["busy"]=true; break;
                case "turn/completed":
                    Data["asks"]=new JArray();
                    Abort((string)(p["turn"]["error"] as JObject)?["message"]??"任务结束 · "+p["turn"]["status"]);Threads();break;
                case "turn/diff/updated":Data["diff"]=p["diff"];break;
                case "item/agentMessage/delta":
                    var a=Get("messages");string id=(string)p["itemId"];
                    if((string)a.Last?["id"]==id)a.Last["text"]=(string)a.Last["text"]+(string)p["delta"];
                    else Add("assistant",(string)p["delta"],id);
                    break;
                case "item/started":case "item/completed":
                    var it=p["item"]; string type=(string)it["type"];
                    if(type=="agentMessage"&&method=="item/completed")Add("assistant",(string)it["text"],(string)it["id"]);
                    if(type=="commandExecution"||type=="fileChange"||type=="mcpToolCall"){
                        string summary=(string)(it["tool"]??it["command"])??"文件变更";
                        Add("tool",summary+" · "+it["status"]+"\n"+it.ToString(Formatting.Indented),(string)it["id"]);
                    }break;
                case "error": Status((string)p["error"]?["message"]);break;
            }
        }
        internal static void Reply(bool ok,string value)
        {
            var req=Get("asks").First;string method=(string)req["method"];var p=req["params"];
            object result=new{decision=ok?"accept":"decline"};
            if(method=="item/permissions/requestApproval")result=new{permissions=ok?p["permissions"]:new JObject(),scope="turn"};
            if(method=="mcpServer/elicitation/request")result=new{action=ok?"accept":"decline",content=new JObject()};
            if(method=="tool/requestUserInput"){
                var a=new JObject();foreach(var q in p["questions"])a[(string)q["id"]]=new JObject{["answers"]=new JArray(value)};
                result=new{answers=a};
            }
            Write(new{id=req["id"],result});req.Remove();Changed?.Invoke();
        }
        static IEnumerable<JToken> ReverseItems(this JArray a){for(int i=a.Count-1;i>=0;i--)yield return a[i];}
    }
}
