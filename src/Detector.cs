using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

enum Kind { Avatar, Name, Number, Mail, Manual }
class Mask {
    public Kind Type;
    public Rectangle Box;
    public Mask(Kind type, Rectangle box) { Type = type; Box = box; }
}
class Detector {
    public readonly List<Mask> Masks = new List<Mask>();
    public bool OcrFailed;
    int width, height;
    double scale;
    Rectangle bounds;

    public Detector(Bitmap input) {
        bounds = new Rectangle(Point.Empty, input.Size);
        scale = Math.Min(1.0, Math.Min(1250.0/input.Width, 4600.0/input.Height));
        width = Math.Max(1, (int)Math.Round(input.Width*scale));
        height = Math.Max(1, (int)Math.Round(input.Height*scale));
        using (var frame = new Bitmap(width, height, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(frame)) {
                g.Clear(Color.White);
                g.DrawImage(input, new Rectangle(0,0,width,height));
            }
            DetectLayout(frame);
            try {
                using (var data = new MemoryStream()) {
                    frame.Save(data, ImageFormat.Png);
                    var result = ReadText.Scan(data.ToArray()).GetAwaiter().GetResult();
                    foreach (var line in result.Lines) {
                        var boxes = new List<Rectangle>();
                        string text = "";
                        foreach (var word in line.Words) {
                            var r = word.BoundingRect;
                            var box = Rectangle.FromLTRB((int)r.X,(int)r.Y,(int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));
                            foreach (char c in word.Text.Normalize(System.Text.NormalizationForm.FormKC)) {
                                if (!char.IsWhiteSpace(c)) { text += c; boxes.Add(box); }
                            }
                        }
                        if (boxes.Count == 0) continue;
                        MatchLine(text, boxes);
                    }
                }
            } catch (Exception) { OcrFailed = true; }
        }
    }

    void Add(Kind kind, Rectangle r, int pad) {
        r.Inflate(pad,pad);
        r = Rectangle.Intersect(bounds, Rectangle.FromLTRB(
            (int)Math.Floor(r.Left/scale), (int)Math.Floor(r.Top/scale),
            (int)Math.Ceiling(r.Right/scale), (int)Math.Ceiling(r.Bottom/scale)));
        if (r.Width > 0 && r.Height > 0) Masks.Add(new Mask(kind, r));
    }

