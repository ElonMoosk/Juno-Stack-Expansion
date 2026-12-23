using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Text.RegularExpressions;

class JunoStackPatch {
    const long MB = 1048576;
    static string exe = "SimpleRockets2.exe";
    static int Offset(byte[] b) {
        if (b.Length < 512 || BitConverter.ToUInt16(b,0)!=0x5a4d) throw new Exception("Invalid DOS header");
        int pe=BitConverter.ToInt32(b,60);
        if (pe<64 || pe>b.Length-264 || BitConverter.ToUInt32(b,pe)!=0x4550 ||
            BitConverter.ToUInt16(b,pe+4)!=0x8664 || BitConverter.ToUInt16(b,pe+20)<240 ||
            BitConverter.ToUInt16(b,pe+24)!=0x20b || (BitConverter.ToUInt16(b,pe+22)&0x2002)!=2)
            throw new Exception("Expected Windows x64 PE32+ executable");
        int opt=pe+24;
        if (BitConverter.ToUInt32(b,opt+108)<5 || BitConverter.ToUInt64(b,opt+144)!=0 ||
            BitConverter.ToUInt32(b,opt+64)!=0) throw new Exception("Signed or unsupported PE / 不支持带签名或校验和的版本");
        long reserve=BitConverter.ToInt64(b,opt+72),commit=BitConverter.ToInt64(b,opt+80);
        if(reserve<MB || reserve>2048*MB || reserve%MB!=0 || commit<=0 || commit>reserve)
            throw new Exception("Unexpected stack values");
        return opt+72;
    }
    static bool Game(string f) {
        string dir=Path.GetDirectoryName(f);
        return File.Exists(f) && Path.GetFileName(f).Equals(exe,StringComparison.OrdinalIgnoreCase)
            && Directory.Exists(Path.Combine(dir,"SimpleRockets2_Data")) && File.Exists(Path.Combine(dir,"UnityPlayer.dll"));
    }
    static string Find() {
        string local=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,exe);
        if(Game(local))return local;
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(steam!=null) {
            var roots=new System.Collections.Generic.List<string>{steam};
            string vdf=Path.Combine(steam,"steamapps","libraryfolders.vdf");
            if(File.Exists(vdf))foreach(Match m in Regex.Matches(File.ReadAllText(vdf),@"""path""\s+""([^""]+)"""))
                roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
            foreach(string root in roots) {
                string f=Path.Combine(root,"steamapps","common","SimpleRockets2",exe);
                if(Game(f))return f;
            }
        }
        return "";
    }
    internal static void Change(string path,int size,byte[] before) {
        if(!Game(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new Exception("Select SimpleRockets2.exe in the game directory");
        if(Process.GetProcessesByName("SimpleRockets2").Length>0)throw new Exception("Exit Juno first / 请完全退出游戏");
        if(size!=0&&!Sizes.Contains(size))throw new Exception("Unsupported size");
        int off=Offset(before);
        if(!File.ReadAllBytes(path).SequenceEqual(before))throw new Exception("File changed. Reopen installer.");
        string backup=path+".juno-stack.bak";
        if(!File.Exists(backup)) {
            if(size==0)throw new Exception("No backup / 未找到备份");
            File.Copy(path,backup,false);
            if(!File.ReadAllBytes(backup).SequenceEqual(before))throw new Exception("Backup verification failed");
        }
        byte[] baseline=File.ReadAllBytes(backup);
        if(Offset(baseline)!=off)throw new Exception("Backup mismatch");
        byte[] next=(byte[])baseline.Clone();
        Array.Copy(before,off,next,off,8);
        if(!next.SequenceEqual(before))throw new Exception("Backup mismatch. Archive the old .bak after verifying game update. / 备份不匹配，请确认游戏版本后移走旧备份");
        if(size==0)next=baseline;
        else {
            BitConverter.GetBytes(size*MB).CopyTo(next,off);
        }
        if(next.SequenceEqual(before))return;
        string tmp=path+"."+Guid.NewGuid().ToString("N"),undo=tmp+".undo";
        try {
            File.WriteAllBytes(tmp,next);
            if(!File.ReadAllBytes(tmp).SequenceEqual(next)||!File.ReadAllBytes(path).SequenceEqual(before))throw new Exception("Verification failed");
            File.Replace(tmp,path,undo);
            try {
                if(!File.ReadAllBytes(path).SequenceEqual(next)||!File.ReadAllBytes(undo).SequenceEqual(before))throw new Exception("Readback failed");
            } catch { File.Replace(undo,path,null);throw; }
            File.Delete(undo);
        } finally { if(File.Exists(tmp))File.Delete(tmp); }
    }
    static readonly int[] Sizes={16,32,64,128,256,512,1024,2048};
    class Window : Form {
        public readonly float factor;
        public Rectangle Box(int x,int y,int w,int h){
            return Rectangle.Round(new RectangleF(x*factor,y*factor,w*factor,h*factor));
        }
        public Window(float scale=0){
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            using(var g=Graphics.FromHwnd(IntPtr.Zero)){
                float desired=scale>0?scale:g.DpiX/96f;
                factor=Math.Min(desired,Math.Min((area.Width-32)/680f,(area.Height-SystemInformation.CaptionHeight-32)/680f));
            }
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            ClientSize=Box(0,0,680,680).Size;
            Text="栈扩容 · Stack Expansion";
            StartPosition=FormStartPosition.Manual;Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
            MaximizeBox=false;DoubleBuffered=true;BackColor=Glass.Air;
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            var g=e.Graphics;
            var saved=g.Save();
            g.ScaleTransform(factor,factor);
            Glass.Background(g,new Rectangle(0,0,681,681));
            Glass.Plate(g,new Rectangle(26,109,628,144),24,false);
            Glass.Plate(g,new Rectangle(26,313,628,61),28,true);
            Glass.Plate(g,new Rectangle(26,398,628,177),22,false);
            using(var pen=new Pen(Color.FromArgb(230,232,237)))g.DrawLine(pen,340,134,340,228);
            using(var mint=new SolidBrush(Color.FromArgb(219,244,234)))
            using(var shape=Glass.Shape(new Rectangle(523,48,128,33),16))g.FillPath(mint,shape);
            g.Restore(saved);
        }
    }
    internal static Form CreateWindow(float scale=0) {
        var win=new Window(scale);
        Func<string,int,int,int,int,float,bool,Color,Label> label=(s,x,y,w,h,pt,b,c)=>{
            var a=new Label{Text=s,Bounds=win.Box(x,y,w,h),BackColor=Color.Transparent,ForeColor=c,Font=new Font("Microsoft YaHei UI",pt*win.factor,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            win.Controls.Add(a);return a;
        };
        Func<string,int,int,int,int,bool,GlassButton> button=(s,x,y,w,h,b)=>{
            var a=new GlassButton{Text=s,Bounds=win.Box(x,y,w,h),Active=b,Font=new Font("Microsoft YaHei UI",14*win.factor,FontStyle.Bold,GraphicsUnit.Pixel)};
            win.Controls.Add(a);return a;
        };
        label("J U N O    /    N E W   O R I G I N S",32,15,450,21,12,true,Glass.Quiet);
        label("栈扩容",29,38,137,52,32,true,Glass.Ink);
        label("Stack Expansion",167,41,338,50,28,true,Glass.Ink);
        label("●  x64 · 1.1.2",533,49,116,31,13,true,Glass.Jade);
        label("当前预留  Current",50,131,264,25,15,true,Glass.Quiet);
        label("目标预留  Target",368,131,253,25,15,true,Glass.Quiet);
        var current=label("—",46,160,273,67,40,true,Glass.Ink);
        var target=label("",364,160,279,67,40,true,Glass.Ink);
        int selected=16;long? loaded=null;GlassButton apply=null;
        var options=new GlassButton[Sizes.Length];
        Action<int> select=n=>{
            selected=n;target.Text=n+" MiB";
            if(apply!=null)apply.Enabled=loaded.HasValue && loaded.Value!=n*MB;
            for(int j=0;j<Sizes.Length;j++)options[j].Active=n==Sizes[j];
        };
        for(int j=0;j<Sizes.Length;j++){
            int n=Sizes[j];var tab=button(n.ToString(),33+j*77,321,75,45,false);
            options[j]=tab;tab.AccessibleName=n+" MiB";tab.IsOption=true;tab.Click+=delegate{select(n);};
        }
        select(16);
        label("栈预留大小  /  Stack size (MiB)",35,270,560,31,16,true,Glass.Quiet);
        label("游戏程序  /  Game executable",49,415,427,35,16,true,Glass.Quiet);
        var file=label("选择游戏程序  ·  SimpleRockets2.exe",49,459,582,64,15,true,Glass.Ink);
        file.AutoEllipsis=true;
        file.TextAlign=ContentAlignment.MiddleLeft;
        var tip=new ToolTip{AutoPopDelay=20000};
        win.Disposed+=delegate{tip.Dispose();};
        file.Cursor=Cursors.Hand;
        file.Click+=delegate{if(file.Tag!=null)MessageBox.Show(win,(string)file.Tag,win.Text);};
        var status=label("请选择游戏程序  /  Select the game executable",49,523,585,44,14,false,Glass.Quiet);
        status.TextChanged+=delegate{tip.SetToolTip(status,status.Text);};
        var browse=button("浏览  Browse",494,413,140,41,false);
        var restore=button("还原备份  Restore",26,602,236,53,false);
        apply=button("备份并应用  Back up & apply".Replace("&","&&"),277,602,377,53,true);
        byte[] data=null;string path="";
        restore.Enabled=apply.Enabled=false;
        Action<string> show=f=>{
            path=f;
            var full=Path.GetFullPath(f);
            file.Tag=full;tip.SetToolTip(file,full);
            string folder=Path.GetDirectoryName(full).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            int ncut=0;
            while(ncut<folder.Length && TextRenderer.MeasureText((ncut>0?"…":"")+folder.Substring(ncut),file.Font).Width>file.Width-10)ncut++;
            file.Text=(ncut>0?"…":"")+folder.Substring(ncut)+Environment.NewLine+Path.GetFileName(full);
            loaded=null;apply.Enabled=restore.Enabled=false;current.Text="—";
            try{
                if(!Game(f))throw new Exception("请选择游戏目录中的 SimpleRockets2.exe");
                data=File.ReadAllBytes(f);
                long bytes=BitConverter.ToInt64(data,Offset(data));int n=(int)(bytes/MB);
                loaded=bytes;current.Text=((double)bytes/MB).ToString("0.##")+" MiB";select(Sizes.Contains(n)?n:16);
                status.Text=selected*MB==bytes?"当前值与目标相同  /  Already set":"请先退出游戏  /  Exit Juno before applying";
                restore.Enabled=File.Exists(f+".juno-stack.bak");
            }catch(Exception e){status.Text=e.Message;}
        };
        target.TextChanged+=delegate{
            if(loaded.HasValue)status.Text=selected*MB==loaded.Value?"当前值与目标相同  /  Already set":"请先退出游戏  /  Exit Juno before applying";
        };
        browse.Click+=delegate{using(var dlg=new OpenFileDialog{Filter="Juno|SimpleRockets2.exe"})if(dlg.ShowDialog(win)==DialogResult.OK)show(dlg.FileName);};
        Action<int> run=size=>{
            try{Change(path,size,data);show(path);MessageBox.Show(win,"验证通过，请重新启动游戏。Verified. Restart Juno.",win.Text);}
            catch(Exception e){MessageBox.Show(win,e.Message,win.Text);}
        };
        apply.Click+=delegate{run(selected);};restore.Click+=delegate{run(0);};
        try{string found=Find();if(found!="")show(found);}catch(Exception e){status.Text=e.Message;}
        return win;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [STAThread] static void Main() {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(CreateWindow());
    }
}

