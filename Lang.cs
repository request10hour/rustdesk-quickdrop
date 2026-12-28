using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Linq;

namespace QuickDrop {
internal static class Lang {
    public static readonly string[] Ids={"ko","en","ja","zh-CN","zh-TW","es","fr","de","pt-BR"};
    public static readonly string[] Names={"한국어","English","日本語","简体中文","繁體中文","Español","Français","Deutsch","Português (Brasil)"};
    static readonly Dictionary<string,string[]> rows = new Dictionary<string,string[]>(StringComparer.Ordinal);
    static readonly string Pref = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuickDrop","language.txt");
    static int col;
    public static string Choice {get;private set;}
    static Lang(){
        using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("strings.tsv"))
        using(var reader=new StreamReader(data,Encoding.UTF8)){
            string[] header=reader.ReadLine().Split('\t');
            if(!header.SequenceEqual(Ids))throw new InvalidDataException("Unexpected language table.");
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0)continue;
                string[] fields=line.Split('\t');
                if(fields.Length!=Ids.Length)throw new InvalidDataException("Incomplete translation.");
                rows.Add(fields[0],fields);
            }
        }
        string pref="";
        try{if(File.Exists(Pref))pref=File.ReadAllText(Pref).Trim();}catch(IOException){}catch(UnauthorizedAccessException){}
        Pick(pref,false);
    }
    public static string Detect(CultureInfo culture){
        string id=culture.TwoLetterISOLanguageName;
        if(id=="zh"){
            string name=culture.Name.ToLowerInvariant();
            return name.Contains("hant")||name.EndsWith("-tw")||name.EndsWith("-hk")||name.EndsWith("-mo")?"zh-TW":"zh-CN";
        }
        if(id=="pt")return "pt-BR";
        return Ids.Contains(id)?id:"en";
    }
    public static void Pick(string id,bool remember){
        Choice=Ids.Contains(id)?id:"";
        col=Array.IndexOf(Ids,Choice.Length==0?Detect(CultureInfo.CurrentUICulture):Choice);
        if(!remember)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(Pref));
            File.WriteAllText(Pref,Choice,new UTF8Encoding(false));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public static string T(string key){
        string[] entry;
        return key!=null && rows.TryGetValue(key,out entry)?entry[col]:key;
    }
    public static string F(string key,params object[] args){
        return string.Format(CultureInfo.CurrentCulture,T(key),args);
    }
}
}
