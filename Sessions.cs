using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace QuickDrop {
internal sealed class Session {
    public string Label, Exe;
    public int Pid;
    public string Key { get { return Pid + "|" + Label; } }
    public override string ToString() { return Label; }

    // A RustDesk tab can contain an alias instead of an ID. Do not extract
    // arbitrary digits from an alias, hostname, IP address or custom server.
    static readonly Regex NumericLabel = new Regex(
        @"\A(?<id>[0-9]{5,16}|[0-9]{1,3}(?:[ \u00a0\u202f][0-9]{3}){1,5})(?:@[^@\s]+)?\z",
        RegexOptions.CultureInvariant);
    public string PeerId {
        get {
            var match = NumericLabel.Match(Label ?? "");
            if (!match.Success) return null;
            string id = match.Groups["id"].Value.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "");
            return id.Length >= 5 && id.Length <= 16 ? id : null;
        }
    }

    public static List<Session> All() {
        var result = new List<Session>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var window in SessionWindows.Open()) {
            foreach (string label in window.Labels()) {
                var session = new Session { Label = label, Exe = window.Exe, Pid = window.Pid };
                if (keys.Add(session.Key)) result.Add(session);
            }
        }
        return result;
    }
}
}
