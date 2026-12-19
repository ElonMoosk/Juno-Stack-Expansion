using System;
using System.IO;
using System.Linq;
class Tests {
 static void Main(string[] args) {
  string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  string path=Path.Combine(dir,"SimpleRockets2.exe");
  Directory.CreateDirectory(Path.Combine(dir,"SimpleRockets2_Data"));
  File.WriteAllBytes(Path.Combine(dir,"UnityPlayer.dll"),new byte[0]);
  byte[] orig=File.ReadAllBytes(args[0]);
  File.WriteAllBytes(path,orig);
  int offset=BitConverter.ToInt32(orig,60)+96;
  foreach(int n in new int[]{16,32,64,128,256,512,1024,2048,2048,16,0}) {
   JunoStackPatch.Change(path,n,File.ReadAllBytes(path));
   var expected=(byte[])orig.Clone();
   if(n>0)BitConverter.GetBytes(n*1048576L).CopyTo(expected,offset);
   if(!expected.SequenceEqual(File.ReadAllBytes(path)))throw new Exception("Mismatch");
   Console.WriteLine("Verified "+n);
  }
  foreach(int size in new int[]{-1,1,2049,4096}) {
   bool fail=false;
   try{JunoStackPatch.Change(path,size,orig);}catch(Exception e){fail=e.Message=="Unsupported size";}
   if(!fail||!File.ReadAllBytes(path).SequenceEqual(orig))throw new Exception("Size validation failed");
  }
  foreach(int pos in new int[]{0,offset-32,offset+72,orig.Length-1}) {
   var bad=(byte[])orig.Clone();bad[pos]^=1;File.WriteAllBytes(path,bad);
   bool refused=false;
   try{JunoStackPatch.Change(path,16,bad);}catch(Exception e){Console.WriteLine(e.Message);refused=true;}
   if(!refused||!bad.SequenceEqual(File.ReadAllBytes(path)))throw new Exception("Unexpected write");
  }
  File.Delete(path);File.Delete(path+".juno-stack.bak");File.Delete(Path.Combine(dir,"UnityPlayer.dll"));
  Directory.Delete(Path.Combine(dir,"SimpleRockets2_Data"));Directory.Delete(dir);
 }
}
