using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Text;
using System.Linq;

using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

using System.Reflection;
[assembly: AssemblyTitle("Camfrog Color by DJRetard")]
[assembly: AssemblyProduct("Camfrog Color")]
[assembly: AssemblyCompany("DJRetard")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]
[assembly: AssemblyInformationalVersion("1.3")]

class Palette : Form {
    delegate bool Callback(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback f,IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr h,int id);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,string t,int flags,int ms,out IntPtr result);
    static string Kind(IntPtr h){var s=new StringBuilder(128);GetClassName(h,s,128);return s.ToString();}
    static bool Match(IntPtr h){
        if(!IsWindowVisible(h)||!IsWindowEnabled(h)||Kind(h)!="#32770")return false;
        for(int i=706;i<=708;i++){
            var e=GetDlgItem(h,i);
            if(!IsWindowVisible(e)||!IsWindowEnabled(e)||Kind(e)!="Edit")return false;
        }
        return true;
    }
    static bool Fill(IntPtr h,Color c){
        if(!Match(h))return false;
        int i=706;
        foreach(byte v in new byte[]{c.R,c.G,c.B}){
            IntPtr result;
            if(SendMessageTimeout(GetDlgItem(h,i++),12,IntPtr.Zero,v.ToString(),2,700,out result)==IntPtr.Zero||result==IntPtr.Zero)return false;
        }
        return true;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,IntPtr l,int flags,int ms,out IntPtr result);
    static int Msg(IntPtr h,int msg,int w,int l){
        IntPtr r;
        if(SendMessageTimeout(h,msg,new IntPtr(w),new IntPtr(l),2,700,out r)==IntPtr.Zero) throw new Exception("The window is not responding.");
        return unchecked((int)r.ToInt64());
    }
    static bool FontBox(IntPtr h){
        var box=GetDlgItem(h,0x473);
        return IsWindowVisible(h)&&IsWindowEnabled(h)&&Kind(h)=="#32770"&&Kind(box)=="ComboBox"&&IsWindowVisible(box)&&Kind(GetDlgItem(h,0x470))=="ComboBox"&&Kind(GetDlgItem(h,0x471))=="ComboBox"&&Kind(GetDlgItem(h,0x472))=="ComboBox";
    }
    [DllImport("user32.dll")] static extern bool InvalidateRect(IntPtr h,IntPtr rect,bool erase);
    static string SetFontColor(IntPtr h,Color c){
        var b=GetDlgItem(h,0x473);
        int count=Msg(b,0x146,0,0),selected=Msg(b,0x147,0,0),rgbValue=ColorTranslator.ToWin32(c);
        if((count!=16&&count!=17)||selected<0||Msg(b,0x150,0,0)!=0||Msg(b,0x150,15,0)!=16777215)return "Unsupported color list. No changes were made.";
        int index=-1;
        for(int i=0;i<count;i++)if(Msg(b,0x150,i,0)==rgbValue)index=i;
        bool custom=index<0;
        if(custom){
            index=count==17?16:13;
            if(Msg(b,0x151,index,rgbValue)<0)return "Windows rejected the custom color.";
        }
        if(Msg(b,0x14e,index,0)!=index || Msg(b,0x150,index,0)!=rgbValue)return "Check the sample in Camfrog to confirm the color.";
        IntPtr result;
        SendMessageTimeout(h,273,new IntPtr(0x10473),b,2,700,out result);
        InvalidateRect(b,IntPtr.Zero,true);
        return custom?"The color name may stay the same. Check the sample in Camfrog and click OK to confirm.":"Check the sample in Camfrog and click OK to confirm.";
    }
    static string ApplyColor(Color c){
        var hits=new List<IntPtr>();
        EnumWindows(delegate(IntPtr h,IntPtr p){
            if(Match(h)||FontBox(h)){
                int pid; GetWindowThreadProcessId(h,out pid);
                try{using(var proc=Process.GetProcessById(pid)){
                    if(proc.ProcessName.Equals("Camfrog Video Chat",StringComparison.OrdinalIgnoreCase))hits.Add(h);
                }}catch(ArgumentException){} catch(InvalidOperationException){}
            }
            return true;
        },IntPtr.Zero);
        if(hits.Count!=1)return hits.Count>1?"Keep only one Camfrog color dialog open.":"Open Change Font in Camfrog and leave it open.";
        if(FontBox(hits[0]))return SetFontColor(hits[0],c); return Fill(hits[0],c)?"Check the RGB values in Camfrog and click OK.":"Could not apply the color. Check the RGB values in Camfrog.";
    }
    string file=Path.Combine(Application.StartupPath,"favorieten.txt");
    List<string> fav=new List<string>();
    Color current {get;set;}
    Label info,rgb;
    TextBox hex;
    Panel sample;
    Panel row;
    string[] colors={"2952CC","7C3AED","BC2685","D22642","ED6818","AC7900","168744","00868C","137ACC","202735"};
    T Put<T>(T a,int x,int y,int w,int h,string t) where T:Control{
        a.SetBounds(x,y,w,h);a.Text=t;Controls.Add(a);return a;
    }
    Button Btn(string t,int x,int y,int w,Action action){
        var b=Put(new Button(),x,y,w,36,t);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.White;
        b.Click+=delegate{try{action();}catch(Exception ex){info.Text=ex.Message;}};return b;
    }
    void Swatches(){
        while(row.Controls.Count>0)row.Controls[0].Dispose();int n=0;
        if(fav.Count==0)row.Controls.Add(new Label{Text="Save a color to keep it here.",Width=440,Height=30,ForeColor=Color.SlateGray});foreach(string value in fav){
            string v=value;var b=new Button{Left=n++*46,Width=40,Height=32,BackColor=ColorTranslator.FromHtml("#"+v),FlatStyle=FlatStyle.Flat,AccessibleName="#"+v};
            b.FlatAppearance.BorderSize=0;b.Click+=delegate{SelectColor(b.BackColor);};
            var menu=new ContextMenuStrip();menu.Items.Add("Remove #"+v,null,delegate{Save(v,false);});b.ContextMenuStrip=menu;row.Controls.Add(b);
        }
    }
    void Save(string v,bool add){
        var next=new List<string>(fav);next.Remove(v);
        if(add && next.Count>=10){info.Text="All 10 slots are full. Right-click a favorite to remove it.";return;}
        if(add) next.Add(v);
        try{File.WriteAllLines(file,next);fav=next;Swatches();info.Text="Favorites saved.";}catch(Exception ex){info.Text=ex.Message;}
    }
    static bool Valid(string s){return System.Text.RegularExpressions.Regex.IsMatch(s,@"\A[0-9a-fA-F]{6}\z");}
    void SelectColor(Color c){hex.Text="#"+(c.ToArgb()&0xffffff).ToString("X6");}
    bool CheckColor(){if(Valid(hex.Text.Trim().TrimStart('#')))return true;info.Text="Enter six hex digits, e.g. #2952CC.";return false;}
    void ShowAbout(){
        using(var dialog=new Form()){
            var details=FileVersionInfo.GetVersionInfo(typeof(Palette).Assembly.Location);
            dialog.Text="About Camfrog Color";
            dialog.Font=Font;dialog.ForeColor=ForeColor;dialog.BackColor=BackColor;
            dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
            dialog.MaximizeBox=dialog.MinimizeBox=dialog.ShowInTaskbar=false;
            dialog.StartPosition=FormStartPosition.CenterParent;
            dialog.ClientSize=new Size(390,234);
            for(int i=0;i<colors.Length;i++)
                dialog.Controls.Add(new Panel{Left=i*39,Top=0,Width=39,Height=6,BackColor=ColorTranslator.FromHtml("#"+colors[i])});
            dialog.Controls.Add(new Label{Left=22,Top=23,Width=345,Height=38,Text=details.ProductName,Font=new Font("Segoe UI",17,FontStyle.Bold)});
            dialog.Controls.Add(new Label{Left=24,Top=64,Width=345,Height=26,Text="Version "+details.ProductVersion+"   |   by "+details.CompanyName,ForeColor=Color.FromArgb(41,82,204)});
            dialog.Controls.Add(new Label{Left=24,Top=103,Width=342,Height=72,Text="Choose a custom chat text color and save up to 10 favorites. Open Change Font in Camfrog to apply a color."});
            var close=new Button{Text="Close",Left=266,Top=180,Width=100,Height=35,DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(41,82,204),ForeColor=Color.White};
            close.FlatAppearance.BorderSize=0;
            dialog.Controls.Add(close);dialog.AcceptButton=dialog.CancelButton=close;
            dialog.ShowDialog(this);
        }
    }
    Palette(){
        Text="Camfrog Color by DJRetard";Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(240,244,249);ForeColor=Color.FromArgb(28,40,65);
        ClientSize=new Size(504,358);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Put(new Label(),22,15,182,38,"Camfrog Color").Font=new Font("Segoe UI",17,FontStyle.Bold);
        Put(new Label(),204,25,142,24,"by DJRetard");var pin=Put(new CheckBox(),354,21,140,26,"Always on top");pin.CheckedChanged+=delegate{TopMost=pin.Checked;};pin.Checked=true;
        int n=0;foreach(string value in colors){
            Color c=ColorTranslator.FromHtml("#"+value);var b=Btn("",24+46*n++,64,40,delegate{SelectColor(c);});b.BackColor=c;b.AccessibleName="#"+value;
        }
        sample=Put(new Panel(),24,119,26,25,"");hex=Put(new TextBox(),58,119,84,30,"");hex.MaxLength=7;
        rgb=Put(new Label(),151,121,163,26,"");
        Btn("Choose color...",316,113,162,delegate{using(var d=new ColorDialog{FullOpen=true,Color=current,AnyColor=true})if(d.ShowDialog(this)==DialogResult.OK)SelectColor(d.Color);});
        Put(new Label(),22,169,145,26,"Favorites");
        Btn("+ Save color",316,159,162,delegate{if(CheckColor())Save((current.ToArgb()&0xffffff).ToString("X6"),true);});
        row=Put(new Panel(),24,204,456,34,"");
        info=Put(new Label(),22,298,370,60,"");
        var about=Btn("About",398,301,80,ShowAbout);
        about.ForeColor=Color.FromArgb(41,82,204);
        try{if(File.Exists(file))fav=File.ReadAllLines(file).Where(Valid).Distinct().Take(10).ToList();}catch(Exception ex){info.Text=ex.Message;}
        Swatches();
        var apply=Btn("Apply color to Camfrog",24,252,454,delegate{if(CheckColor())info.Text=ApplyColor(current);});
        apply.BackColor=Color.FromArgb(41,82,204);apply.ForeColor=Color.White;
        hex.TextChanged+=delegate{
            string s=hex.Text.Trim().TrimStart('#');if(!Valid(s)){rgb.Text="Invalid HEX";return;}
            current=ColorTranslator.FromHtml("#"+s);rgb.Text=String.Format("RGB   {0}, {1}, {2}",current.R,current.G,current.B);sample.BackColor=current;
            info.Text="Open Change Font in Camfrog, then apply your color here.";
        };SelectColor(Color.FromArgb(41,82,204));
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        using(var app=new Palette()){
            if(args.Contains("--helper")){IntPtr window=new IntPtr(long.Parse(args[1]));int pid;GetWindowThreadProcessId(window,out pid);if(Process.GetProcessById(pid).ProcessName!=Process.GetCurrentProcess().ProcessName||!FontBox(window))return 4;SetFontColor(window,app.current);return 0;} if(args.Contains("--test")){
                if(app.current.B!=204)return 1;
                using(var d=new FontDialog{ShowColor=true,Color=args.Contains("--extra")?Color.FromArgb(131,112,139):Color.Purple}){
                    var timer=new Timer{Interval=350};bool ok=false;
                    timer.Tick+=delegate{timer.Stop();EnumWindows(delegate(IntPtr h,IntPtr p){
                        int pid;GetWindowThreadProcessId(h,out pid);
                        if(pid==Process.GetCurrentProcess().Id&&FontBox(h)){if(Msg(GetDlgItem(h,0x473),0x146,0,0)!=(args.Contains("--extra")?17:16))Environment.Exit(5);ok=true;var helper=new ProcessStartInfo(Application.ExecutablePath,"--helper "+h.ToInt64()){WindowStyle=ProcessWindowStyle.Hidden};var proc=Process.Start(helper);while(!proc.HasExited){Application.DoEvents();System.Threading.Thread.Sleep(10);}PostMessage(h,273,new IntPtr(1),IntPtr.Zero);}
                        return true;},IntPtr.Zero);if(!ok)Environment.Exit(2);};
                    timer.Start();d.ShowDialog(app);return ok&&d.Color.ToArgb()==app.current.ToArgb()?0:3;
                }
            }
            Application.Run(app);return 0;
        }
    }
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
}






