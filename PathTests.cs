using System;
using System.IO;
using QuickDrop;

internal static class PathTests
{
    static int cases;

    static void Check(bool ok, string note)
    {
        if (!ok) throw new Exception(note);
        cases++;
    }

    static void Reject(Action action, string note)
    {
        try { action(); }
        catch (InvalidOperationException) { cases++; return; }
        throw new Exception("Unexpectedly allowed " + note);
    }

    static void Main()
    {
        TransferPath linux = TransferPath.Parse("  '/home/user/새 폴더/한글 파일 🐈.mp4' ", false);
        Check(linux.Full == "/home/user/새 폴더/한글 파일 🐈.mp4", "Linux whole");
        Check(!linux.Windows && linux.Folder == "/home/user/새 폴더" && linux.Name == "한글 파일 🐈.mp4", "Linux parts");
        TransferPath win = TransferPath.Parse("\"E:/디렉터리/학생's 과제.pdf\"", false);
        Check(win.Windows && win.Full == @"E:\디렉터리\학생's 과제.pdf", "Windows whole");
        Check(win.Folder == @"E:\디렉터리" && win.Name == "학생's 과제.pdf", "Windows parts");
        Check(TransferPath.Parse(@"F:\test", false).Folder == @"F:\", "drive root");
        Check(TransferPath.Parse("/.hidden", false).Folder == "/", "POSIX root");
        Check(TransferPath.DirectoryPath(@"C:\", false) == @"C:\", "drive root dir");
        Check(TransferPath.DirectoryPath("/", false) == "/", "root dir");
        Check(TransferPath.DirectoryPath("/a//b/", false) == "/a/b", "multiple separators");
        Check(TransferPath.SameFolder("C:/a/BC/", @"c:\A\bc"), "Windows folders");
        Check(!TransferPath.SameFolder("/a/BC/", "/A/bc"), "Linux folders");
        Check(!TransferPath.SameFolder("C:/a/BC/", @"C:\A\bc\..\bc"), "ambiguous folders");
        Check(!TransferPath.SameFolder("/d/a", "/d/a "), "Linux literal space");
        Check(TransferPath.SameFolder("/a/BC/", "/a/BC"), "same folder");
        Check(!TransferPath.SameName("é", "e\u0301", false), "Unicode code points");
        Check(!TransferPath.SameName("a b.jpg", "a\u00a0b.jpg", true), "non-breaking spaces");
        Check(!TransferPath.SameName("abc", "abc.bak", true), "prefix filename");
        Check(!TransferPath.SameName("ABC", "abc", false) && TransferPath.SameName("ABC", "abc", true), "case");
        Check(!TransferPath.SameFolder(null, null), "null");
        Check(!TransferPath.SameName("", "", true), "empty");

        string current = typeof(PathTests).Assembly.Location;
        Check(TransferPath.Parse(current, true).Full == current, "local file");
        Check(TransferPath.DirectoryPath(Path.GetDirectoryName(current), true) == Path.GetDirectoryName(current), "local dir");
        string parent = Path.GetDirectoryName(current);
        Check(!TransferPath.Parse(current, true).IsDirectory, "local file type");
        Check(TransferPath.Parse(parent, true).IsDirectory, "local dir as item");
        Check(TransferPath.Parse(parent + "\\", true).Full == parent, "local dir trailing slash");
        Reject(delegate { TransferPath.Parse(current + "\\", true); }, "local file with trailing slash");
        Reject(delegate { TransferPath.Parse(current + ".missing", true); }, "missing local file");
        Reject(delegate { TransferPath.DirectoryPath(current, true); }, "file as folder");
        Reject(delegate { TransferPath.Parse("/home/remote.txt", true); }, "POSIX local");

        TransferPath dir = TransferPath.Parse("'/home/프로젝트 폴더///'", false);
        Check(dir.IsDirectory && dir.Name == "프로젝트 폴더" && dir.Folder == "/home"
            && dir.Full == "/home/프로젝트 폴더", "POSIX trailing separators");
        Check(!TransferPath.Parse("/home/프로젝트", false).IsDirectory, "no remote hint");
        Check(TransferPath.Parse(@"D:\folder\", false).IsDirectory, "Windows trailing separator");
        Check(TransferPath.Parse("D:/folder/", false).IsDirectory, "Windows slash");
        Check(TransferPath.Parse("/a/", false).Folder == "/", "root parent dir");
        TransferPath[] many = TransferPath.ParseMany(
            "\r\n\"/foo/한 글.png\"\r  \n'/b/c 폴더/'\r\n/foo/한 글.png\n/바탕/ file.zip\n", false);
        Check(many.Length == 3 && many[0].Name == "한 글.png" && many[1].Name == "c 폴더"
            && many[1].IsDirectory && many[2].Name == " file.zip", "download order, blanks and duplicate");
        TransferPath[] uploads = TransferPath.ParseMany(
            "\"" + current + "\"\r\n'" + parent + "'\n" + current + "\r\n" + parent + "\\\r\n", true);
        Check(uploads.Length == 2 && uploads[0].Full == current && uploads[1].IsDirectory, "mixed local");
        TransferPath[] duplicate = TransferPath.ParseMany("c:/a/b\rC:\\a\\B\\", false);
        Check(duplicate.Length == 1 && duplicate[0].IsDirectory && duplicate[0].Name == "b", "Windows dedup");
        Check(TransferPath.ParseMany("/A/a\n/A/a/", false)[0].IsDirectory, "duplicate directory hint");
        Reject(delegate { TransferPath.ParseMany("/a/TEST\n/b/test/", false); }, "case-insensitive destination conflict");
        Reject(delegate { TransferPath.ParseMany("/a/test\n/b/test", false); }, "duplicate name");
        Reject(delegate { TransferPath.ParseMany("/a/test\n/a/TEST", false); }, "distinct Linux files, Windows conflict");
        Reject(delegate { TransferPath.ParseMany("/a/test\n/../bad", false); }, "bad second item");
        Reject(delegate { TransferPath.ParseMany("\n \r\n", false); }, "no items");
        Reject(delegate { TransferPath.ParseMany(null, false); }, "null items");

        foreach (string p in new[] {null, "", " ", @"\\host\data\a", @"\\?\C:\a", "//host/data", @"C:", @"C:\", "/",
            "C:relative", @"\folder\path", "relative", "/a/../b", "/./b", @"C:/a\..\test", "C:///",
            "C:/a.", "C:/abc ", "C:/test:alt", "/a/b:c", "/a/dir\\file", "C:/a.txt\r\nC:/b.txt", "/a\0b", "/a\u2029b",
            "\"C:/a", "'/a", "C:/COM1.txt", "/con.txt", "C:/nUl .txt", "C:/COM²", "C:/bad*.txt", "C:/a>n"})
            Reject(delegate { TransferPath.Parse(p, false); }, p);
        Console.WriteLine("Path tests passed: " + cases);
        cases = 0;
        Check(Lang.Detect(new System.Globalization.CultureInfo("it-IT")) == "en","fallback");
        Check(Lang.Detect(new System.Globalization.CultureInfo("zh-HK")) == "zh-TW","traditional");
        Check(Lang.Detect(new System.Globalization.CultureInfo("pt-PT")) == "pt-BR","Portuguese");
        foreach(string id in Lang.Ids){
            Lang.Pick(id,false);
            Check(Lang.Choice == id, "choice");
            Check(RustDeskLabels.Matches(Lang.T("보내기"),"Send"),"translated send");
            Check(RustDeskLabels.Matches(Lang.T("받기"),"Receive") || id=="zh-CN", "translated receive");
            Check(Lang.F("{0}개 요청 후 중지 · {1} · {2}",3,"demo.jpg","error").Contains("demo.jpg"),"filename");
            Check(!RustDeskLabels.Completed("/tmp/Finished.mp4"),"not a status");
        }
        Check(RustDeskLabels.Matches("接受","Receive"),"RustDesk Simplified Chinese");
        Console.WriteLine("Language tests passed: " + cases);
    }
}
