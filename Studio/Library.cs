using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Studio
{
    public class Project
    {
        public string Folder, Cover="", Kind="2D";
        public bool Favorite;
        public DateTime Used;
        [ScriptIgnore] public string Name=>Path.GetFileName(Folder);
        [ScriptIgnore] public bool Exists=>File.Exists(Path.Combine(Folder,"ProjectSettings/ProjectVersion.txt"));
    }
    public class Library
    {
        public string Editor=@"D:\unity\Editor\Tuanjie.exe",Parent=Directory.GetParent(Home).FullName,Company="D1 Studio",Prefix="com.d1studio";
        public List<Project> Items=new List<Project>();
        public static readonly string Home=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        static string Prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"D1Studio","projects.json");
        static JavaScriptSerializer Json=new JavaScriptSerializer();
        public static Library Load()
        {
            var lib=File.Exists(Prefs)?Json.Deserialize<Library>(File.ReadAllText(Prefs)):new Library();
            if(!lib.Items.Any(x=>x.Folder.Equals(Home,StringComparison.OrdinalIgnoreCase)))lib.Add(Home);
            return lib;
        }
        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Prefs));
            File.WriteAllText(Prefs+".new",Json.Serialize(this));
            if(File.Exists(Prefs))File.Replace(Prefs+".new",Prefs,Prefs+".bak");else File.Move(Prefs+".new",Prefs);
        }
        public Project Add(string path)
        {
            var p=Items.FirstOrDefault(i=>string.Equals(i.Folder,path,StringComparison.OrdinalIgnoreCase));
            if(p==null){
                p=new Project{Folder=path};
                if(!p.Exists)throw new IOException("未找到项目版本文件，请选择工程根目录");
                string editor=Path.Combine(path,"ProjectSettings/EditorSettings.asset");
                if(File.Exists(editor)&&File.ReadAllText(editor).Contains("m_DefaultBehaviorMode: 0"))p.Kind="3D";
                Items.Add(p);
            }
            p.Used=DateTime.Now;return p;
        }
        public static void Copy(string src,string dest,bool demo)
        {
            if((File.GetAttributes(src)&FileAttributes.ReparsePoint)!=0)throw new IOException("请移除模板中的目录链接");
            Directory.CreateDirectory(dest);
            foreach(var path in Directory.EnumerateFileSystemEntries(src)){
                string file=Path.GetFileName(path);
                if(!demo&&(file=="_Examples"||file=="_Examples.meta"))continue;
                var target=Path.Combine(dest,file);
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException(path);
                if(Directory.Exists(path))Copy(path,target,demo);
                else File.Copy(path,target);
            }
        }
        public static void Replace(string file,string key,string value)
        {
            var data=File.ReadAllText(file);
            var reg=new Regex(@"(?m)^([ ]*"+key+@":)[^\r\n]*");
            if(!reg.IsMatch(data))throw new IOException("模板配置缺失 "+key);
            File.WriteAllText(file,reg.Replace(data,m=>m.Groups[1].Value+" "+value));
        }
        public static string Create(string parent,string name,string company,string package,string kind,bool demo,int orientation,Action<string> report)
        {
            if(!Regex.IsMatch(name,@"^[\p{L}\p{N}][\p{L}\p{N} ._-]{0,63}$")||name.EndsWith(".")||
                Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))throw new Exception("请输入有效项目名");
            if(!Regex.IsMatch(package,@"^[a-zA-Z][a-zA-Z0-9]*(\.[a-zA-Z][a-zA-Z0-9]*){2,}$"))throw new Exception("应用标识示例  com.d1studio.runner");
            if(!Regex.IsMatch(company,@"^[\p{L}\p{N} _.-]+$")||string.IsNullOrWhiteSpace(company))throw new Exception("请输入公司名");
            if(kind!="2D"&&kind!="3D")throw new ArgumentException("kind");
            if(!Path.IsPathRooted(parent))throw new Exception("请选择绝对路径");
            string target=Path.GetFullPath(Path.Combine(parent,name));
            if(target.StartsWith(Home+"\\",StringComparison.OrdinalIgnoreCase)||Directory.Exists(target)||File.Exists(target))throw new IOException("请在母工程外选择不存在的目录");
            var stage=target+".creating-"+Guid.NewGuid().ToString("N").Substring(0,8);
            foreach(string sub in new[]{"Assets","Packages","ProjectSettings","Docs"}){
                report("复制 "+sub);Copy(Path.Combine(Home,sub),Path.Combine(stage,sub),demo);
            }
            foreach(string file in new[]{"AGENTS.md",".editorconfig",".gitignore",".gitattributes"})
                File.Copy(Path.Combine(Home,file),Path.Combine(stage,file));
            report("配置场景和项目标识");
            var dir=Path.Combine(stage,"ProjectSettings");string asset=Path.Combine(dir,"ProjectSettings.asset");
            Replace(asset,"productGUID",Guid.NewGuid().ToString("N"));
            Replace(asset,"companyName",Json.Serialize(company));Replace(asset,"productName",Json.Serialize(name));
            Replace(asset,"defaultScreenOrientation",orientation.ToString());
            File.WriteAllText(asset,File.ReadAllText(asset).Replace("com.d1studio.orbit",package));
            Replace(Path.Combine(dir,"EditorSettings.asset"),"m_DefaultBehaviorMode",kind=="2D"?"1":"0");
            var scene=demo?"Assets/_Examples/Demo"+kind+"/Orbit"+kind+".scene":"Assets/_Project/Scenes/Main"+kind+".scene";
            var build=Path.Combine(dir,"EditorBuildSettings.asset");
            // Tuanjie writes encoded GUIDs to .meta but plain GUIDs to build settings.
            var original=File.ReadAllText(build);
            string guid=Regex.Match(original,@"path: "+Regex.Escape(scene)+@"\s+guid: ([0-9a-f]{32})").Groups[1].Value;
            if(guid.Length!=32||!File.Exists(Path.Combine(stage,scene)))throw new IOException("未找到起步场景");
            File.WriteAllText(build,Regex.Replace(original,@"(?s)m_Scenes:.*?(?=  (?:m_BuildProfiles|m_configObjects):)","m_Scenes:\n  - enabled: 1\n    path: "+scene+"\n    guid: "+guid+"\n"));
            Directory.Move(stage,target);
            return target;
        }
        public static void Launch(Project p,string editor)
        {
            if(!p.Exists||!File.Exists(editor))throw new IOException("请检查工程目录和引擎设置");
            if(new[]{"Tuanjie","Unity"}.Any(a=>File.Exists(Path.Combine(p.Folder,"Temp",a+"Lockfile"))))
                throw new IOException("该项目已打开或仍有编辑器锁，请切换到现有窗口");
            Process.Start(new ProcessStartInfo(editor,"-projectPath \""+p.Folder+"\""){WorkingDirectory=p.Folder,UseShellExecute=false});
        }
    }
}
