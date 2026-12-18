using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace DaveMapSetup
{
    public static class Engine
    {
        public const string Archive = "BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip";
        const string Url = "https://builds.bepinex.dev/projects/bepinex_be/793/" +
            "BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip";
        const string ArchiveHash = "5B63D7D0E92A2448CCD13B738FF95FF1CC1026C6D718555D4DF8E6C824953AC4";
        const string MetadataHash = "5AC883B09AE80F26BF426FD5C621E74EE65129D005918123E479EBFCD29F42C4";
        const string Previous = "E7F2FB97086D2DCE4E47A6C1C87EE6623F446933FAE784D0663AF66C04A346FD";
        const string Folder = @"BepInEx\plugins\DaveMap\";
        const string Plugin = Folder + "DaveMap.IL2CPP.dll";
        const string Config = @"BepInEx\config\com.davediver.maponly.cfg";
        const string Loader = @"BepInEx\core\BepInEx.Unity.IL2CPP.dll";
        static readonly string[] Notes = { "DaveMap-LICENSE.txt", "DaveMap-NOTICE.md" };
        static readonly byte[] Payload = Resource("DaveMap.IL2CPP.dll");
        static readonly string PluginHash = Hash(Payload);

        static byte[] Resource(string name)
        {
            using (var src = typeof(Engine).Assembly.GetManifestResourceStream(name))
            using (var buf = new MemoryStream())
            {
                if (src == null) throw new InvalidDataException("安装包内容不完整。");
                src.CopyTo(buf);
                return buf.ToArray();
            }
        }

        static string Hash(Stream data)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }
        static string Hash(byte[] data) { using (var s = new MemoryStream(data, false)) return Hash(s); }
        static string FileHash(string file) { using (var s = File.OpenRead(file)) return Hash(s); }

        static string Root(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) throw new IOException("请选择 DaveTheDiver.exe 所在的游戏目录。");
            string p = Path.GetFullPath(path.Trim().Trim('"'));
            if (String.Equals(Path.GetFileName(p), "DaveTheDiver.exe", StringComparison.OrdinalIgnoreCase))
                p = Path.GetDirectoryName(p);
            if (!Directory.Exists(p) || !File.Exists(Path.Combine(p, "DaveTheDiver.exe")))
                throw new IOException("未找到 DaveTheDiver.exe，请选择游戏主程序。");
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("请选择游戏实际所在的文件夹。");
            return p.TrimEnd('\\') + "\\";
        }

        // Refuse unexpected paths, including directory junctions below the game folder.
        static string Safe(string root, string rel)
        {
            var result = Path.GetFullPath(Path.Combine(root, rel));
            if (!result.StartsWith(root, StringComparison.OrdinalIgnoreCase) || rel.Contains(":") || Path.IsPathRooted(rel))
                throw new InvalidDataException("文件路径无效。");
            for (string part = result; part.Length > root.Length; part = Path.GetDirectoryName(part))
            {
                try {
                    if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("目标包含重定向路径，已停止操作。");
                } catch (FileNotFoundException) { } catch (DirectoryNotFoundException) { }
            }
            return result;
        }

        static bool Is64(string file)
        {
            if (!File.Exists(file)) return false;
            using (var r = new BinaryReader(File.OpenRead(file)))
            {
                if (r.BaseStream.Length < 128 || r.ReadUInt16() != 0x5a4d) return false;
                r.BaseStream.Position = 60;
                var offset = r.ReadInt32();
                if (offset < 64 || offset > r.BaseStream.Length - 6) return false;
                r.BaseStream.Position = offset;
                return r.ReadUInt32() == 0x4550 && r.ReadUInt16() == 0x8664;
            }
        }

        static void GameCheck(string root)
        {
            var meta = Safe(root, @"DaveTheDiver_Data\il2cpp_data\Metadata\global-metadata.dat");
            if (File.Exists(Safe(root, @"DaveTheDiver_Data\Managed\Assembly-CSharp.dll")) ||
                Directory.Exists(Safe(root, "MonoBleedingEdge")))
                throw new IOException("这是 Unity Mono 版。请使用对应的 Mono 插件。");
            if (!File.Exists(meta) || !File.Exists(Safe(root,"GameAssembly.dll")))
                throw new IOException("缺少 IL2CPP 文件，请检查是否为游戏 v1.0.6.2132。");
            foreach (string name in new[] {"DaveTheDiver.exe","GameAssembly.dll","UnityPlayer.dll"})
                if (!Is64(Safe(root, name))) throw new IOException("需要完整的 Windows x64 游戏文件。");
            if (FileHash(meta) != MetadataHash)
                throw new IOException("游戏元数据和 v1.0.6.2132 不匹配。为避免冲突，未安装。");
        }

        static void RequireClosed()
        {
            var running = Process.GetProcessesByName("DaveTheDiver");
            foreach (var p in running) p.Dispose();
            if (running.Length > 0) throw new IOException("请先退出《潜水员戴夫》，再试一次。");
        }

        static bool LoaderPresent(string root)
        {
            if (!File.Exists(Safe(root, Loader)))
            {
                foreach (string name in new[] {"BepInEx","dotnet","winhttp.dll","doorstop_config.ini",".doorstop_version","MelonLoader"})
                    if (Directory.Exists(Safe(root, name)) || File.Exists(Safe(root, name)))
                        throw new IOException("检测到其他加载器或残留文件 " + name + "，不会覆盖。请先检查现有安装。");
                return false;
            }
            var checks = new Dictionary<string,string> {
                { Loader, "BD556379B6AD83F5FDC57B768776C1138BAD45EEF491D18F832806D5F1FFECAE" },
                { @"BepInEx\core\BepInEx.Core.dll", "A81868A4ADB94DB733A1EB08FAAEF1C6E0E209495BA85239354E88B5A4794323" },
                { "winhttp.dll", "0F39399EBA05DEA9419781187AE2A6B0555AFCDF1859F1319B6213BE7729013B" },
                { @"dotnet\coreclr.dll", "04377968C540F704AAE92ECB0EC9BBFD5FDDFE226DFCA30AA3EEB52006A44FD8" }
            };
            foreach(var pair in checks) {
                var path = Safe(root, pair.Key);
                if(!File.Exists(path) || FileHash(path) != pair.Value)
                    throw new IOException("现有加载器与 BepInEx 6 IL2CPP x64 #793 不匹配，未覆盖。");
            }
            string cfg = File.ReadAllText(Safe(root, "doorstop_config.ini"));
            if (!Regex.IsMatch(cfg, @"(?im)^[ \t]*enabled\s*=\s*true\s*$") ||
                !Regex.IsMatch(cfg.Replace('/','\\'), @"(?im)^[ \t]*target_assembly\s*=\s*BepInEx\\core\\BepInEx\.Unity\.IL2CPP\.dll\s*$"))
                throw new IOException("现有 Doorstop 已停用或指向其他加载器，请检查配置。");
            return true;
        }

        static string Existing(string root)
        {
            string f = Safe(root, Plugin);
            if (!File.Exists(f)) return "";
            string h = FileHash(f);
            if (h != Previous && h != PluginHash)
                throw new IOException("现有地图插件来自其他版本或已修改。请先手动备份移走，安装器将保留原文件。");
            return h;
        }

        public static bool IsCurrent(string path) { return Existing(Root(path)) == PluginHash; }

        public static bool CanRemove(string path)
        {
            try { return Existing(Root(path)) != ""; } catch { return false; }
        }

        public static string Check(string path)
        {
            string root = Root(path);
            GameCheck(root);
            bool hasLoader = LoaderPresent(root);
            string old = Existing(root);
            if (old == PluginHash) return "地图插件已安装，可直接开始游戏。";
            if (old == Previous) return "已安装早期适配版，可更新到公开版。";
            return hasLoader ? "已检测到兼容的 BepInEx，可直接安装。" : "首次安装将准备 BepInEx 6 IL2CPP x64。";
        }

        static byte[] GetLoader(string packageDirectory, Action<string> report)
        {
            var file = Path.Combine(packageDirectory, Archive);
            byte[] data;
            if (File.Exists(file)) {
                report("正在校验本地 BepInEx 压缩包…");
                if (new FileInfo(file).Length != 34339235) throw new InvalidDataException("本地 BepInEx 压缩包大小不正确。");
                data = File.ReadAllBytes(file);
            } else {
                report("正在从 builds.bepinex.dev 下载前置组件（约 33 MB）…");
                using (var client = new WebClient()) {
                    client.Headers[HttpRequestHeader.UserAgent] = "DaveMap-IL2CPP/1.4.3.1";
                    try { data = client.DownloadData(Url); } catch (WebException e) {
                        throw new IOException("下载失败。可将官方 #793 压缩包放到安装器旁边再试。\n" + e.Message);
                    }
                }
            }
            if (Hash(data) != ArchiveHash) throw new InvalidDataException("前置组件 SHA-256 校验失败，已取消安装。");
            return data;
        }

        // Only files that we created in this transaction may be rolled back.
        sealed class Changes : IDisposable
        {
            readonly string RootDir;
            readonly List<string> Created = new List<string>();
            readonly List<string> Folders = new List<string>();
            internal bool Complete;
            internal Changes(string root) { RootDir = root; }
            internal void NewFile(string rel, Stream input)
            {
                var file = Safe(RootDir, rel);
                var path = Path.GetDirectoryName(file);
                var todo = new Stack<string>();
                while(!Directory.Exists(path)) { todo.Push(path); path=Path.GetDirectoryName(path); }
                foreach(var dir in todo) { Directory.CreateDirectory(dir); Folders.Add(dir); }
                using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    Created.Add(file);
                    input.CopyTo(stream);
                }
            }
            internal void NewFile(string rel, byte[] data) { using(var mem = new MemoryStream(data)) NewFile(rel,mem); }
            public void Dispose()
            {
                if(Complete) return;
                Created.Reverse();
                Folders.Reverse();
                foreach(var path in Created) try { File.Delete(path); } catch (IOException) { } catch(UnauthorizedAccessException) { }
                foreach(var path in Folders) try { Directory.Delete(path,false); } catch (IOException) { } catch(UnauthorizedAccessException) { }
            }
        }

        public static void Install(string path, string packageDirectory, Action<string> progress)
        {
            var report = progress ?? delegate(string s) {};
            RequireClosed();
            var root = Root(path);
            report("正在核对游戏版本与加载器…");
            GameCheck(root);
            string old = Existing(root);
            bool installed = LoaderPresent(root);
            byte[] loader = installed ? null : GetLoader(packageDirectory,report);
            RequireClosed();
            report("正在安装地图插件…");
            using(var changes = new Changes(root)) {
                if (!installed) {
                    if(LoaderPresent(root)) throw new IOException("目录有变化，请重新检查。");
                    using(var zip = new ZipArchive(new MemoryStream(loader),ZipArchiveMode.Read)) {
                        foreach (var entry in zip.Entries) {
                            if (entry.Name.Length == 0 || entry.FullName == "changelog.txt") continue;
                            using(var entryStream=entry.Open()) changes.NewFile(entry.FullName,entryStream);
                        }
                    }
                    changes.NewFile(@"BepInEx\config\BepInEx.cfg", System.Text.Encoding.ASCII.GetBytes("[Logging.Console]\r\nEnabled = false\r\n"));
                    if (!LoaderPresent(root)) throw new IOException("前置组件校验失败。");
                }
                Safe(root, Config);
                foreach (var name in Notes)
                    if (!File.Exists(Safe(root, Folder+name))) changes.NewFile(Folder+name,Resource(name));
                if (old != PluginHash) {
                    string temp = Folder + Guid.NewGuid().ToString("N") + ".tmp";
                    changes.NewFile(temp,Payload);
                    string src = Safe(root,temp), dest = Safe(root,Plugin);
                    if (FileHash(src) != PluginHash || old != Existing(root)) throw new IOException("插件文件有变化。");
                    if (old == Previous) {
                        string backup = Safe(root, Folder + "DaveMap.IL2CPP.dll.previous");
                        if (File.Exists(backup)) throw new IOException("已存在上一版备份，请检查后再更新。");
                        File.Replace(src,dest,backup);
                    } else File.Move(src,dest);
                }
                changes.Complete=true;
            }
            report("安装完成。进入潜水区域后按 M 展开地图。");
        }

        public static void Uninstall(string path)
        {
            RequireClosed();
            string root = Root(path);
            if (Existing(root) == "") throw new IOException("未找到本安装器支持的地图插件。");
            File.Delete(Safe(root,Plugin));
            foreach (var name in Notes) {
                var f=Safe(root, Folder+name);
                if(File.Exists(f) && FileHash(f)==Hash(Resource(name))) File.Delete(f);
            }
        }
    }
}
