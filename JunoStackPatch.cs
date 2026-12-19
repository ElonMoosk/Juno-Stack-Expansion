using System;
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
        if(reserve<MB || reserve>256*MB || reserve%MB!=0 || commit<=0 || commit>reserve)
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
            if(!new int[]{16,32,64,128,256}.Contains(size))throw new Exception("Unsupported size");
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
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        var win=new Form{Text="Juno Stack Patch 1.0",Width=570,Height=215,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
        var file=new TextBox{Left=14,Top=16,Width=415,ReadOnly=true};
        var browse=new Button{Left=435,Top=14,Width=100,Text="浏览 Browse"};
        var status=new Label{Left=14,Top=52,Width=520,Height=42,Text="请选择游戏程序 Select SimpleRockets2.exe"};
        var sizes=new ComboBox{Left=14,Top=111,Width=115,DropDownStyle=ComboBoxStyle.DropDownList};
        foreach(int n in new int[]{16,32,64,128,256})sizes.Items.Add(n+" MiB");
        sizes.SelectedIndex=0;
        var apply=new Button{Left=145,Top=105,Width=185,Height=36,Text="备份并安装 Install",Enabled=false};
        var restore=new Button{Left=345,Top=105,Width=190,Height=36,Text="还原备份 Restore",Enabled=false};
        win.Controls.AddRange(new Control[]{file,browse,status,sizes,apply,restore});
        byte[] data=null;
        Action<string> show=delegate(string path){
            file.Text=path;apply.Enabled=restore.Enabled=false;
            try {
                if(!Game(path))throw new Exception("Select SimpleRockets2.exe");
                data=File.ReadAllBytes(path);
                long current=BitConverter.ToInt64(data,Offset(data))/MB;
                status.Text="当前 Current: "+current+" MiB     请先退出游戏 / Exit Juno before applying";
                sizes.SelectedIndex=Math.Max(0,sizes.Items.IndexOf(current+" MiB"));
                apply.Enabled=true;restore.Enabled=File.Exists(path+".juno-stack.bak");
            }catch(Exception e){status.Text=e.Message;}
        };
        browse.Click+=delegate{using(var dlg=new OpenFileDialog{Filter="Juno|SimpleRockets2.exe"})if(dlg.ShowDialog()==DialogResult.OK)show(dlg.FileName);};
        Action<int> run=delegate(int size){
            try{Change(file.Text,size,data);show(file.Text);MessageBox.Show("验证通过，请重新启动游戏。Verified. Restart Juno.");}
            catch(Exception e){MessageBox.Show(e.Message,"Juno Stack Patch");}
        };
        apply.Click+=delegate{run(int.Parse(sizes.Text.Split(' ')[0]));};
        restore.Click+=delegate{run(0);};
        try{string path=Find();if(path!="")show(path);}catch(Exception e){status.Text=e.Message;}
        Application.Run(win);
    }
}