    // OCR may split a number into many words. Keep each character's source box.
    static readonly Regex numbers = new Regex(@"\d{17}[\dXx]|\d{12,}|(?:\+?86[-–]?)?1[3-9](?:[-–]?\d){9}|\d{11,}");
    static readonly Regex mail = new Regex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}");
    internal void MatchLine(string text, List<Rectangle> boxes) {
        var line = boxes.Aggregate(Rectangle.Union);
        if (line.Bottom < Math.Min(height*.16,width*.21) && line.Left < width*.55 &&
            Math.Abs(line.Left+line.Width*.5-width*.5)<width*.075 && line.Width < width*.77 &&
            Regex.IsMatch(text,@"[\p{L}]") && !Regex.IsMatch(text,@"\d{1,2}[:：]\d{2}$"))
            Add(Kind.Name,line,Math.Max(3,line.Height/4));
        foreach (var re in new[]{numbers,mail}) {
            foreach (Match m in re.Matches(text)) {
                var r = boxes.Skip(m.Index).Take(m.Length).Aggregate(Rectangle.Union);
                Add(re==mail ? Kind.Mail : Kind.Number,r,Math.Max(4,r.Height/5));
            }
        }
    }

    // The dominant neutral tone in the outside columns is usually the chat background.
    void DetectLayout(Bitmap bmp) {
        int w=width, h=height;
        if (w<100 || h<70) return;
        int[] pixels=new int[w*h], histogram=new int[256];
        var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try { Marshal.Copy(bits.Scan0,pixels,0,pixels.Length); } finally { bmp.UnlockBits(bits); }
        for(int i=0;i<pixels.Length;i+=3) {
            if (i%w>w/5 && i%w<w*4/5) continue;
            int v=pixels[i], a=(v>>16)&255, b=(v>>8)&255, c=v&255;
            if(Math.Abs(a-b)+Math.Abs(b-c)<14) histogram[b]++;
        }
        int bg=Array.IndexOf(histogram,histogram.Max());
        if(histogram[bg]<w*h/100) return;
        var ink=new bool[w*h];
        for(int i=0;i<ink.Length;i++) {
            int v=pixels[i];
            ink[i]=Math.Abs((v&255)-bg)+Math.Abs(((v>>8)&255)-bg)+Math.Abs(((v>>16)&255)-bg)>25;
        }
        // Trace components touching an avatar column. Reject sparse glyphs and wide bubbles.
        var seen=new bool[ink.Length];
        int[] queue=new int[ink.Length];
        int min=Math.Max(18,w/40), max=Math.Min(w/5,230);
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
            if(x>w/9 && x<w-w/9) { x=w-w/9-1; continue; }
            int i=y*w+x;
            if(seen[i]||!ink[i]) continue;
            int head=0, tail=1, l=x,t=y,r=x,b=y;
            queue[0]=i; seen[i]=true;
            while(head<tail) {
                int p=queue[head++], xx=p%w, yy=p/w;
                l=Math.Min(l,xx); t=Math.Min(t,yy); r=Math.Max(r,xx); b=Math.Max(b,yy);
                for(int row=Math.Max(yy-1,0);row<=Math.Min(yy+1,h-1);row++)
                    for(int col=Math.Max(xx-1,0);col<=Math.Min(xx+1,w-1);col++) {
                        int next=row*w+col;
                        if(ink[next]&&!seen[next]) {queue[tail++]=next;seen[next]=true;}
                    }
            }
            int size=r-l+1, dy=b-t+1, gap=Math.Min(l,w-1-r);
            if(size<min || size>max || dy<size*.78 || dy>size*1.24 || gap>size*1.2 ||
               tail<size*dy*.52 || t<2 || b>=h-2) continue;
            var avatar=new Rectangle(l,t,size,dy);
            Add(Kind.Avatar,avatar,Math.Max(2,size/20));
            if(l<w/2) FindName(ink,avatar);
        }
    }

    // A group label is a short run of small glyphs above the message bubble.
    void FindName(bool[] ink, Rectangle avatar) {
        int s=avatar.Width, x=avatar.Right+s/9, y=avatar.Top, last=0, first=0, rowEnd=0;
        int end=Math.Min(width,x+4*s);
        for(int j=Math.Max(0,y-s/12);j<Math.Min(height,y+s/2);j++) {
            int count=0, col=0;
            for(int k=x;k<end;k++) if(ink[j*width+k]) { count++; col=k; }
            if(count>s*.86 && first==0) return;
            if(count>=2) {
                if(first==0) first=j;
                if(j-first>s*.37 || count>s*1.55) return;
                rowEnd=j; last=Math.Max(last,col);
            } else if(first!=0 && j-rowEnd>=Math.Max(2,s/20)) break;
        }
        if(first>0 && rowEnd-first>s*.09 && last>x && first<y+s*.26)
            Add(Kind.Name,Rectangle.FromLTRB(x,first,last+1,rowEnd+1),Math.Max(3,s/16));
    }

    public static Bitmap Render(Bitmap source, IEnumerable<Mask> masks) {
        var output=new Bitmap(source.Width,source.Height,PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(output))
        using(var brush=new System.Drawing.Drawing2D.HatchBrush(System.Drawing.Drawing2D.HatchStyle.WideUpwardDiagonal,
            Color.FromArgb(56,67,84),Color.FromArgb(43,54,71))) {
            g.Clear(Color.White);
            g.DrawImageUnscaled(source,0,0);
            foreach(var m in masks) g.FillRectangle(brush,m.Box);
        }
        return output;
    }
}
