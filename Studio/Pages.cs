using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Studio
{
    partial class App
    {
        static StackPanel Form(string label,UIElement field)=>Col(T(label,13,Muted),Gap(6),field,Gap(12));
        static CheckBox Option(string name,bool value)=>new CheckBox{Content=name,IsChecked=value,Foreground=Brush(Light),Margin=new Thickness(0,8,26,8),FontSize=14};
        void Wizard(){
            var name=Field("MyGame");var path=Field(lib.Parent);var package=Field(lib.Prefix+".mygame");var company=Field(lib.Company);
            name.TextChanged+=(s,e)=>package.Text=lib.Prefix+"."+Regex.Replace(name.Text.ToLowerInvariant(),"[^a-z0-9]","");
            int orientation=0;
            var options=Row();
            foreach(var choice in new[]{"自动旋转","竖屏","横屏"}){
                int index=options.Children.Count;
                var toggle=new RadioButton{Content=choice,Foreground=Brush(Light),IsChecked=index==0,Margin=new Thickness(0,6,24,6)};
                toggle.Checked+=(s,e)=>orientation=index;
                options.Children.Add(toggle);
            }
            var demo=Option("包含可玩示例",true);var launch=Option("创建后打开",true);
            var progress=T("创建完成后，在编辑器右侧使用 D1 Codex。",13,Muted);
            var bar=new ProgressBar{Height=4,Margin=new Thickness(0,14,0,8),Maximum=5,Foreground=Brush(Accent),Background=Brush("#363950"),BorderThickness=new Thickness(0)};
            var form=Col(T("01   已选 "+kind+"     /     02   配置工程     /     03   确认创建",15,"#B7ACFF",true),Gap(18),
                Form("项目名称",name),Form("项目存放目录",Line(path,B("浏览",()=>path.Text=Browse()??path.Text))),
                Form("公司名称",company),Form("应用标识符",package),Form("屏幕方向",options),Row(demo,launch),bar,progress,Gap(16));
            var create=B("创建 "+kind+" 工程",()=>{},Accent);
            create.Click+=async(s,e)=>{
                var dir=path.Text;var n=name.Text.Trim();var co=company.Text;var id=package.Text;
                bool d=demo.IsChecked==true;int ori=new[]{4,0,2}[orientation];var k=kind;
                if(MessageBox.Show("将创建 "+k+" 工程\n"+Path.Combine(dir,n)+"\n"+id,"确认新建",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
                form.IsEnabled=false;nav.IsEnabled=false;bar.Value=0;
                try{
                    string target=await Task.Run(()=>Library.Create(dir,n,co,id,k,d,ori,msg=>Dispatcher.Invoke(()=>{bar.Value++;progress.Text=msg;})));
                    var p=lib.Add(target);lib.Save();ShowPage("项目库");if(launch.IsChecked==true)Launch(p);
                }catch(Exception ex){Error(ex);}finally{form.IsEnabled=nav.IsEnabled=true;}
            };
            form.Children.Add(create);
            var guide=Col(Art(kind,"",170),Gap(15),T("Orbit   /   "+kind,20,Light,true),Gap(8),T("内置渲染管线   ·   移动端\n\n保留示例会添加收集玩法、跟随镜头和触控操作。取消勾选则从空白场景开始。",14,Muted));
            guide.Width=290;guide.Margin=new Thickness(24,0,0,0);
            body.Children.Add(Line(Box(form,Card,24),guide));
        }
        void Settings(){
            var editor=Field(lib.Editor);var parent=Field(lib.Parent);var co=Field(lib.Company);var prefix=Field(lib.Prefix);
            body.Children.Add(Box(Col(Form("团结编辑器",Line(editor,B("选择",()=>{
                var dialog=new Microsoft.Win32.OpenFileDialog{Filter="团结引擎|Tuanjie.exe"};if(dialog.ShowDialog()==true)editor.Text=dialog.FileName;
            }))),Form("默认项目目录",Line(parent,B("选择",()=>parent.Text=Browse()??parent.Text))),
            Form("默认公司",co),Form("应用标识符前缀",prefix),Gap(12),B("保存设置",()=>{
                if(!File.Exists(editor.Text)||!Path.GetFileName(editor.Text).Equals("Tuanjie.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("请选择 Tuanjie.exe");
                lib.Editor=editor.Text;lib.Company=co.Text;lib.Parent=parent.Text;lib.Prefix=prefix.Text;lib.Save();ShowPage("项目库");
            },Accent)),Card,25));
        }
        void Docs(){
            var root=Path.Combine(Library.Home,"Docs");
            var content=new StackPanel();
            void Read(string path){
                content.Children.Clear();
                foreach(var l in File.ReadAllLines(path)){
                    if(l.StartsWith("#")){content.Children.Add(Gap(12));content.Children.Add(T(l.TrimStart('#',' '),l.StartsWith("##")?17:22,"#B6AFFF",true));}
                    else {content.Children.Add(Gap(6));content.Children.Add(T(l.Replace("**","").Replace("`",""),14,"#CBD0E1"));}
                }
                content.Children.Add(Gap(18));content.Children.Add(B("复制本页",()=>Clipboard.SetText(File.ReadAllText(path))));
            }
            var menu=new WrapPanel();var search=Field("");
            var files=Directory.GetFiles(root,"*.md").Concat(new[]{Path.Combine(Library.Home,"AGENTS.md")}).ToArray();
            void Index(){menu.Children.Clear();foreach(string path in files.Where(x=>File.ReadAllText(x).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0)){
                var btn=B(Path.GetFileNameWithoutExtension(path),()=>Read(path));btn.Margin=new Thickness(0,4,8,4);menu.Children.Add(btn);}}
            search.TextChanged+=(s,e)=>Index();Index();Read(files[0]);
            body.Children.Add(Col(Form("搜索文档",search),menu,Gap(14),Box(content,Card,24)));
        }
        void Packages(){
            var root=Path.Combine(Library.Home,"Packages");
            string manifest=Path.Combine(root,"manifest.json");
            var inventory=new JavaScriptSerializer().Deserialize<Dictionary<string,Dictionary<string,string>>>(File.ReadAllText(manifest))["dependencies"];
            body.Children.Add(Line(T("母工程依赖    /    清单与本地缓存",14,Muted),B("恢复锁定版本",()=>{
                if(File.Exists(Path.Combine(Library.Home,"Temp/TuanjieLockfile")))throw new IOException("请先关闭母工程");
                string snapshot=Path.Combine(Library.Home,"Docs","Pinned.json");
                string baseline=File.ReadAllText(snapshot);var delta=new JavaScriptSerializer().Deserialize<Dictionary<string,Dictionary<string,string>>>(baseline)["dependencies"]
                    .Where(k=>!inventory.ContainsKey(k.Key)||inventory[k.Key]!=k.Value).ToList();
                if(delta.Count==0){MessageBox.Show("清单与模板一致。打开工程可重新解析未缓存的依赖。");return;}
                if(MessageBox.Show(string.Join("\n",delta.Select(k=>k.Key+" → "+k.Value)),"确认恢复这些插件版本",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
                foreach(var k in delta)inventory[k.Key]=k.Value;
                string json="{\n  \"dependencies\": {\n    "+string.Join(",\n    ",inventory.Select(x=>new JavaScriptSerializer().Serialize(x.Key)+": "+new JavaScriptSerializer().Serialize(x.Value)))+"\n  }\n}\n";
                File.WriteAllText(manifest,json);ShowPage(current);
            }),18));
            var grid=new UniformGrid{Columns=2};
            foreach(var entry in inventory.Where(p=>!p.Key.Contains(".modules.")).OrderBy(p=>p.Key)){
                string id=entry.Key;
                string version=entry.Value.Split('#').Last();if(version.Length>16)version=version.Substring(0,10);
                string cache=Path.Combine(Library.Home,"Library/PackageCache");
                string item=Directory.Exists(cache)?Directory.GetDirectories(cache,id+"@*").FirstOrDefault():null;
                string actual=item==null?null:Regex.Match(File.ReadAllText(Path.Combine(item,"package.json")),"\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
                bool ok=actual!=null&&(entry.Value.Contains("#")||version==actual);
                var row=Box(Col(T(id,14,Light,true),Gap(8),T("锁定 "+version+"    ·    "+(actual==null?"待导入":"本机 "+actual),13,ok?Mint:"#F0BB6C")));
                row.Margin=new Thickness(0,0,12,12);grid.Children.Add(row);
            }
            body.Children.Add(grid);
        }
        async void Ai(){
            var p=lib.Items.Where(x=>x.Exists).OrderByDescending(x=>x.Used).First();
            var login=T("检查中…",13,Muted);var mcp=T("检查中…",13,Muted);
            var cells=new UniformGrid{Columns=3};
            void Tile(string number,string text,TextBlock detail){
                var tile=Box(Col(T(number,12,"#AEA6FF",true),Gap(23),T(text,19,Light,true),Gap(8),detail),Card,22);
                tile.Margin=new Thickness(0,0,14,18);cells.Children.Add(tile);
            }
            Tile("01    /    账号","Codex CLI",login);
            Tile("02    /    本地服务","Unity MCP",mcp);
            Tile("03    /    最近工程",p.Name,T(File.Exists(Path.Combine(p.Folder,"Packages/com.d1.codex/package.json"))?"D1 Codex 已安装":"未发现嵌入式包",13,Muted));
            body.Children.Add(cells);
            body.Children.Add(Box(Col(T("在编辑器中开始对话",21,Light,true),Gap(12),T("打开工程后，D1 Codex 会连接本机服务并定位当前 Unity 实例。面板可从 Window → D1 Codex 恢复。",14,"#CDD0E4"),Gap(22),
                Row(B("打开最近项目",()=>Launch(p),Accent),B("刷新状态",()=>ShowPage(current)),B("检查环境",()=>ShowPage("环境检测")))), "#272446",25));
            body.Children.Add(Gap(16));
            body.Children.Add(Box(Col(T("连接说明",16,Light,true),Gap(10),T("未登录时在终端运行 codex login。服务由编辑器插件启动，使用本机 127.0.0.1:8080。若端口被占用，请先检查运行中的程序。",14,Muted))));
            var result=await Task.Run(()=>{
                var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe");
                if(!File.Exists(exe))exe=(Environment.GetEnvironmentVariable("PATH")??"").Split(';').Where(Path.IsPathRooted).Select(d=>Path.Combine(d.Trim('"'),"codex.exe")).FirstOrDefault(File.Exists);
                string account="未找到 codex.exe",server="等待打开工程";
                try{
                    if(exe!=null){
                        using(var c=Process.Start(new ProcessStartInfo(exe,"login status"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true})){
                            account=c.WaitForExit(6000)?(c.ExitCode==0?"已登录":"请检查登录"):"登录检查超时";
                        }
                    }
                    var req=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:8080/health");req.Timeout=1500;req.Proxy=null;req.AllowAutoRedirect=false;
                    using(var res=req.GetResponse())using(var sr=new StreamReader(res.GetResponseStream()))
                        server=sr.ReadToEnd().Contains("MCP for Unity")?"服务在线":"端口被占用";
                }catch(Exception){}
                return new[]{account,server};
            });
            login.Text=result[0];mcp.Text=result[1];
            if(login.Text=="已登录")login.Foreground=Brush(Mint);
            if(mcp.Text=="服务在线")mcp.Foreground=Brush(Mint);
        }
        async void Diagnostics(){
            string page=current;
            var status=Col(T("正在检查…",15,Muted));
            body.Children.Add(Box(Col(T("Codex     →     本机 MCP    →     团结编辑器",20,Light,true),Gap(7),T("http://127.0.0.1:8080/mcp    ·    进入工程时自动连接，实例状态见编辑器面板",13,Muted)), "#262541",24));
            body.Children.Add(Gap(16));body.Children.Add(status);
            var tests=new List<string>();var lines=new List<string>();
            await Task.Run(()=>{
                foreach(var tool in new[]{"Git","Python","uvx","codex"}){
                    try{
                        using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"where.exe"),tool){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
                            lines.Add(tool);tests.Add(p.StandardOutput.ReadLine()??"未发现");}
                    }catch{tests.Add("未发现");}
                }
                lines.Add("Tuanjie");tests.Add(File.Exists(lib.Editor)?lib.Editor:"未发现");
                lines.Add("MCP Server");
                try{
                    var request=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:8080/health");request.Timeout=1600;request.Proxy=null;request.AllowAutoRedirect=false;
                    using(var res=request.GetResponse())using(var sr=new StreamReader(res.GetResponseStream())){
                        var s=sr.ReadToEnd();tests.Add(s.Contains("MCP for Unity")?"运行中":"端口被占用");
                    }
                }catch{tests.Add("等待启动");}
            });
            if(page!=current)return;
            status.Children.Clear();
            for(int i=0;i<lines.Count;i++){
                var ok=tests[i]!="未发现"&&tests[i]!="等待启动"&&tests[i]!="端口被占用";
                status.Children.Add(Box(Line(T(lines[i],15,Light,true),T("●    "+Elide(tests[i],78),13,ok?Mint:"#F6C274"))));
                status.Children.Add(Gap(8));
            }
            status.Children.Add(Row(B("重新检测",()=>ShowPage(current)),B("配置引擎",()=>ShowPage("设置")),B("复制报告",()=>Clipboard.SetText(string.Join("\n",lines.Zip(tests,(x,y)=>x+" "+y)))),B("打开母工程",()=>Launch(lib.Add(Library.Home)),Accent)));
        }
    }
}
