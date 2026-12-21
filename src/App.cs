using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Bitmap = System.Drawing.Bitmap;
using Box = System.Drawing.Rectangle;
using Shape = System.Windows.Shapes.Rectangle;

[assembly: AssemblyTitle("WeMask")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyProduct("WeMask")]

class Editor {
    public readonly Window Win;
    readonly CheckBox[] toggles;
    readonly Grid area;
    readonly ScrollViewer viewport;
    readonly Image picture;
    readonly Shape drag;
    List<Mask> masks=new List<Mask>(), initial=new List<Mask>();
    readonly Stack<List<Mask>> undo=new Stack<List<Mask>>(), redo=new Stack<List<Mask>>();
    Bitmap source;
    BitmapSource original, rendered;
    bool busy, fit=true, peeking, ocrFailed;
    string inputPath;
    double zoom=1;
    Point? start;
    T Get<T>(string name) where T:class { return (T)Win.FindName(name); }
    Button Btn(string name) { return Get<Button>(name); }
    void Text(string id, string value) { Get<TextBlock>(id).Text=value; }
    void Status(string msg) { Text("Status",msg); }

    [STAThread] static void Main() {
        var app=new Application();
        var editor=new Editor();
        editor.Win.ContentRendered += editor.FirstShow;
        app.Run(editor.Win);
    }
    void FirstShow(object sender, EventArgs e) {
        Win.ContentRendered-=FirstShow;
        Import(()=>Sample.Create(), "示例群聊", null);
    }
    public Editor() {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Window.xaml"))
            Win=(Window)XamlReader.Load(stream);
        area=Get<Grid>("CanvasArea"); picture=Get<Image>("Picture");
        drag=Get<Shape>("DragBox"); viewport=Get<ScrollViewer>("Viewport");
        toggles=new[]{Get<CheckBox>("Avatar"),Get<CheckBox>("Name"),Get<CheckBox>("Number"),Get<CheckBox>("Mail")};
        foreach(var ch in toggles) ch.Click+=(s,e)=>Refresh();
        Btn("Example").Click+=(s,e)=>Import(()=>Sample.Create(),"示例群聊",null);
        Btn("Open").Click+=(s,e)=>Open();
        Btn("Paste").Click+=(s,e)=>Paste();
        Btn("Save").Click+=(s,e)=>Save();
        Btn("Copy").Click+=(s,e)=>Copy();
        Btn("Undo").Click+=(s,e)=>History(undo,redo);
        Btn("Redo").Click+=(s,e)=>History(redo,undo);
        Btn("Reset").Click+=(s,e)=>{ Record(); masks=initial.Concat(masks.Where(m=>m.Type==Kind.Manual)).ToList(); EnableAll(); Refresh(); };
        Btn("Peek").PreviewMouseLeftButtonDown+=(s,e)=>{Btn("Peek").CaptureMouse();Peek(true);e.Handled=true;};
        Btn("Peek").PreviewMouseLeftButtonUp+=(s,e)=>{Peek(false); Btn("Peek").ReleaseMouseCapture();};
        Btn("Peek").LostMouseCapture+=(s,e)=>Peek(false);
        Win.Deactivated+=(s,e)=>{Peek(false);CancelDrag();};
        Btn("Fit").Click+=(s,e)=>Resize(true,1);
        Btn("Plus").Click+=(s,e)=>Resize(false,zoom*1.25);
        Btn("Minus").Click+=(s,e)=>Resize(false,zoom/1.25);
        Btn("Zoom").Click+=(s,e)=>Resize(false,1);
        viewport.SizeChanged+=(s,e)=>{ if(fit) Resize(true,1); };
        area.MouseLeftButtonDown+=(s,e)=>{
            if(busy||peeking||source==null)return;
            start=e.GetPosition(area); area.CaptureMouse();
        };
        area.MouseMove+=(s,e)=>{
            if(!start.HasValue)return;
            var rect=Selection(e.GetPosition(area));
            Canvas.SetLeft(drag,rect.X);Canvas.SetTop(drag,rect.Y);
            drag.Width=rect.Width;drag.Height=rect.Height;drag.Visibility=Visibility.Visible;
        };
        area.MouseLeftButtonUp+=(s,e)=>{
            if(!start.HasValue)return;
            var r=Selection(e.GetPosition(area));CancelDrag();
            if(r.Width<2||r.Height<2)return;
            double sx=source.Width/area.ActualWidth, sy=source.Height/area.ActualHeight;
            Record();
            masks.Add(new Mask(Kind.Manual,Box.FromLTRB((int)(r.X*sx),(int)(r.Y*sy),
                Math.Min(source.Width,(int)Math.Ceiling(r.Right*sx)),Math.Min(source.Height,(int)Math.Ceiling(r.Bottom*sy)))));
            Refresh();
        };
        area.LostMouseCapture+=(s,e)=>{start=null;drag.Visibility=Visibility.Collapsed;};
        area.MouseRightButtonDown+=(s,e)=>{
            if(busy||source==null||peeking||start.HasValue)return;
            var p=e.GetPosition(area);
            int x=(int)(p.X*source.Width/area.ActualWidth),y=(int)(p.Y*source.Height/area.ActualHeight);
            var found=Active().LastOrDefault(m=>m.Box.Contains(x,y));
            if(found!=null) {Record();masks.Remove(found);Refresh();}
        };
        Win.PreviewKeyDown+=(s,e)=>{
            if(busy)return;
            if(e.Key==Key.Escape){CancelDrag();Peek(false);return;}
            if(e.Key==Key.Space && Keyboard.Modifiers==ModifierKeys.None){Peek(true); e.Handled=true;return;}
            if(Keyboard.Modifiers!=ModifierKeys.Control)return;
            string id;
            switch(e.Key) {
                case Key.V:id="Paste";break;case Key.O:id="Open";break;
                case Key.S:id="Save";break;case Key.C:id="Copy";break;
                case Key.Z:id="Undo";break;case Key.Y:id="Redo";break;default:return;
            }
            e.Handled=true;
            if(Btn(id).IsEnabled&&!e.IsRepeat) Btn(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        Win.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.Space)Peek(false);};
        Win.PreviewDragOver+=(s,e)=>{
            e.Effects=!busy && e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;
        };
        Win.Drop+=(s,e)=>{
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null && files.Length==1) FromFile(files[0]);
            else Status("请一次拖入一张图片。");
        };
        Win.Closed+=(s,e)=>{ if(source!=null) source.Dispose(); };
        SetBusy(true);
    }
    Rect Selection(Point p) {
        return new Rect(start.Value,new Point(Math.Max(0,Math.Min(area.ActualWidth,p.X)),
            Math.Max(0,Math.Min(area.ActualHeight,p.Y))));
    }
    void CancelDrag() {
        start=null; drag.Visibility=Visibility.Collapsed;
        if(area.IsMouseCaptured)area.ReleaseMouseCapture();
    }
    void Resize(bool auto,double factor) {
        if(source==null || viewport.ActualWidth<=0)return;
        fit=auto;
        zoom=auto ? Math.Max(.001,Math.Min(1,Math.Min((viewport.ActualWidth-40)/source.Width,(viewport.ActualHeight-26)/source.Height)))
            : Math.Min(6,Math.Max(.01,factor));
        area.Width=Math.Max(1,Math.Round(source.Width*zoom));
        area.Height=Math.Max(1,Math.Round(source.Height*zoom));
        Btn("Zoom").Content=Math.Round(100*zoom)+"%";
    }
    void Peek(bool show) {
        if(busy||source==null||start.HasValue)return;
        peeking=show; picture.Source=show?original:rendered;
    }
    void Record() { undo.Push(masks.ToList());redo.Clear(); }
    void History(Stack<List<Mask>> from,Stack<List<Mask>> to) {
        if(from.Count==0)return;
        to.Push(masks.ToList());masks=from.Pop();Refresh();
    }
    void EnableAll() { foreach(var c in toggles)c.IsChecked=true; }
    List<Mask> Active() {
        return masks.Where(m=>m.Type==Kind.Manual||toggles[(int)m.Type].IsChecked==true).ToList();
    }
    static BitmapSource Display(Bitmap source) {
        var rect=new Box(0,0,source.Width,source.Height);
        var data=source.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        try {
            var bmp=BitmapSource.Create(source.Width,source.Height,96,96,PixelFormats.Bgr24,null,
                data.Scan0,data.Stride*source.Height,data.Stride);
            bmp.Freeze();
            return bmp;
        } finally {source.UnlockBits(data);}
    }
    void SetBusy(bool value) {
        busy=value;
        foreach(var name in new[]{"Open","Paste","Example","Save","Copy","Peek","Reset","Undo","Redo"})
            Btn(name).IsEnabled=!busy;
        foreach(var ch in toggles)ch.IsEnabled=!busy;
        if(busy){Status("正在本机分析截图…");Text("Summary","正在识别…");}
    }

    public void Load(Bitmap bitmap, Detector scan, string title, string path) {
        original=Display(bitmap);
        if(source!=null)source.Dispose();
        source=bitmap;inputPath=path;initial=scan.Masks;masks=initial.ToList();ocrFailed=scan.OcrFailed;
        undo.Clear();redo.Clear();EnableAll();SetBusy(false);
        Text("FileLabel",title+"     /     "+bitmap.Width+" × "+bitmap.Height);
        Resize(true,1);viewport.ScrollToTop();viewport.ScrollToLeftEnd();Refresh();
    }
    public void Refresh() {
        if(busy||source==null)return;
        CancelDrag();peeking=false;
        var active=Active();
        rendered=null;
        Btn("Copy").IsEnabled=Btn("Save").IsEnabled=false;
        using(var output=Detector.Render(source,active)) rendered=Display(output);
        picture.Source=rendered;
        Btn("Copy").IsEnabled=Btn("Save").IsEnabled=active.Count>0;
        Btn("Undo").IsEnabled=undo.Count>0;Btn("Redo").IsEnabled=redo.Count>0;
        Text("Summary",ocrFailed?"文字识别不可用，请手动检查号码和邮箱。":"当前遮挡 "+active.Count+" 处");
        for(int j=0;j<4;j++)toggles[j].Tag=masks.Count(m=>(int)m.Type==j).ToString();
        Text("Manual","手动补码   ·   "+masks.Count(m=>m.Type==Kind.Manual));
        Status(active.Count==0?"还没有遮挡，请在图片上拖动框选。":"拖入图片或按 Ctrl + V 粘贴截图。按住空格查看原图。");
    }

    async void Import(Func<Bitmap> read,string title,string path) {
        CancelDrag();Peek(false);SetBusy(true);
        Bitmap next=null;
        try {
            next=read();
            var scan=await Task.Run(()=>new Detector(next));
            Load(next,scan,title,path);
        } catch(Exception ex) {
            if(next!=null && next!=source)next.Dispose();
            SetBusy(false);
            if(source!=null)Refresh();
            else {Text("Summary","请导入一张截图");Btn("Copy").IsEnabled=Btn("Save").IsEnabled=false;}
            Status("无法导入。"+ex.Message);
        }
    }
    static void CheckSize(int w,int h) {
        if(w<=0||h<=0||w>20000||h>20000||(long)w*h>24000000)throw new InvalidDataException("请使用不超过 2400 万像素、单边不超过 20000 的图片。");
    }
    void Open() {
        var dialog=new OpenFileDialog{Filter="截图|*.png;*.jpg;*.jpeg;*.bmp"};
        if(dialog.ShowDialog(Win)==true) FromFile(dialog.FileName);
    }
    void FromFile(string path) {
        if(busy)return;
        Import(()=>{
            using(var file=System.Drawing.Image.FromFile(path)) {
                CheckSize(file.Width,file.Height);
                var b=new Bitmap(file.Width,file.Height);
                using(var g=System.Drawing.Graphics.FromImage(b)){g.Clear(System.Drawing.Color.White);g.DrawImageUnscaled(file,0,0);}
                return b;
            }
        },Path.GetFileName(path),path);
    }
    void Paste() {
        try {
            var clip=Clipboard.GetImage();
            if(clip==null){Status("剪贴板里没有图片，请先截图。");return;}
            Import(()=>{
                CheckSize(clip.PixelWidth,clip.PixelHeight);
                var rgb=new FormatConvertedBitmap(clip,PixelFormats.Bgr24,null,0);
                var b=new Bitmap(rgb.PixelWidth,rgb.PixelHeight);
                var bits=b.LockBits(new Box(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.WriteOnly,System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                try { rgb.CopyPixels(Int32Rect.Empty,bits.Scan0,bits.Stride*b.Height,bits.Stride); }
                finally { b.UnlockBits(bits); }
                return b;
            },"剪贴板截图",null);
        } catch(Exception){Status("剪贴板不可用，请重试。");}
    }
    void Copy() {
        if(rendered==null||busy||Active().Count==0)return;
        try {Clipboard.SetImage(rendered);Status("已复制打码图，可直接粘贴。");}
        catch(Exception){Status("复制失败，请重试或另存为 PNG。");}
    }
    public void Export(Stream stream) {
        if(rendered==null||busy||Active().Count==0)throw new InvalidOperationException("请先添加遮挡。");
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(rendered));png.Save(stream);
    }
    void Save() {
        var dialog=new SaveFileDialog{Filter="PNG 图片|*.png",FileName="WeMask-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"};
        if(dialog.ShowDialog(Win)!=true)return;
        if(string.Equals(inputPath,dialog.FileName,StringComparison.OrdinalIgnoreCase)){Status("请换一个文件名，保留原图。");return;}
        try {
            using(var stream=new MemoryStream()){Export(stream);File.WriteAllBytes(dialog.FileName,stream.ToArray());}
            Status("已保存打码图   "+dialog.FileName);
        } catch(Exception e){Status("保存失败。"+e.Message);}
    }
}
