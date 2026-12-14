using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;

class Artwork
{
    static Random random = new Random(141);
    static Graphics g;
    static Color C(string s)=>ColorTranslator.FromHtml("#"+s);
    static SolidBrush B(string s)=>new SolidBrush(C(s));
    static PointF P(double x,double y)=>new PointF((float)x,(float)y);
    static void Poly(string color,params PointF[] points){using(var b=B(color))g.FillPolygon(b,points);}
    static void Gradient(string a,string b,int top,int h){using(var br=new LinearGradientBrush(new Rectangle(0,top,1600,h),C(a),C(b),90f))g.FillRectangle(br,0,top,1600,h);}
    static void Sky(bool night)
    {
        Gradient(night?"252467":"14153C",night?"BB86EA":"487AA7",0,462);
        Gradient(night?"BB86EA":"487AA7",night?"FFAD9B":"6A62BD",460,342);
        for(int i=0;i<770;i++){
            var r=random.NextDouble()*2+0.3;
            g.FillEllipse(Brushes.White,random.Next(1600),random.Next(510),(float)r,(float)r);
        }
        for(int i=0;i<6;i++){
            int x=random.Next(100,1430),y=random.Next(30,250);
            using(var brush=new LinearGradientBrush(P(x,y),P(x+160,y-78),C("E2FBFF"),Color.Transparent))
                g.FillPolygon(brush,new[]{P(x,y),P(x+160,y-78),P(x+1,y+2)});
        }
    }
    static void Mountain()
    {
        Sky(true);
        for(int r=380;r>140;r-=8) using(var glow=new SolidBrush(Color.FromArgb(6,255,160,182)))g.FillEllipse(glow,1090-r,335-r,r*2,r*2);
        using(var brush=new LinearGradientBrush(P(0,181),P(0,490),C("FFF9DA"),C("FFB799")))g.FillEllipse(brush,940,185,300,300);
        for(int i=0;i<4;i++){
            string color=new[]{"9366C3","7451AC","513C92","342F77"}[i];
            float last=465;
            for(int x=0;x<=1600;x+=32){
                float y=(float)(405+i*57+59*Math.Sin(x*.009+i)+Math.Cos(x*.026-i*.4)*42+random.Next(54)-Math.Max(0,Math.Abs(x-1100)-210)*.15);
                Poly(color,P(x-32,last),P(x,y),P(x,800),P(x-32,800));
                if(y<last)Poly(new[]{"C884D3","A96AC5","7358B7","5F4FAD"}[i],P(x-32,last),P(x,y),P(x-18,last+16));
                last=y;
            }
        }
        Gradient("AC77D9","2A285F",563,237);
        for(int i=0;i<320;i++){
            int y=random.Next(563,800),w=random.Next(3,90),x=random.Next(1600);
            using(var br=B(Math.Abs(x-1080)<(y-400)*.55?"FBB2CC":"7461BB"))g.FillRectangle(br,x,y,w,random.Next(1,4));
        }
        for(int j=0;j<3;j++){
            string color=new[]{"383071","231F51","141731"}[j];
            for(int x=-24;x<1660;x+=random.Next(7,28)){
                int y=(int)(594+j*84+Math.Sin(x*.012)*33-Math.Max(0,Math.Abs(x-1100)-200)*.34);
                if(y>700&&x<1350&&x>820)continue;
                int h=random.Next(37,90)+j*24+Math.Max(0,Math.Abs(x-1100)-265)/6;
                g.FillRectangle(B(color),x,y,32,804-y);
                for(int k=0;k<4;k++)Poly(color,P(x,y-h+k*h*.21),P(x-h*(.10+.037*k),y-h*.64+k*h*.25),P(x+h*(.10+.037*k),y-h*.64+k*h*.25));
            }
        }
        Poly("181938",P(630,800),P(865,618),P(961,629),P(984,647),P(1110,651),P(1061,684),P(1050,800));
        Poly("9880FF",P(865,618),P(961,629),P(984,647),P(1110,651),P(975,653),P(953,634));
        g.FillEllipse(B("171734"),982,548,37,38);
        Poly("171734",P(986,575),P(1014,574),P(1029,650),P(964,646));
        Poly("F77782",P(1015,578),P(970,581),P(936,563),P(881,579),P(935,570),P(970,595),P(1013,589));
    }
    static void Cube(float x,float y,float s,float h,string top,string left,string right)
    {
        Poly(left,P(x-s,y),P(x,y+s*.5),P(x,y+s*.5+h),P(x-s,y+h));
        Poly(right,P(x+s,y),P(x,y+s*.5),P(x,y+s*.5+h),P(x+s,y+h));
        Poly(top,P(x-s,y),P(x,y-s*.5),P(x+s,y),P(x,y+s*.5));
    }
    static void Islands()
    {
        Sky(false);
        for(int j=0;j<3;j++)using(var p=new Pen(Color.FromArgb(70,172,200,250),2))
            g.DrawEllipse(p,535+j*76,170+j*40,1050-j*138,515-j*80);
        for(int j=0;j<27;j++)Cube(random.Next(0,1580),random.Next(180,800),random.Next(6,35),random.Next(16,130),"7693D2","424884","343471");
        for(int i=0;i<9;i++)for(int j=0;j<9;j++){
            float x=1070+(i-j)*46,y=225+(i+j)*23;
            bool edge=i==0||j==0||i==8||j==8;
            int rise=edge?random.Next(4)*38:0;
            if((i==8&&j==8)||(i==0&&j==8))continue;
            Cube(x,y-rise,46.5f,random.Next(50,160)+rise,edge?"AC9FFC":(i+j)%2==0?"76B3DE":"9CCBF6","534EBA","323688");
            if(edge)Cube(x,y-rise,46.5f,9,"AAABFF","8F87ED","6C61CF");
            if((i==3&&j==6)||(i==5&&j==2)||(i==2&&j==4)||(i==6&&j==5)){
                Poly("FFD873",P(x-21,y-55),P(x,y-94),P(x,y-18));
                Poly("FFA648",P(x+21,y-55),P(x,y-94),P(x,y-18));
            }
        }
        Cube(1070,361,48,42,"59EBE4","24B3BE","118A9E");
        Cube(1070,307,64,58,"EDFDFE","A8EEE9","73CED8");
        Cube(1046,325,24,19,"1E405A","18253C","112636");
        g.FillEllipse(Brushes.White,1031,339,5,8);
    }
    static void Main()
    {
        Directory.CreateDirectory("Studio/Art");
        foreach(var name in new[]{"2D","3D","D1"}){
            int w=name=="D1"?256:1600;
            using(var image=new Bitmap(w,w==256?256:800))
            using(g=Graphics.FromImage(image)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(name=="2D")Mountain();else if(name=="3D")Islands();else{
                    g.Clear(C("6552EB"));
                    Poly("FFFFFF",P(48,42),P(145,42),P(214,105),P(214,156),P(150,215),P(48,215),P(90,169),P(139,169),P(170,143),P(170,120),P(130,85),P(48,85));
                    Poly("8EFFDF",P(48,104),P(87,104),P(87,147),P(48,186));
                }
                image.Save("Studio/Art/"+name+".png",ImageFormat.Png);
            }
        }
        var png=File.ReadAllBytes("Studio/Art/D1.png");
        using(var w=new BinaryWriter(File.Create("Studio/Art/D1.ico"))){
            w.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});w.Write(png.Length);w.Write(22);w.Write(png);
        }
    }
}
