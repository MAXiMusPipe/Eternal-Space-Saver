using Eternal;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
class Tests {
    static void Expect(bool b) { if(!b) throw new Exception("Assertion failed"); }
    static void Reject(Action action) {
        try { action(); } catch(InvalidDataException) {return;}
        throw new Exception("Expected rejection");
    }
    static byte[] Fixture(int limit) {
        // Shared zero-length alias, a prefetched key, physical order differing from index order.
        var keys=new ulong[]{10,11,12,13,14}.Where(k=> k>=12 || (k==10?limit>2048:limit>1024)).ToArray();
        int start=32+keys.Length*16+32;
        using var ms=new MemoryStream();
        using var b=new BinaryWriter(ms);
        b.Write(0x61c7f32e29c2a550UL);b.Write(start);b.Write(new byte[12]);b.Write(keys.Length);b.Write(3);
        foreach(var k in keys) {
            b.Write(k);
            b.Write(start/16+(k>=13?0:k==12?1:k==11?2:3));
            b.Write(k==13?0:5);
        }
        b.Write(1);b.Write(32);b.Write(42L);b.Write(0);b.Write(1);b.Write(14L);
        for(int j=0;j<keys.Length-1;j++){
            if(j>0) b.Write(new byte[11]);
            b.Write((byte)j);b.Write(1234);
        }
        return ms.ToArray();
    }
    static string Hash(byte[] bytes)=>Engine.Hash(new MemoryStream(bytes),_=>{});
    static void Unit(){
        var a=Fixture(4096);var b=Fixture(2048);var c=Fixture(1024);
        var p=new Profile{Name="fixture",High=new System.Collections.Generic.HashSet<ulong>{10},
            Mid=new System.Collections.Generic.HashSet<ulong>{11},Physical=true,Original=Hash(a),Reduced=Hash(c),OriginalSize=a.Length,ReducedSize=c.Length};
        foreach(int limit in new[]{1024,2048}) {
            var input=new MemoryStream(a);var output=new MemoryStream();
            var lay=new Layout(input,p,limit);
            lay.Transfer(input,output,false,_=>{});
            Expect(output.ToArray().SequenceEqual(limit==1024?c:b));
            lay.Transfer(input,output,true,_=>{});
            output.Position=0;output.WriteByte(7);
            Reject(()=>lay.Transfer(input,output,true,_=>{}));
        }
        var bad=(byte[])a.Clone();bad[32+5*16+24]=10;
        Reject(()=>new Layout(new MemoryStream(bad),p,1024));
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"fixture.streamdb");
        try {
            File.WriteAllBytes(path,a);
            var job=Engine.Inspect(p,path,1024);
            try {Engine.ProcessJob(job,1024,false,n=>{if(n==5)throw new OperationCanceledException();},()=>{});}
            catch(OperationCanceledException){}
            Expect(File.ReadAllBytes(path).SequenceEqual(a) && Directory.GetFiles(dir).Length==1);
            File.WriteAllBytes(path,bad);
            Reject(()=>Engine.ProcessJob(job,1024,false,n=>{},()=>{}));
            File.WriteAllBytes(path,a);
            Engine.ProcessJob(job,1024,false,n=>{},()=>{});
            Expect(File.ReadAllBytes(path).SequenceEqual(c) && Engine.Inspect(p,path,1024).Saved==0);
        } finally {File.Delete(path);Directory.Delete(dir);}
        Console.WriteLine("Synthetic archives OK");
    }
    static void Main(string[] args) {
        try { Run(args); } catch(Exception e) { Console.Error.WriteLine(e); Environment.ExitCode=1; }
    }
    static void Run(string[] args) {
        Unit();
        var profiles=Profile.Read().ToList();
        Expect(profiles.Count==25 && profiles.Sum(x=>x.High.Count+x.Mid.Count)==13891);
        if(args.Contains("--reference")){
            // Optional local fixture from the control run. No game files are shipped.
            var p=profiles.First();
            using var input=File.OpenRead(Path.Combine("control-v3",p.Name));
            using var medium=new MemoryStream();
            using var small=new MemoryStream();
            var m=new Layout(input,p,2048);
            m.Transfer(input,medium,false,_=>{});
            m.Transfer(input,medium,true,_=>{});
            new Layout(medium,p,1024,true).Transfer(medium,small,false,_=>{});
            Expect(Engine.Hash(small,_=>{})==p.Reduced);
            using var direct=new MemoryStream();
            new Layout(input,p,1024).Transfer(input,direct,false,_=>{});
            Expect(Engine.Hash(direct,_=>{})==p.Reduced);
            Console.WriteLine("Reference 2048 -> 1024 and direct 1024 OK");
        }
        if(args.Contains("--audit")){
            var root=Steam.Find().First();
            Console.WriteLine(root);
            var engine=Engine.Scan(root,1024,true);
            Console.WriteLine("Size {0}  Delta {1}  Archives {2}",engine.Total,engine.Savings,engine.Jobs.Count);
            engine.Run(true,(s,n)=>{},CancellationToken.None);
            Console.WriteLine("Read-only SHA-256 audit OK");
        }
    }
}
