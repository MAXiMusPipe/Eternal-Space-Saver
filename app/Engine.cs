using Microsoft.Win32;
using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading;

namespace Eternal {
    internal static class Steam {
        public const string Build="25216728";
        public const string IntroHash="36399ef3f168c21ed0b9083d1162a4abdb859bba2940344df4d6a33886401734";
        public static string Intro(string root)=> Path.Combine(root,@"base\video\boot_sequence\Boot_Sequence.bk2");
        public static string Manifest(string root)=>Path.GetFullPath(Path.Combine(root,@"..\..\appmanifest_782330.acf"));
        static string Field(string data,string field) => Regex.Match(data,"\""+field+"\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase).Groups[1].Value;
        public static bool LooksLikeGame(string root)=>File.Exists(Path.Combine(root,"DOOMEternalx64vk.exe")) && File.Exists(Manifest(root));
        public static IEnumerable<string> Find() {
            var folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var path in new[]{ Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string,
                Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")}) {
                if(string.IsNullOrEmpty(path)) continue;
                folders.Add(Path.GetFullPath(path));
                try {
                    string vdf=File.ReadAllText(Path.Combine(path,@"steamapps\libraryfolders.vdf"));
                    foreach(Match m in Regex.Matches(vdf,"\"path\"\\s+\"([^\"]+)\""))
                        folders.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
            foreach(string f in folders) {
                string root=Path.Combine(f,@"steamapps\common\DOOMEternal");
                if(LooksLikeGame(root)) yield return root;
            }
        }
        public static bool Pending(string root) {
            if(!LooksLikeGame(root)) return false;
            var m=File.ReadAllText(Manifest(root));
            return Field(m,"appid")=="782330" && int.TryParse(Field(m,"StateFlags"),out int flags)
                && (flags & ~8192)!=4;
        }
        public static void Check(string root,bool write) {
            Layout.Require(LooksLikeGame(root),"DOOMEternalx64vk.exe / appmanifest_782330.acf");
            string m=File.ReadAllText(Manifest(root));
            Layout.Require(Field(m,"appid")=="782330" && Field(m,"buildid")==Build &&
                Field(m,"installdir").Equals(new DirectoryInfo(root).Name,StringComparison.OrdinalIgnoreCase),"Steam Build ID: "+Field(m,"buildid")+" ≠ "+Build);
            if(write) {
                Layout.Require(Field(m,"StateFlags")=="4","Steam: "+Field(m,"StateFlags"));
                foreach(string p in new[]{"DOOMEternalx64vk","idTechLauncher"})
                    if(Process.GetProcessesByName(p).Length!=0) throw new IOException(p+".exe");
            }
        }
        public static void Plain(string path) {
            Layout.Require((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,path);
        }
    }

    internal sealed class Job {
        public string PathName,Expected;
        public Profile Spec;
        public Layout Plan;
        public long Size;
        public int Current;
        public long Saved=>Plan==null ? 0 : Size-Plan.Length;
    }
    internal sealed class Engine {
        public readonly List<Job> Jobs=new List<Job>();
        public string Root;
        public long IntroSize,Total;
        public int Limit;
        public bool Remove;
        public long Savings=>Jobs.Sum(x=>x.Saved)+(Remove?IntroSize:0);
        public long Need=>Jobs.Where(x=>x.Plan!=null).Select(x=>x.Plan.Length).DefaultIfEmpty().Max();
        public long Work(bool audit)=>Jobs.Where(x=>audit||x.Plan!=null).Sum(x=>x.Size+(audit?0:x.Plan.Length*(Limit==1024?2:3)))+IntroSize;
        public static string Hash(Stream s,Action<int> tick) {
            using var sha=new SHA256Cng();
            byte[] buf=new byte[1024*1024];
            s.Position=0;
            int n;
            while((n=s.Read(buf,0,buf.Length))>0) {
                sha.TransformBlock(buf,0,n,null,0);
                tick(n);
            }
            sha.TransformFinalBlock(buf,0,0);
            return BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
        }
        // Only the hash of a verified 2048 output is persisted, never any original payloads.
        static string Receipt(Profile spec,string folder="EternalSpaceSaver")=>Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),folder,spec.Original+".2048");
        public static Job Inspect(Profile spec,string path,int limit) {
            Steam.Plain(path);
            using var s=File.OpenRead(path);
            var job=new Job{Spec=spec,PathName=path,Size=s.Length};
            if(s.Length==spec.ReducedSize) {
                job.Expected=spec.Reduced;
                job.Current=1024;
                return job;
            }
            if(s.Length==spec.OriginalSize) job.Expected=spec.Original;
            else {
                var file=Receipt(spec);
                if(!File.Exists(file)) file=Receipt(spec,"EternalOptimizer");
                Layout.Require(File.Exists(file),spec.Name);
                var fields=File.ReadAllLines(file);
                Layout.Require(fields.Length==2 && fields[0]==s.Length.ToString() && fields[1].Length==64,spec.Name);
                job.Expected=fields[1]; job.Current=2048;
            }
            if(limit>0 && (job.Current==0 || job.Current>limit) && (limit==1024 || spec.High.Count>0)) {
                job.Plan=new Layout(s,spec,limit,job.Current==2048);
                Layout.Require(job.Saved>0,spec.Name);
            }
            return job;
        }
        static long FolderBytes(string folder) {
            long bytes=0;
            foreach(var item in new DirectoryInfo(folder).EnumerateFileSystemInfos()) {
                if((item.Attributes&FileAttributes.ReparsePoint)!=0) continue;
                bytes+=item is FileInfo f? f.Length:FolderBytes(item.FullName);
            }
            return bytes;
        }
        public static Engine Scan(string root,int limit,bool remove) {
            Steam.Check(root,false);
            Steam.Plain(root); Steam.Plain(Path.Combine(root,"base"));
            var e=new Engine{Root=root,Limit=limit,Remove=remove,Total=FolderBytes(root)};
            var intro=Steam.Intro(root);
            if(File.Exists(intro)) e.IntroSize=new FileInfo(intro).Length;
            if(limit!=0) foreach(var spec in Profile.Read())
                e.Jobs.Add(Inspect(spec,Path.Combine(root,"base",spec.Name),limit));
            return e;
        }
        internal static void ProcessJob(Job j,int limit,bool audit,Action<int> tick,Action guard) {
            string tmp=j.PathName+"."+Guid.NewGuid().ToString("N")+".tmp";
            bool owned=false;
            try {
                Steam.Plain(j.PathName);
                using(var input=File.OpenRead(j.PathName)) {
                    Layout.Require(input.Length==j.Size && Hash(input,tick)==j.Expected,j.Spec.Name+" / SHA-256");
                    if(audit || j.Plan==null) return;
                    guard();
                    if(new DriveInfo(Path.GetPathRoot(tmp)).AvailableFreeSpace<j.Plan.Length+(64L<<20))
                        throw new IOException("Free space / Свободное место");
                    using var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,131072);
                    owned=true;
                    j.Plan.Transfer(input,output,false,tick);
                    output.Flush(true);
                    if(limit==2048) j.Plan.Transfer(input,output,true,tick);
                    string result=Hash(output,tick);
                    if(limit==1024) Layout.Require(result==j.Spec.Reduced,j.Spec.Name+" / 1024 SHA-256");
                    else {
                        string file=Receipt(j.Spec);
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        File.WriteAllLines(file,new[]{output.Length.ToString(),result});
                    }
                }
                guard();
                File.Replace(tmp,j.PathName,null);
                owned=false;
            } finally { if(owned) File.Delete(tmp); }
        }
        public void Run(bool audit,Action<string,long> progress,CancellationToken token) {
            long done=0;
            string name="";
            void Guard(){token.ThrowIfCancellationRequested();Steam.Check(Root,!audit);}
            void Tick(int n) {token.ThrowIfCancellationRequested();done+=n;progress(name,done);}
            Guard();
            foreach(var j in Jobs) {
                if(!audit && j.Plan==null) continue;
                name=j.Spec.Name;
                Guard();
                ProcessJob(j,Limit,audit,Tick,Guard);
            }
            if(IntroSize>0 && (audit||Remove)) {
                string file=Steam.Intro(Root);
                name=Path.GetFileName(file);
                Steam.Plain(Path.GetDirectoryName(Path.GetDirectoryName(file)));
                Steam.Plain(Path.GetDirectoryName(file));
                Steam.Plain(file);
                using(var s=File.OpenRead(file)) Layout.Require(Hash(s,Tick)==Steam.IntroHash,name);
                if(!audit) { Guard(); File.Delete(file); }
            }
        }
    }
}
