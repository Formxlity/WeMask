using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

static class Sample {
    public static Bitmap Create() {
        var bmp = new Bitmap(800,1050);
        using(var g=Graphics.FromImage(bmp)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(237,237,237));
            Text(g,"周末出发小队 (3)",400,28,33,"202124",true,true);
            using(var pen=new Pen(Color.FromArgb(38,42,48),4)) {
                g.DrawLines(pen,new[]{new Point(50,32),new Point(34,48),new Point(50,64)});
                for(int j=0;j<3;j++)g.FillEllipse(Brushes.Black,724+j*14,44,7,7);
            }
            g.DrawLine(Pens.LightGray,0,94,800,94);
            Text(g,"昨天  17:32",400,125,22,"848688",true,false);
            Bubble(g,198,0,"海盐汽水","周六九点，北门集合？",368);
            Bubble(g,355,2,"","好！我带相机",248);
            Bubble(g,493,1,"山野来信","联系我 138 0013 8000",383);
            Bubble(g,663,0,"海盐汽水","照片发到 lu@example.com",456);
            Bubble(g,838,2,"","收到，周末见！",278);
            g.DrawLine(Pens.LightGray,0,984,800,984);
            Round(g,269,1017,262,9,4,"282A2E");
        }
        return bmp;
    }
    static void Bubble(Graphics g,int y,int who,string name,string msg,int w) {
        bool me=who==2;
        int x=me?690:26;
        Round(g,x,y,84,84,11,new[]{"3A6484","EFAD76","8876CB"}[who]);
        var saved=g.Save();
        g.SetClip(new Rectangle(x+3,y+3,78,78));
        g.FillEllipse(Brushes.LemonChiffon,x+19,y+12,23,23);
        using(var b=new SolidBrush(Color.FromArgb(185,225,212)))
            g.FillPolygon(b,new[]{new Point(x,y+85), new Point(x+52,y+26),new Point(x+100,y+85)});
        using(var b=new SolidBrush(Color.FromArgb(41,76,83)))
            g.FillPolygon(b,new[]{new Point(x-10,y+85),new Point(x+19,y+47),new Point(x+86,y+85)});
        g.Restore(saved);
        int bx=me?666-w:134, by=me?y:y+37;
        if(!me)Text(g,name,bx,y,23,"77797C",false,false);
        string color=me?"95EC69":"FFFFFF";
        Round(g,bx,by,w,81,11,color);
        int tip=me?bx+w:bx;
        using(var brush=new SolidBrush(ColorTranslator.FromHtml("#"+color)))
            g.FillPolygon(brush,new[]{new Point(tip,by+25),new Point(tip+(me?11:-11),by+36),new Point(tip,by+47)});
        Text(g,msg,bx+20,by+19,32,"181B1F",false,false);
    }
    static void Text(Graphics g,string s,int x,int y,int size,string color,bool center,bool bold) {
        using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(ColorTranslator.FromHtml("#"+color)))
        using(var f=new StringFormat {Alignment=center?StringAlignment.Center:StringAlignment.Near})
            g.DrawString(s,font,b,x,y,f);
    }
    static void Round(Graphics g,int x,int y,int w,int h,int r,string color) {
        using(var path=new GraphicsPath())
        using(var b=new SolidBrush(ColorTranslator.FromHtml("#"+color))) {
            int d=2*r;
            path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
            path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
            path.CloseFigure();g.FillPath(b,path);
        }
    }
}
