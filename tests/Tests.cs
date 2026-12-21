using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;

class Tests {
    static int checks;
    static void Check(bool ok,string label) {
        if(!ok)throw new Exception("FAIL "+label);
        checks++;
    }
    static void VerifyLayout(Detector d,int width) {
        Check(!d.OcrFailed,"Windows OCR unavailable");
        int[] expected={5,4,1,1};
        for(int j=0;j<4;j++)
            Check(d.Masks.Count(m=>(int)m.Type==j)==expected[j],"unexpected count "+(Kind)j+" w="+width);
        int[,] probes={{50,220,0},{745,380,0},{60,536,0},{63,690,0},{753,873,0},
            {400,51,1},{160,213,1},{160,508,1},{160,678,1},{315,570,2},{403,740,3}};
        for(int p=0;p<probes.GetLength(0);p++) {
            int x=probes[p,0]*width/800,y=probes[p,1]*width/800;
            Check(d.Masks.Any(m=>m.Box.Contains(x,y)&&(int)m.Type==probes[p,2]),"missing probe "+p);
        }
        Check(!d.Masks.Any(m=>m.Box.Contains(width/2,137*width/800)),"timestamp");
        Console.WriteLine("PASS  "+width+"px, 5 avatars / 4 labels / 1 phone / 1 email");
    }
    static void RenderWindow(Editor editor) {
        var element=(FrameworkElement)editor.Win.Content;
        var size=new System.Windows.Size(1100,755);
        element.Measure(size);element.Arrange(new Rect(size));element.UpdateLayout();
        var canvas=new RenderTargetBitmap(1100,755,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        canvas.Render(element);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(canvas));
        using(var file=File.Create("docs/preview.png"))png.Save(file);
    }
    static void VerifyExport(Editor editor, Bitmap b,Detector d) {
        using(var buffer=new MemoryStream()) {
            editor.Export(buffer);
            File.WriteAllBytes("docs/masked.png",buffer.ToArray());
            buffer.Position=0;
            using(var decoded=new Bitmap(buffer)) {
                Check(decoded.Size==b.Size,"PNG dimensions");
                for(int y=0;y<b.Height;y+=4) for(int x=0;x<b.Width;x+=4) {
                    var color=decoded.GetPixel(x,y);
                    bool covered=d.Masks.Any(m=>m.Box.Contains(x,y));
                    if(covered)
                        Check(color.A==255 && ((color.R==56&&color.G==67&&color.B==84) ||
                              (color.R==43&&color.G==54&&color.B==71)), "non-opaque or wrong color");
                    else Check(color==b.GetPixel(x,y),"outside mask changed");
                }
            }
        }
        Console.WriteLine("PASS  original dimensions, opaque pixels and unchanged surroundings");
    }
    [STAThread] static int Main() {
        try {
            using(var b=Sample.Create()) {
                b.Save("docs/sample.png",ImageFormat.Png);
                foreach(var w in new[]{400,600,1200,1600,800}) {
                    using(var scaled=new Bitmap(b,w,w*1050/800)) {
                        if(w==800) {
                            for(int x=0;x<w;x++)for(int y=0;y<scaled.Height;y++) {
                                var c=scaled.GetPixel(x,y);
                                scaled.SetPixel(x,y,Color.FromArgb(255-c.R,255-c.G,255-c.B));
                            }
                            Console.WriteLine("Inverted colors");
                        }
                        VerifyLayout(new Detector(scaled),w);
                    }
                }
                var d=new Detector(b);
                VerifyLayout(d,800);
                var editor=new Editor();
                editor.Load(b,d,"示例群聊",null);
                RenderWindow(editor);
                VerifyExport(editor,b,d);
                var toggles=new[]{"Name","Number","Avatar","Mail"}.Select(id=>
                    (System.Windows.Controls.CheckBox)editor.Win.FindName(id)).ToArray();
                foreach(var sw in toggles) sw.IsChecked=false;
                editor.Refresh();
                bool blocked=false;
                try { editor.Export(new MemoryStream()); } catch(InvalidOperationException) {blocked=true;}
                Check(blocked,"refuse empty export");
                var manual=new Mask(Kind.Manual,new Rectangle(15,12,66,80));
                using(var result=Detector.Render(b,new[]{manual})) {
                    Check(result.GetPixel(30,20)!=b.GetPixel(30,20),"manual mask");
                    Check(result.GetPixel(14,11)==b.GetPixel(14,11),"manual edges");
                }
                var text="12345678901234567X";
                d.MatchLine(text,Enumerable.Range(0,text.Length).Select(i=>new Rectangle(10+i*10,550,10,15)).ToList());
                Check(d.Masks.Last().Box.Contains(188,554),"long identifier suffix");
            }
            Console.WriteLine("PASS  manual masks, unmasked export guard, long ID and UI rendering");
            Console.WriteLine("Checks: "+checks);
            return 0;
        } catch(Exception ex) {Console.WriteLine(ex);return 1;}
    }
}
