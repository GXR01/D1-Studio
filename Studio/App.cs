using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Controls.Primitives;
using Forms=System.Windows.Forms;

namespace Studio
{
    partial class App:Window
    {
        const string Accent="#705FF1",Base="#101116",Muted="#9C9FB7",Card="#1B1D27",Light="#F1F2FD",Mint="#60DFBD";
        static Assembly asm=typeof(App).Assembly;
        readonly StackPanel body=new StackPanel(),nav=new StackPanel();
        readonly ScrollViewer scroll=new ScrollViewer();
        readonly Library lib;
        string current="项目库",filter="";
        bool favorites,compact;
        static SolidColorBrush Brush(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
        static BitmapImage Image(string name){
            var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
            using(var f=File.Exists(name)?File.OpenRead(name):asm.GetManifestResourceStream(name)){
                img.StreamSource=f;img.EndInit();
            }
            img.Freeze();return img;
        }
        static TextBlock T(string text,double size=14,string color=Light,bool bold=false)
            =>new TextBlock{Text=text,FontSize=size,Foreground=Brush(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        static Button B(object text,Action action,string color="#292C3A"){
            var b=new Button{Content=text,Background=Brush(color),Margin=new Thickness(0,0,8,0)};
            b.Click+=(s,e)=>{try{action();}catch(Exception ex){Error(ex);}};return b;
        }
        static void Error(Exception e)=>MessageBox.Show(e.Message,"D1 Studio",MessageBoxButton.OK,MessageBoxImage.Warning);
        static Border Box(UIElement element,string color=Card,int pad=18,int radius=14)=>new Border{Background=Brush(color),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad),Child=element};
        static StackPanel Row(params UIElement[] children){
            var p=new StackPanel{Orientation=Orientation.Horizontal};
            foreach(var v in children)p.Children.Add(v);return p;
        }
        static DockPanel Line(UIElement left,UIElement right,int gap=0){
            var d=new DockPanel{Margin=new Thickness(0,0,0,gap)};
            DockPanel.SetDock(right,Dock.Right);d.Children.Add(right);d.Children.Add(left);return d;
        }
        static StackPanel Col(params UIElement[] children){
            var p=new StackPanel();foreach(var v in children)p.Children.Add(v);return p;
        }
        static Border Gap(int h)=>new Border{Height=h};
        static TextBlock Glyph(string text,int size=17){
            var t=T(text,size);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
        }
        static TextBox Field(string text,double width=double.NaN)=>new TextBox{Text=text,Width=width,VerticalAlignment=VerticalAlignment.Center};
        static string Browse(){
            using(var d=new Forms.FolderBrowserDialog{ShowNewFolderButton=true})return d.ShowDialog()==Forms.DialogResult.OK?d.SelectedPath:null;
        }
        static string Elide(string s,int n)=>s.Length<=n?s:s.Substring(0,n-1)+"…";
        [STAThread] static int Main(string[] args){
            try{
                if(args.Length>0&&args[0]=="--create"){
                    Library.Create(args[1],args[2],"D1 Studio",args[3],args[4],args[5]=="demo",4,Console.WriteLine);return 0;
                }
                var app=new Application();
                app.Resources=(ResourceDictionary)XamlReader.Load(asm.GetManifestResourceStream("Theme"));
                app.DispatcherUnhandledException+=(s,e)=>{Error(e.Exception);e.Handled=true;};
                var w=new App();
                if(args.Length>0&&args[0]=="--preview"){
                    w.Width=1360;w.Height=850;
                    foreach(string page in new[]{"项目库","模板中心","新建项目","插件管理"}){
                        w.ShowPage(page);
                        var root=(FrameworkElement)w.Content;
                        root.Measure(new Size(1360,850));root.Arrange(new Rect(0,0,1360,850));root.UpdateLayout();
                        var b=new RenderTargetBitmap(1360,850,96,96,PixelFormats.Pbgra32);b.Render(root);
                        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
                        using(var stream=File.Create(Path.Combine(args[1],page+".png")))png.Save(stream);
                    }
                    return 0;
                }
                app.Run(w);return 0;
            }catch(Exception e){
                if(args.Length>0)File.WriteAllText(Path.Combine(Path.GetTempPath(),"D1Studio-build-error.txt"),e.ToString());
                else Error(e);
                return 1;
            }
        }
        App(){
            lib=Library.Load();Title="D1 Studio    /    Unity AI Workspace";Icon=Image("D1.png");
            Width=Math.Min(1360,SystemParameters.WorkArea.Width);Height=Math.Min(860,SystemParameters.WorkArea.Height);
            MinWidth=Math.Min(1080,SystemParameters.WorkArea.Width);MinHeight=Math.Min(680,SystemParameters.WorkArea.Height);
            FontFamily=new FontFamily("Microsoft YaHei UI");WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Brush(Base);
            var root=new DockPanel{Background=Background};Content=root;
            var side=new DockPanel{Width=216,Background=Brush("#161720")};DockPanel.SetDock(side,Dock.Left);root.Children.Add(side);
            var logo=Row(new Image{Source=Image("D1.png"),Width=37,Height=37},T("   D1 Studio",21,Light,true));
            logo.Margin=new Thickness(24,32,0,48);DockPanel.SetDock(logo,Dock.Top);side.Children.Add(logo);
            var foot=Col(T("●   LOCAL   /   WINDOWS",11,Mint,true),Gap(9),T("D1 Studio    1.0.0",12,Muted));
            foot.Margin=new Thickness(26,0,8,25);DockPanel.SetDock(foot,Dock.Bottom);side.Children.Add(foot);
            nav.Margin=new Thickness(15,0,9,0);side.Children.Add(nav);
            body.Margin=new Thickness(36,29,31,30);
            scroll.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;scroll.Content=body;root.Children.Add(scroll);ShowPage(current);
        }
        void ShowPage(string page){
            current=page;body.Children.Clear();nav.Children.Clear();scroll.ScrollToHome();
            string[] pages={"项目库","模板中心","AI 中心","插件管理","环境检测","开发文档","设置"};
            string[] glyphs={"\uE80F","\uECA5","\uE8F2","\uE74C","\uE9D9","\uE8A5","\uE713"};
            for(int i=0;i<pages.Length;i++){
                if(i==0||i==2||i==5){
                    var title=T(i==0?"工作空间":i==2?"开发工具":"资源与偏好",12,"#80849C");
                    title.Margin=new Thickness(14,i==0?0:27,0,13);nav.Children.Add(title);
                }
                string dest=pages[i];bool selected=dest==page||dest=="模板中心"&&page=="新建项目";
                var icon=Glyph(glyphs[i]);icon.Foreground=Brush(selected?"#B8ADFF":"#969BB3");
                var b=B(Row(icon,T("    "+dest,15,selected?"#C6BEFF":"#C5C8DC",selected)),()=>ShowPage(dest),selected?"#312C53":"Transparent");
                b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Height=46;b.Margin=new Thickness(0,2,5,2);
                nav.Children.Add(b);
            }
            var titleBlock=Col(T("WORKSPACE     /     "+(page=="新建项目"?"02":(Array.IndexOf(pages,page)+1).ToString("00")),11,"#9C91FE",true),Gap(4),T(page,27,Light,true));
            var actions=Row(B("导入项目",()=>{var path=Browse();if(path!=null){lib.Add(path);lib.Save();ShowPage("项目库");}}),B("＋  新建项目",()=>ShowPage("模板中心"),Accent));
            actions.VerticalAlignment=VerticalAlignment.Center;
            body.Children.Add(Line(titleBlock,page=="新建项目"?B("返回模板",()=>ShowPage("模板中心")):actions,25));
            switch(page){
                case "项目库":Projects();break;
                case "模板中心":Templates();break;
                case "新建项目":Wizard();break;
                case "设置":Settings();break;
                case "AI 中心":Ai();break;
                case "开发文档":Docs();break;
                case "插件管理":Packages();break;
                default:Diagnostics();break;
            }
            if(IsVisible)body.BeginAnimation(OpacityProperty,new DoubleAnimation(.4,1,TimeSpan.FromMilliseconds(170)));
        }
        static Border Art(string kind,string cover,double height){
            BitmapImage img;try{img=Image(File.Exists(cover)?cover:kind+".png");}catch{img=Image(kind+".png");}
            var b=new Border{Background=new ImageBrush(img){Stretch=Stretch.UniformToFill},CornerRadius=new CornerRadius(14),Height=height};
            return b;
        }
        void Launch(Project p){Library.Launch(p,lib.Editor);p.Used=DateTime.Now;lib.Save();ShowPage("项目库");}
        void Projects(){
            var recent=lib.Items.OrderByDescending(p=>p.Used).FirstOrDefault(p=>p.Exists);
            if(recent!=null){
                var hero=Art(recent.Kind,recent.Cover,264);
                if(recent.Kind=="2D"&&!File.Exists(recent.Cover))((ImageBrush)hero.Background).Viewbox=new Rect(0,.345,1,.51);
                var pane=Col(T("最近打开     /     "+recent.Kind,13,"#BAAEFF",true),Gap(12),T(Elide(recent.Name,22),34,Light,true),
                    Gap(5),T(recent.Folder==Library.Home?"D1 Studio    /    团结引擎 "+Version(recent)+"    /    母工程":Elide(recent.Folder,60),13,"#CECEE4"),Gap(26),Row(B("▶   启动 AI 开发",()=>Launch(recent),Accent),B("打开目录",()=>Process.Start("explorer.exe","\""+recent.Folder+"\""),"#66403B67")));
                pane.Margin=new Thickness(32,0,0,0);pane.VerticalAlignment=VerticalAlignment.Center;
                hero.Child=new Border{CornerRadius=hero.CornerRadius,Background=new LinearGradientBrush(Brush("#FF121427").Color,Brush("#00101220").Color,0),Child=pane};
                body.Children.Add(hero);
            }
            body.Children.Add(Gap(26));
            var grid=new UniformGrid{Columns=compact?1:3,Margin=new Thickness(0,0,-12,0)};
            void Fill(){
                grid.Children.Clear();
                foreach(var p in lib.Items.Where(p=>(!favorites||p.Favorite)&&p.Name.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0).OrderByDescending(p=>p.Used)){
                    var title=Col(T(Elide(p.Name,21),16,Light,true),Gap(6),T(p.Exists?p.Kind+"    /    "+Version(p)+"    ·    "+p.Used.ToString("MM.dd  HH:mm"):"原目录已移动",12,Muted));
                    var menu=B("•••",()=>{},Card);
                    menu.Click+=(s,e)=>{
                        var context=new ContextMenu();
                        void Choice(string label,Action doIt){var item=new MenuItem{Header=label};item.Click+=(x,y)=>{doIt();lib.Save();ShowPage("项目库");};context.Items.Add(item);}
                        Choice("更换封面",()=>{
                            var d=new Microsoft.Win32.OpenFileDialog{Filter="封面图片|*.png;*.jpg;*.jpeg"};
                            if(d.ShowDialog()==true)p.Cover=d.FileName;
                        });
                        Choice("打开目录",()=>Process.Start("explorer.exe","\""+p.Folder+"\""));
                        if(p.Folder!=Library.Home)Choice("从列表移除",()=>lib.Items.Remove(p));
                        context.PlacementTarget=menu;context.IsOpen=true;
                    };
                    var bottom=Line(title,Row(B(p.Favorite?"★":"☆",()=>{p.Favorite=!p.Favorite;lib.Save();Fill();},Card),menu));
                    var content=new StackPanel();
                    if(!compact){
                        var art=Art(p.Kind,p.Cover,124);
                        var tag=Box(T(p.Kind,12,Light,true),"#A817192C",7,6);tag.VerticalAlignment=VerticalAlignment.Top;tag.HorizontalAlignment=HorizontalAlignment.Left;tag.Margin=new Thickness(10);art.Child=tag;
                        content.Children.Add(art);
                    }
                    content.Children.Add(Box(bottom,Card,12));
                    var tile=Box(content,Card,2);tile.Margin=new Thickness(0,0,14,14);tile.Cursor=Cursors.Hand;tile.ToolTip=p.Folder;
                    tile.MouseLeftButtonUp+=(s,e)=>{if(!e.Handled)Launch(p);};
                    tile.MouseEnter+=(s,e)=>tile.Background=Brush(Accent);tile.MouseLeave+=(s,e)=>tile.Background=Brush(Card);
                    grid.Children.Add(tile);
                }
                if(grid.Children.Count==0)grid.Children.Add(Box(T("没有匹配的项目",14,Muted)));
            }
            var search=Field(filter,164);search.ToolTip="按名称搜索项目";search.TextChanged+=(s,e)=>{filter=search.Text;Fill();};
            body.Children.Add(Line(Row(B("全部项目",()=>{favorites=false;ShowPage(current);},favorites?Base:Card),
                B("已收藏",()=>{favorites=true;ShowPage(current);},favorites?Card:Base)),Row(Glyph("\uE721"),T("   "),search,B(compact?"卡片":"列表",()=>{compact=!compact;ShowPage(current);},Base)),15));
            body.Children.Add(grid);Fill();
            body.Children.Add(Gap(12));
            body.Children.Add(Line(T("从模板开始",18,Light,true),B("查看全部  →",()=>ShowPage("模板中心"),Base),10));
            var picks=new UniformGrid{Columns=2};
            foreach(string k in new[]{"2D","3D"})picks.Children.Add(B(k=="2D"?"◈   2D    /    暮色山谷   →":"◇   3D    /    浮空群岛   →",()=>{kind=k;ShowPage("新建项目");},Card));
            body.Children.Add(picks);
        }
        static string Version(Project p){
            string s=File.ReadAllText(Path.Combine(p.Folder,"ProjectSettings/ProjectVersion.txt"));
            return Regex.Match(s,@"(?:m_TuanjieEditorVersion: |m_EditorVersion: )([^\r\n]+)",RegexOptions.RightToLeft).Groups[1].Value;
        }
        string kind="2D";
        void Templates(){
            var grid=new UniformGrid{Columns=2};
            foreach(string k in new[]{"2D","3D"}){
                var art=Art(k,"",250);
                var box=Box(Col(art,Gap(18),T(k=="2D"?"暮色山谷    /    2D":"浮空群岛    /    3D",21,Light,true),Gap(10),
                    T(k=="2D"?"正交相机  ·  俯视角移动  ·  2D 碰撞":"透视相机  ·  第三人称跟随  ·  3D 碰撞",14,Muted),Gap(24),
                    B("使用 "+k+" 模板    →",()=>{kind=k;ShowPage("新建项目");},Accent)));
                box.Margin=new Thickness(0,0,14,0);grid.Children.Add(box);
            }
            body.Children.Add(grid);body.Children.Add(Gap(26));
            body.Children.Add(T("两套模板均带 Codex 面板、触控摇杆与可选收集示例。封面为主题插画。",14,Muted));
        }
    }
}
