using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

namespace Eternal {
    internal sealed class Profile {
        public string Name, Original, Reduced;
        public long OriginalSize, ReducedSize;
        public bool Physical;
        public HashSet<ulong> High, Mid;
        static HashSet<ulong> Keys(string s) => new HashSet<ulong>(
            s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(x=>Convert.ToUInt64(x,16)));
        public static IEnumerable<Profile> Read() {
            using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("profile"));
            while (!reader.EndOfStream) {
                var f=reader.ReadLine().Split(' ');
                yield return new Profile {Name=f[0],Original=f[1],Reduced=f[2],OriginalSize=long.Parse(f[3]),
                    ReducedSize=long.Parse(f[4]),Physical=f[5]=="physical",
                    High=Keys(reader.ReadLine()),Mid=Keys(reader.ReadLine())};
            }
        }
    }

    // Only IDs and sizes are stored in memory. Payloads are copied directly from the game.
    internal sealed class Layout {
        sealed class Entry { public ulong Key; public long At; public int Length; public Block Data; }
        sealed class Block { public long At,Target; public int Length; }
        readonly List<Block> blocks = new List<Block>();
        readonly byte[] header;
        public readonly long Length;
        internal static void Require(bool ok,string context) {
            if(!ok) throw new InvalidDataException(context);
        }
        public Layout(Stream input, Profile spec, int limit, bool fromMedium=false) {
            var r=new BinaryReader(input);
            input.Position=0;
            var head=r.ReadBytes(32);
            string name=spec.Name;
            Require(head.Length==32 && BitConverter.ToUInt64(head,0)==0x61c7f32e29c2a550UL
                && BitConverter.ToInt32(head,28)==3,name);
            int start=BitConverter.ToInt32(head,8),count=BitConverter.ToInt32(head,24);
            Require(count>0 && count<=200000 && start>=40+16*count && start<=16*1024*1024,name);
            var entries=new List<Entry>();
            var all=new HashSet<ulong>();
            var drop=new HashSet<ulong>();
            if(!fromMedium) drop.UnionWith(spec.High);
            if(limit==1024) drop.UnionWith(spec.Mid);
            for(int i=0;i<count;i++){
                var e=new Entry{Key=r.ReadUInt64(),At=16L*r.ReadUInt32(),Length=r.ReadInt32()};
                Require(e.At>=start && e.Length>=0 && e.At+e.Length<=input.Length && all.Add(e.Key),name);
                if(!drop.Contains(e.Key)) entries.Add(e);
                else Require(e.Length>0,name);
            }
            Require(entries.Count>0 && drop.IsSubsetOf(all) && spec.Mid.IsSubsetOf(all)
                && (!fromMedium || !spec.High.Overlaps(all)),name);
            int bytes=start-32-16*count;
            var pre=r.ReadBytes(bytes);
            Require(pre.Length==bytes && BitConverter.ToInt32(pre,4)==bytes,name);
            int groups=BitConverter.ToInt32(pre,0), n=0;
            Require(groups>=0 && groups<=2 && bytes>=8+16*groups,name);
            for(int i=0;i<groups;i++){
                int size=BitConverter.ToInt32(pre,20+16*i);
                Require(BitConverter.ToInt32(pre,16+16*i)==n && size>=0 && size<=count,name);
                n+=size;
            }
            Require(bytes==8+16*groups+8*n,name);
            for(int j=0;j<n;j++){
                ulong id=BitConverter.ToUInt64(pre,8+16*groups+8*j);
                Require(all.Contains(id) && !drop.Contains(id),name);
            }
            // Some archives share the same offset with empty entries. Preserve the alias.
            var byOffset=new Dictionary<long,Block>();
            foreach(var e in entries){
                // v5-v7 emitted one block per ID, v8 retained shared physical addresses.
                if(!byOffset.TryGetValue(e.At,out Block b) || !spec.Physical){
                    b=new Block{At=e.At};
                    byOffset[e.At]=b;
                    blocks.Add(b);
                }
                b.Length=Math.Max(b.Length,e.Length);
                e.Data=b;
            }
            if(spec.Physical) blocks.Sort((a,b)=>a.At.CompareTo(b.At));
            int begin=32+16*entries.Count+pre.Length;
            long pos=begin;
            foreach(var b in blocks){
                Require(b.Length>0,name);
                b.Target=(pos+15)&~15L;
                pos=b.Target+b.Length;
            }
            Length=pos;
            Require(Length<=input.Length && (limit!=1024 || Length==spec.ReducedSize),name);
            using var mem=new MemoryStream();
            using var w=new BinaryWriter(mem);
            w.Write(head);
            mem.Position=8; w.Write(begin);
            mem.Position=24; w.Write(entries.Count);
            mem.Position=32;
            foreach(var e in entries){
                w.Write(e.Key); w.Write(checked((uint)(e.Data.Target/16))); w.Write(e.Length);
            }
            w.Write(pre);
            header=mem.ToArray();
        }

        // The same code emits a file or compares the complete expected byte stream against a staged file.
        public void Transfer(Stream input,Stream output,bool compare,Action<int> advance) {
            byte[] buf=new byte[1024*1024], other=new byte[buf.Length], pad=new byte[16];
            output.Position=0;
            void Emit(byte[] data,int count) {
                if(!compare) output.Write(data,0,count);
                else {
                    int done=0;
                    while(done<count) {
                        int read=output.Read(other,0,Math.Min(count-done,other.Length));
                        Require(read>0,"EOF");
                        int i=0;
                        for(;i+8<=read;i+=8)
                            Require(BitConverter.ToInt64(data,done+i)==BitConverter.ToInt64(other,i),"Mismatch");
                        for(;i<read;i++) Require(data[done+i]==other[i],"Mismatch");
                        done+=read;
                    }
                }
                advance(count);
            }
            Emit(header,header.Length);
            foreach(var b in blocks) {
                int gap=checked((int)(b.Target-output.Position));
                if(gap>0) Emit(pad,gap);
                input.Position=b.At;
                for(int left=b.Length;left>0;) {
                    int got=input.Read(buf,0,Math.Min(buf.Length,left));
                    Require(got>0,"EOF");
                    Emit(buf,got);
                    left-=got;
                }
            }
            Require(output.Length==Length,"Length");
        }
    }
}
