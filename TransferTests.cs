using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace QuickDrop
{
    // The remote tree and protocol events exist only in memory. The local
    // tree is a fresh test directory. No native bridge or RustDesk process.
    internal static class TransferTests
    {
        const string Host = "mock-linux";
        const string Name = "한글 영상 01.mp4";
        static readonly byte[] Data = { 0, 17, 128, 255, 10, 13, 8, 33 };

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Transfer test failed: " + message);
        }

        sealed class Item
        {
            public int Type;
            public byte[] Bytes;

            public object Entry(string name)
            {
                return new { name, entry_type = Type, modified_time = 1700000000,
                    size = Bytes == null ? 0 : Bytes.Length };
            }
        }

        sealed class Fake : IChannel
        {
            readonly JavaScriptSerializer json = new JavaScriptSerializer();
            readonly Queue<string> events = new Queue<string>();
            readonly Dictionary<string, Item> tree = new Dictionary<string, Item>(StringComparer.Ordinal);
            readonly string root;
            readonly HashSet<int> jobs = new HashSet<int>();
            public readonly List<string> Progress = new List<string>();
            public bool Closed, StopDuringCopy, Cancelled, ShortFile, Conflict, UnexpectedFolder;
            public string PeerHost = Host;
            public bool Challenge;
            public int Answers;
            public int Copies, LastCopy, CancelJob;
            bool initialized;

            public Fake(string root)
            {
                this.root = root;
                Put("/", 0);
                Put("/in", 0);
                Put("/out", 0);
            }

            public void Put(string path, int type, byte[] data = null)
            {
                tree.Add(path, new Item { Type = type, Bytes = data });
            }

            public bool Folder(string path)
            {
                return tree.ContainsKey(path) && tree[path].Type == 0;
            }

            public bool FileMatches(string path, byte[] expected)
            {
                return tree.ContainsKey(path) && tree[path].Type == 4 && tree[path].Bytes.SequenceEqual(expected);
            }

            void Emit(object value) { events.Enqueue(json.Serialize(value)); }

            public void Init(string exe)
            {
                Check(!initialized && exe == "fixture.exe", "initialize the selected session only");
                initialized = true;
            }

            public void Open(string peer)
            {
                Check(initialized && peer == "123456789", "strip the hostname when opening the peer");
                Emit(new { name = "connection_ready", secure = "true", direct = "true", stream_type = "TCP" });
                if (Challenge) Emit(new { name = "msgbox", type = "input-password" });
                else Accept();
            }

            void Accept()
            {
                Emit(new { name = "peer_info", platform = "Linux", hostname = PeerHost,
                    username = "fixture", version = "1.5.5" });
                List("/out");
            }

            public void Login(string text, bool twoFactor)
            {
                Check(Challenge && Copies == 0 && text == "test" && twoFactor == (Answers == 1), "login order");
                if (++Answers == 1) Emit(new { name = "msgbox", type = "input-2fa" });
                else Accept();
            }

            public string Poll(int ms)
            {
                Check(events.Count != 0, "waiting for an event with no request pending");
                string next = events.Dequeue();
                if (StopDuringCopy && next.Contains("job_progress")) Cancelled = true;
                return next;
            }

            void Listing(int id, string path, object[] entries)
            {
                Emit(new { name = "file_dir", is_local = "false",
                    value = json.Serialize(new { id, path, entries }) });
            }

            public void List(string path)
            {
                if (path == "") path = "/out";
                if (!Folder(path))
                {
                    Emit(new { name = "job_error", id = "0", file_num = "-1", err = "No such directory" });
                    return;
                }
                string prefix = path.TrimEnd('/') + "/";
                var children = tree.Where(p => p.Key.StartsWith(prefix, StringComparison.Ordinal)
                    && p.Key.Length > prefix.Length && p.Key.IndexOf('/', prefix.Length) < 0);
                Listing(0, path, children.Select(p => p.Value.Entry(p.Key.Substring(prefix.Length))).ToArray());
            }

            static string Parent(string path) { return path.Substring(0, Math.Max(1, path.LastIndexOf('/'))); }

            public void MakeFolder(int job, string path)
            {
                Check(job > 0 && jobs.Add(job), "distinct mkdir job");
                Check(Folder(Parent(path)), "create parents before subfolders");
                Put(path, 0);
                Emit(new { name = "job_done", id = job.ToString(), file_num = "0" });
            }

            public void Copy(int job, string src, string dst, bool download)
            {
                Check(job > 0 && jobs.Add(job), "distinct file job");
                string local = Path.GetFullPath(download ? dst : src);
                Check(local.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase),
                    "all file I/O must stay inside the test directory");
                Copies++;
                LastCopy = job;
                if (Conflict)
                {
                    Emit(new { name = "override_file_confirm", id = job.ToString(), file_num = "0",
                        read_path = src, is_upload = download ? "false" : "true", is_identical = "false" });
                    return;
                }
                byte[] bytes;
                if (download)
                {
                    Check(tree.ContainsKey(src) && tree[src].Type == 4, "download regular files only");
                    bytes = tree[src].Bytes;
                    Listing(job, src, new[] { tree[src].Entry(UnexpectedFolder ? "child.bin" : "") });
                    if (!StopDuringCopy && !UnexpectedFolder)
                    {
                        Check(Directory.Exists(Path.GetDirectoryName(local)), "create local parent directory");
                        using (var stream = File.Open(local, FileMode.CreateNew, FileAccess.Write))
                            stream.Write(bytes, 0, ShortFile ? bytes.Length - 1 : bytes.Length);
                    }
                }
                else
                {
                    Check(File.Exists(local) && Folder(Parent(dst)), "upload path must have a real parent");
                    bytes = File.ReadAllBytes(local);
                    Emit(new { name = "update_folder_files",
                        info = json.Serialize(new { id = job, num_entries = 1, total_size = bytes.Length }) });
                    if (!StopDuringCopy) Put(dst, 4, ShortFile ? bytes.Take(bytes.Length - 1).ToArray() : bytes);
                }
                if (bytes.Length != 0)
                    Emit(new { name = "job_progress", id = job.ToString(), file_num = "-1",
                        finished_size = (bytes.Length / 2).ToString(), speed = "4096" });
                if (!StopDuringCopy) Emit(new { name = "job_done", id = job.ToString(), file_num = "1" });
            }

            public void Cancel(int job) { CancelJob = job; }
            public void Close() { Closed = true; }

            public void Transfer(string paths, bool send)
            {
                var engine = new Engine(this, () => Cancelled, () => null, Progress.Add,
                    s => { throw new Exception("Unexpected authentication prompt: " + s); });
                var selected = new Session { Label = "123456789@" + Host, Pid = 1, Exe = "fixture.exe" };
                engine.Run(selected, TransferPath.ParseMany(paths, send), send, send ? "/out" : root);
            }
        }

        static void ExpectRejection(Fake fake, string paths, bool send)
        {
            try { fake.Transfer(paths, send); }
            catch (InvalidOperationException) { return; }
            throw new Exception("Transfer should have been refused: " + paths);
        }

        static void Receive(string root)
        {
            var fake = new Fake(root);
            fake.Put("/in/작업", 0);
            fake.Put("/in/작업/빈 폴더", 0);
            fake.Put("/in/작업/nested", 0);
            fake.Put("/in/작업/nested/" + Name, 4, Data);
            fake.Put("/in/empty.bin", 4, new byte[0]);
            fake.Put("/in/empty.bin.bak", 4, Data);
            fake.Transfer("/in/작업\r\n\"/in/empty.bin\"", false);
            Check(fake.Copies == 2 && fake.Closed, "receive folder and file in a single session");
            Check(Directory.Exists(Path.Combine(root, "작업", "빈 폴더")), "download empty directory");
            Check(File.ReadAllBytes(Path.Combine(root, "작업", "nested", Name)).SequenceEqual(Data),
                "nested download bytes and exact Korean name");
            Check(new FileInfo(Path.Combine(root, "empty.bin")).Length == 0, "download zero-byte file");
            Check(fake.Progress.Any(s => s.Contains("50%") && s.Contains(Name)), "receive progress");
        }

        static void Send(string root)
        {
            string folder = Path.Combine(root, "자료");
            Directory.CreateDirectory(Path.Combine(folder, "빈 폴더"));
            Directory.CreateDirectory(Path.Combine(folder, "nested"));
            File.WriteAllBytes(Path.Combine(folder, "nested", Name), Data);
            string single = Path.Combine(root, "empty.bin");
            File.WriteAllBytes(single, new byte[0]);
            var fake = new Fake(root);
            fake.Transfer(folder + "\n" + single, true);
            Check(fake.Copies == 2 && fake.Closed, "upload folder and file in a single session");
            Check(fake.Folder("/out/자료/빈 폴더"), "upload empty directory");
            Check(fake.FileMatches("/out/자료/nested/" + Name, Data), "nested upload bytes and destination");
            Check(fake.FileMatches("/out/empty.bin", new byte[0]), "upload zero-byte file");
            Check(fake.Progress.Any(s => s.Contains("50%") && s.Contains(Name)), "send progress");
        }

        static void RejectUnsafeItems(string root)
        {
            int n = 0;
            foreach (string name in new[] { "bad:name", "COM1.txt", "bad\\child" })
            {
                var fake = new Fake(root);
                string directory = "/in/dir" + (++n);
                fake.Put(directory, 0);
                fake.Put(directory + "/" + name, 4, Data);
                ExpectRejection(fake, directory + "/", false);
                Check(fake.Copies == 0, "invalid nested Windows name: " + name);
            }
            foreach (int type in new[] { 2, 5 })
            {
                var fake = new Fake(root);
                fake.Put("/in/link", type);
                ExpectRejection(fake, "/in/link", false);
                Check(fake.Copies == 0, "remote link");
            }
            var duplicate = new Fake(root);
            duplicate.Put("/in/case", 0);
            duplicate.Put("/in/case/a.txt", 4, Data);
            duplicate.Put("/in/case/A.txt", 4, Data);
            ExpectRejection(duplicate, "/in/case", false);
            Check(duplicate.Copies == 0, "case collision on a Windows destination");
            var wrong = new Fake(root) { PeerHost = "wrong-host" };
            wrong.Put("/in/test.bin", 4, Data);
            ExpectRejection(wrong, "/in/test.bin", false);
            Check(wrong.Copies == 0, "selected peer hostname changed");
        }

        static void Conflicts(string root)
        {
            string file = Path.Combine(root, Name);
            byte[] old = { 9, 9, 9 };
            File.WriteAllBytes(file, old);
            var receive = new Fake(root);
            receive.Put("/in/" + Name, 4, Data);
            ExpectRejection(receive, "/in/" + Name, false);
            Check(receive.Copies == 0 && File.ReadAllBytes(file).SequenceEqual(old), "preserve local file");
            var send = new Fake(root);
            send.Put("/out/" + Name, 4, Data);
            ExpectRejection(send, file, true);
            Check(send.Copies == 0 && send.FileMatches("/out/" + Name, Data), "preserve remote file");
            File.WriteAllBytes(file + ".digest", old);
            var two = new Fake(root);
            ExpectRejection(two, file + ".digest\n" + file, true);
            Check(two.Copies == 0, "one source collides with another source's transfer metadata");
            var race = new Fake(root) { Conflict = true };
            ExpectRejection(race, file, true);
            Check(race.LastCopy > 0 && race.CancelJob == race.LastCopy, "reject a late overwrite request");
            foreach (string suffix in new[] { ".download", ".digest" })
            {
                var existing = new Fake(root);
                existing.Put("/out/" + Name + suffix, 4, Data);
                ExpectRejection(existing, file, true);
                Check(existing.Copies == 0, "preserve remote staging file: " + suffix);
            }
        }

        static void Interrupted(string root)
        {
            var cancelled = new Fake(root) { StopDuringCopy = true };
            cancelled.Put("/in/cancel.bin", 4, Data);
            try
            {
                cancelled.Transfer("/in/cancel.bin", false);
                throw new Exception("Cancellation returned success");
            }
            catch (OperationCanceledException) { }
            Check(cancelled.LastCopy > 0 && cancelled.CancelJob == cancelled.LastCopy, "cancel active job");
            Check(!File.Exists(Path.Combine(root, "cancel.bin")), "cancelled file was not published");
            var shortFile = new Fake(root) { ShortFile = true };
            shortFile.Put("/in/short.bin", 4, Data);
            ExpectRejection(shortFile, "/in/short.bin", false);
            Check(shortFile.Copies == 1 && !File.Exists(Path.Combine(root, "short.bin")),
                "reject short download despite job_done");
            var changed = new Fake(root) { UnexpectedFolder = true };
            changed.Put("/in/file.bin", 4, Data);
            ExpectRejection(changed, "/in/file.bin", false);
            Check(changed.LastCopy > 0 && changed.CancelJob == changed.LastCopy,
                "cancel when a file unexpectedly becomes a folder");
            Check(!Directory.EnumerateFileSystemEntries(root).Any(), "remove failed download staging files");
            var upload = new Fake(root) { ShortFile = true };
            string file = Path.Combine(root, "upload.bin");
            File.WriteAllBytes(file, Data);
            ExpectRejection(upload, file, true);
            Check(upload.Copies == 1 && upload.Closed, "reject short upload despite job_done");
        }

        static void Authentication(string root)
        {
            var fake = new Fake(root) { Challenge = true };
            fake.Put("/in/test.bin", 4, Data);
            var prompts = new List<string>();
            var engine = new Engine(fake, () => false, () => "test", fake.Progress.Add, prompts.Add);
            var selected = new Session { Label = "123456789@" + Host, Pid = 1, Exe = "fixture.exe" };
            engine.Run(selected, TransferPath.ParseMany("/in/test.bin", false), false, root);
            Check(fake.Answers == 2 && fake.Copies == 1 && fake.Closed, "authenticate before copying");
            Check(prompts.SequenceEqual(new[] {"password", "", "2fa", ""}), "prompt then clear each challenge");
        }

        public static void Run()
        {
            foreach (var test in new Action<string>[] { Receive, Send, RejectUnsafeItems, Conflicts, Interrupted, Authentication })
            {
                string root = Path.Combine(Path.GetTempPath(), "QuickDropTests-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                try { test(root); }
                finally { Directory.Delete(root, true); }
            }
            Console.WriteLine("Offline transfer tests passed");
        }
    }
}
