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
        public Window(){
            ClientSize=new Size(680,474);
            Text="栈扩容 · Stack Expansion";
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;DoubleBuffered=true;BackColor=Glass.Air;
            AutoScaleMode=AutoScaleMode.None;
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            var g=e.Graphics;
            Glass.Background(g,ClientRectangle);
            Glass.Plate(g,new Rectangle(26,103,628,123),24,false);
            Glass.Plate(g,new Rectangle(26,243,628,55),28,true);
            Glass.Plate(g,new Rectangle(26,315,628,75),22,false);
            using(var pen=new Pen(Color.FromArgb(230,232,237)))g.DrawLine(pen,340,125,340,204);
            using(var mint=new SolidBrush(Color.FromArgb(219,244,234)))
            using(var shape=Glass.Shape(new Rectangle(523,48,128,33),16))g.FillPath(mint,shape);
        }
    }
    static Form CreateWindow() {
        var win=new Window();
        Func<string,int,int,int,int,float,bool,Color,Label> label=(s,x,y,w,h,pt,b,c)=>{
            var a=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),BackColor=Color.Transparent,ForeColor=c,Font=new Font("Microsoft YaHei UI",pt,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            win.Controls.Add(a);return a;
        };
        Func<string,int,int,int,int,bool,GlassButton> button=(s,x,y,w,h,b)=>{
            var a=new GlassButton{Text=s,Bounds=new Rectangle(x,y,w,h),Active=b,Font=new Font("Microsoft YaHei UI",15,FontStyle.Bold,GraphicsUnit.Pixel)};
            win.Controls.Add(a);return a;
        };
        label("J U N O    /    N E W   O R I G I N S",32,15,450,21,12,true,Glass.Quiet);
        label("栈扩容",29,38,155,52,38,true,Glass.Ink);
        label("Stack Expansion",164,41,338,50,32,true,Glass.Ink);
        label("●   x64  ·  1.1",538,49,112,31,14,true,Glass.Jade);
        label("当前预留  Current",50,119,264,25,15,true,Glass.Quiet);
        label("目标预留  Target",368,119,253,25,15,true,Glass.Quiet);
        var current=label("—",46,142,273,67,44,true,Glass.Ink);
        var target=label("",364,142,279,67,44,true,Glass.Ink);
        int selected=16;
        var options=new GlassButton[Sizes.Length];
        Action<int> select=n=>{
            selected=n;target.Text=n+" MiB";
            for(int j=0;j<Sizes.Length;j++)options[j].Active=n==Sizes[j];
        };
        for(int j=0;j<Sizes.Length;j++){
            int n=Sizes[j];var tab=button(n.ToString(),34+j*77,251,74,39,false);
            options[j]=tab;tab.AccessibleName=n+" MiB";tab.Click+=delegate{select(n);};
        }
        select(16);
        var file=label("选择游戏程序  ·  SimpleRockets2.exe",47,321,450,32,14,true,Glass.Ink);
        var status=label("请先退出游戏  /  Exit Juno before applying",47,352,457,27,13,false,Glass.Quiet);
        var browse=button("浏览  Browse",504,330,135,46,false);
        var restore=button("还原备份  Restore",26,406,236,49,false);
        var apply=button("备份并应用  Back up & apply".Replace("&","&&"),277,406,377,49,true);
        byte[] data=null;string path="";
        restore.Enabled=apply.Enabled=false;
        Action<string> show=f=>{
            path=f;file.Text=Path.GetFullPath(f);apply.Enabled=restore.Enabled=false;current.Text="—";
            try{
                if(!Game(f))throw new Exception("请选择游戏目录中的 SimpleRockets2.exe");
                data=File.ReadAllBytes(f);
                int n=(int)(BitConverter.ToInt64(data,Offset(data))/MB);
                current.Text=n+" MiB";select(Sizes.Contains(n)?n:16);
                status.Text="请先退出游戏  /  Exit Juno before applying";
                apply.Enabled=true;restore.Enabled=File.Exists(f+".juno-stack.bak");
            }catch(Exception e){status.Text=e.Message;}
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
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(CreateWindow());
    }
}

