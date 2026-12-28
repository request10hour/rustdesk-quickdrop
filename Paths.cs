using System;
using System.Collections.Generic;
using System.IO;

namespace QuickDrop
{
    internal sealed class TransferPath
    {
        public string Full, Folder, Name;
        public bool Windows, IsDirectory;

        private TransferPath() { }

        private static bool DrivePath(string path)
        {
            return path.Length >= 3 && path[1] == ':' && (path[2] == '\\' || path[2] == '/')
                && ((path[0] >= 'A' && path[0] <= 'Z') || (path[0] >= 'a' && path[0] <= 'z'));
        }

        private static string Unquote(string value)
        {
            if (String.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException(Lang.T("경로를 입력하세요."));
            foreach (char c in value)
                if (Char.IsControl(c) || c == '\u2028' || c == '\u2029')
                    throw new InvalidOperationException(Lang.T("한 줄에 경로 하나만 입력하세요."));

            string path = value.TrimStart(' ');
            if (path[0] == '"' || path[0] == '\'')
            {
                path = path.TrimEnd(' ');
                if (path.Length < 3 || path[path.Length - 1] != path[0])
                    throw new InvalidOperationException(Lang.T("경로의 따옴표를 확인하세요."));
                path = path.Substring(1, path.Length - 2);
            }
            return path;
        }

        // A downloaded name must also be a single legal Windows path component.
        private static void CheckWindowsName(string part)
        {
            if (part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                part.EndsWith(" ", StringComparison.Ordinal) || part.EndsWith(".", StringComparison.Ordinal))
                throw new InvalidOperationException(Lang.T("Windows에서 사용할 수 없는 이름입니다."));

            string stem = part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
            if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL" ||
                stem == "CONIN$" || stem == "CONOUT$" ||
                (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) ||
                    stem.StartsWith("LPT", StringComparison.Ordinal)) &&
                    "0123456789¹²³".IndexOf(stem[3]) >= 0))
                throw new InvalidOperationException(Lang.T("Windows 예약 이름은 사용할 수 없습니다."));
        }

        // Parse remote paths lexically. Calling System.IO on a remote path would
        // resolve it against this PC and misinterpret POSIX separators.
        private static string Canonical(string path, bool local, bool transfer)
        {
            bool win = DrivePath(path);
            if (path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
                throw new InvalidOperationException(Lang.T("네트워크 공유 경로는 지원하지 않습니다."));
            if (!win && local)
                throw new InvalidOperationException(Lang.T("이 PC의 전체 경로를 입력하세요."));
            if (!win && !path.StartsWith("/", StringComparison.Ordinal))
                throw new InvalidOperationException(Lang.T("드라이브 또는 /로 시작하는 전체 경로를 입력하세요."));

            if (win) path = path.Replace('/', '\\');
            char sep = win ? '\\' : '/';
            int root = win ? 3 : 1;
            string[] parts = path.Substring(root).Split(new[] { sep }, StringSplitOptions.RemoveEmptyEntries);
            if (transfer && parts.Length == 0)
                throw new InvalidOperationException(Lang.T("루트 폴더는 전송할 수 없습니다."));
            foreach (string part in parts)
            {
                if (part == "." || part == "..")
                    throw new InvalidOperationException(Lang.T(". 또는 .. 없이 전체 경로를 입력하세요."));
                if (win) CheckWindowsName(part);
            }
            if (!win && transfer) CheckWindowsName(parts[parts.Length - 1]);
            return path.Substring(0, root) + String.Join(sep.ToString(), parts);
        }

        public static TransferPath Parse(string value, bool local)
        {
            string input = Unquote(value);
            string path = Canonical(input, local, true);
            bool win = DrivePath(path);
            bool trailing = input.EndsWith("/", StringComparison.Ordinal) ||
                (win && input.EndsWith("\\", StringComparison.Ordinal));
            // A remote path without a trailing slash can still refer to a folder.
            bool directory = local ? Directory.Exists(path) : trailing;
            if (local && !directory && (trailing || !File.Exists(path)))
                throw new InvalidOperationException(Lang.T("이 PC에서 파일이나 폴더를 찾을 수 없습니다."));
            int last = path.LastIndexOf(win ? '\\' : '/');
            return new TransferPath {
                Full = path, Windows = win, IsDirectory = directory,
                Folder = path.Substring(0, Math.Max(win ? 3 : 1, last)),
                Name = path.Substring(last + 1)
            };
        }

        public static TransferPath[] ParseMany(string lines, bool local)
        {
            var items = new List<TransferPath>();
            var winPaths = new Dictionary<string, TransferPath>(StringComparer.OrdinalIgnoreCase);
            var posixPaths = new Dictionary<string, TransferPath>(StringComparer.Ordinal);
            var names = new HashSet<string>(local ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
            foreach (string line in (lines ?? "").Split('\r', '\n'))
            {
                if (String.IsNullOrWhiteSpace(line)) continue;
                TransferPath item = Parse(line, local);
                var paths = item.Windows ? winPaths : posixPaths;
                TransferPath previous;
                if (paths.TryGetValue(item.Full, out previous))
                {
                    previous.IsDirectory |= item.IsDirectory;
                    continue;
                }
                if (!names.Add(item.Name))
                    throw new InvalidOperationException(Lang.F("같은 이름은 따로 전송하세요. {0}",item.Name));
                paths.Add(item.Full, item);
                items.Add(item);
            }
            if (items.Count == 0)
                throw new InvalidOperationException(Lang.T("경로를 입력하세요."));
            return items.ToArray();
        }

        public static string DirectoryPath(string value, bool local)
        {
            string path = Canonical(Unquote(value), local, false);
            if (local && !Directory.Exists(path))
                throw new InvalidOperationException(Lang.T("이 PC에서 폴더를 찾을 수 없습니다."));
            return path;
        }

        public static bool SameFolder(string a, string b)
        {
            try
            {
                string left = DirectoryPath(a, false);
                string right = DirectoryPath(b, false);
                return SameName(left, right, DrivePath(left));
            }
            catch (InvalidOperationException) { return false; }
        }

        public static bool SameName(string a, string b, bool windows)
        {
            return !String.IsNullOrEmpty(a) && String.Equals(a, b,
                windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        }
    }
}
