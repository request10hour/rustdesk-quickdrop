using System;
using System.Collections.Generic;

namespace QuickDrop {
internal static class RustDeskLabels {
    // Accessibility labels used by RustDesk 1.5.5's desktop file manager.
    // https://github.com/rustdesk/rustdesk/tree/1.5.5/src/lang
    // English key, then ko, ja, zh-CN, zh-TW, es, fr, de, pt-BR.
    static readonly Dictionary<string,string[]> Buttons =
        new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase) {
            { "Parent directory", new[] {
                "상위 디렉터리", "親ディレクトリ", "父目录", "父目錄", "Directorio superior",
                "Répertoire parent", "Übergeordnetes Verzeichnis", "Diretório pai" } },
            { "Back", new[] {
                "뒤로", "戻る", "回退", "返回", "Atrás", "Retour", "Zurück", "Voltar" } },
            { "Search", new[] {
                "검색", "検索", "搜索", "搜尋", "Búsqueda", "Rechercher", "Suchen", "Buscar" } },
            { "Clear", new[] {
                "지우기", "クリア", "清空", "清空", "Borrar", "Effacer", "Zurücksetzen", "Limpar" } },
            { "Refresh File", new[] {
                "파일 새로 고침", "ファイルを更新", "刷新文件", "重新整理檔案", "Actualizar archivo",
                "Rafraîchir le contenu", "Datei aktualisieren", "Atualizar arquivo" } },
            { "Send", new[] {
                "보내기", "送信", "发送", "傳送", "Enviar", "Envoyer", "Senden", "Enviar" } },
            { "Receive", new[] {
                "받기", "受信", "接受", "接收", "Recibir", "Recevoir", "Empfangen", "Receber" } }
        };

    static readonly string[] PanelLabels = {
        "Local computer", "로컬 컴퓨터", "ローカルコンピューター", "本地电脑", "本機電腦",
        "Computadora local", "Appareil local", "Dieser Computer", "Computador local"
    };

    // RustDesk 1.5.5 uses the "Finished" key for a successful transfer.
    static readonly string[] FinishedLabels = {
        "Finished", "Completed", "완료되었습니다", "完了", "完成", "已完成",
        "Terminado", "Terminé", "Fertiggestellt", "Concluído"
    };

    public static bool Matches(string text, string english) {
        string[] labels;
        if (String.IsNullOrEmpty(text) || english == null || !Buttons.TryGetValue(english, out labels))
            return false;
        if (String.Equals(text, english, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (string label in labels)
            if (String.Equals(text, label, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static bool IsPanel(string text) {
        if (String.IsNullOrEmpty(text)) return false;
        foreach (string label in PanelLabels)
            if (text.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public static bool Completed(string text) {
        if (String.IsNullOrEmpty(text)) return false;
        foreach (string label in FinishedLabels) {
            // A transfer status ends here or continues with ", 1/1 files".
            // Don't count a filename such as "Finished.mp4" as a result.
            int pos = text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
            while (pos >= 0) {
                int end = pos + label.Length;
                if ((pos == 0 || Char.IsWhiteSpace(text[pos - 1])) &&
                    (end == text.Length || text[end] == ',' || Char.IsWhiteSpace(text[end])))
                    return true;
                pos = text.IndexOf(label, end, StringComparison.OrdinalIgnoreCase);
            }
        }
        return false;
    }
}
}
