using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Private stdio proxy, scoped to one editor process. Retain events until Unity acknowledges them.
static class Host
{
    static readonly UTF8Encoding Utf = new UTF8Encoding(false);
    static readonly object Gate = new object();
    static readonly Queue<KeyValuePair<long,string>> Queue = new Queue<KeyValuePair<long,string>>();
    static long seq;
    static Process codex;
    static string root;
    static void Enqueue(string line)
    {
        if (line == null) return;
        lock (Gate) { Queue.Enqueue(new KeyValuePair<long,string>(++seq, line)); Monitor.PulseAll(Gate); }
    }
    static void Status(string label) => Enqueue(new JavaScriptSerializer().Serialize(new { method = "d1/status", message = label }));
    static void PasteImage()
    {
        try {
            using(var image=System.Windows.Forms.Clipboard.GetImage()){
                if(image==null){Status("剪贴板没有图片");return;}
                var dir=Directory.CreateDirectory(Path.Combine(root,"Library","D1"));
                string path=Path.Combine(dir.FullName,Guid.NewGuid().ToString("N")+".png");
                image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
                Enqueue(new JavaScriptSerializer().Serialize(new {method="d1/image",path}));
            }
        }catch(Exception e){Status(e.Message);}
    }
    static string Find(string exe)
    {
        string app = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dirs = new List<string> {
            Path.Combine(app,@"npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin"),
            Path.Combine(local, @"Programs\uv"), Path.Combine(home,@".local\bin")
        };
        dirs.AddRange(Environment.GetEnvironmentVariable("PATH").Split(';'));
        var vs = Path.Combine(home,@".vscode\extensions");
        if (Directory.Exists(vs)) dirs.AddRange(Directory.GetDirectories(vs,"openai.chatgpt-*").OrderByDescending(x=>x).Select(x=>Path.Combine(x,@"bin\windows-x86_64")));
        foreach (string d in dirs)
        {
            string dir = d.Trim('"',' ');
            if (!Path.IsPathRooted(dir)) continue;
            var path = Path.Combine(dir,exe);
            if (File.Exists(path) && !path.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase)) return path;
        }
        throw new FileNotFoundException("找不到 "+exe+"，请安装后重新连接");
    }
    static Process Launch(string exe,string args, bool rpc)
    {
        var info = new ProcessStartInfo(Find(exe), args) {
            UseShellExecute=false, CreateNoWindow=true, WorkingDirectory=root,
            RedirectStandardInput=rpc, RedirectStandardError=true, RedirectStandardOutput=true,
            StandardOutputEncoding=Utf, StandardErrorEncoding=Utf
        };
        var p = new Process{StartInfo=info};
        if (rpc) p.OutputDataReceived += (s,e)=>Enqueue(e.Data);
        p.ErrorDataReceived += (s,e)=>{};
        p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
        return p;
    }
    static bool Healthy()
    {
        try {
            var r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:8080/health");
            r.Proxy=null; r.Timeout=800; r.AllowAutoRedirect=false;
            using(var response=r.GetResponse())
            using(var sr=new StreamReader(response.GetResponseStream()))
                return sr.ReadToEnd().Contains("status");
        } catch {return false;}
    }
    static void Mcp()
    {
        try {
            using(var gate=new Mutex(false,@"Local\D1.Mcp.8080")) {
                try { if(!gate.WaitOne(45000)) return; } catch(AbandonedMutexException) {}
                try {
                    if (Healthy()) return;
                    var p=Launch("uvx.exe","--from mcpforunityserver==10.3.0 mcp-for-unity --transport http --http-url http://127.0.0.1:8080 --project-scoped-tools",false);
                    for(int i=0;i<80 && !p.HasExited;i++) { Thread.Sleep(500); if(Healthy())return; }
                    Status("MCP 未就绪，请检查 uvx、网络或端口 8080");
                } finally { gate.ReleaseMutex(); }
            }
        } catch(Exception e) {Status(e.Message);}
    }
    static void Serve(string name)
    {
        var acl=new PipeSecurity();
        acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
        while(true) {
            using(var pipe=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,65536,65536,acl)) {
                pipe.WaitForConnection();
                try {
                    var input = new StreamReader(pipe,Utf);
                    var writer = new StreamWriter(pipe,Utf){AutoFlush=true};
                    var alive = true;
                    var sender=new Thread(()=>{
                        try {
                            long sent=0;
                            while(pipe.IsConnected) {
                                KeyValuePair<long,string>[] batch;
                                lock(Gate) {
                                    if(!alive) break;
                                    if(Queue.Count==0 || sent==seq) { Monitor.Wait(Gate,300); continue; }
                                    batch=Queue.Where(k=>k.Key>sent).ToArray();
                                }
                                foreach(var pair in batch) { writer.WriteLine(pair.Key+"\t"+pair.Value); sent=pair.Key; }
                            }
                        } catch(Exception) {pipe.Dispose();}
                    }){IsBackground=true};
                    sender.Start();
                    try {
                        string line;
                        while((line=input.ReadLine())!=null) {
                            if(line.StartsWith("ACK ") && long.TryParse(line.Substring(4),out long n)){
                                lock(Gate) while(Queue.Count>0 && Queue.Peek().Key<=n)Queue.Dequeue();
                            } else if(line=="MCP") ThreadPool.QueueUserWorkItem(_=>Mcp());
                            else if(line=="PASTE_IMAGE")PasteImage();
                            else if(line=="STOP") return;
                            else if(line.StartsWith("{")) {
                                var bytes=Utf.GetBytes(line+"\n");
                                codex.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
                                codex.StandardInput.BaseStream.Flush();
                            }
                        }
                    } finally {lock(Gate){alive=false;Monitor.PulseAll(Gate);}}
                }catch(IOException){} catch(ObjectDisposedException){}
            }
        }
    }
    [STAThread] static int Main(string[] args)
    {
        if(args.Length!=2 || !int.TryParse(args[0],out int parent) || !Guid.TryParseExact(args[1],"N",out _))return 2;
        root=Directory.GetCurrentDirectory();
        if(!File.Exists(Path.Combine(root,@"ProjectSettings\ProjectVersion.txt")))return 3;
        try {
            var editor=Process.GetProcessById(parent);
            ThreadPool.QueueUserWorkItem(_=>Mcp());
            codex=Launch("codex.exe","app-server --stdio -c mcp_servers.unityMCP.url=\\\"http://127.0.0.1:8080/mcp\\\"",true);
            new Thread(()=>{while(!editor.HasExited && !codex.HasExited)Thread.Sleep(750);Close(); Environment.Exit(0);}){IsBackground=true}.Start();
            Serve("D1-"+args[1]); Close(); return 0;
        } catch(Exception e) {
            Directory.CreateDirectory("Library/D1");
            File.WriteAllText("Library/D1/host-error.txt",e.Message); return 1;
        }
    }
    static void Close()
    {
        try {codex.StandardInput.Close();if(!codex.WaitForExit(3000))codex.Kill();}catch{}
    }
}
