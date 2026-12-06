using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bamex.StrandedDeep.BetterLabels
{
    // Runtime pure policy shared with standalone tests. No Unity or Beam calls.
    internal static class Core5Policy
    {
        internal static bool ConflictingAssemblyName(string name)
        {
            return String.Equals(name,"BetterStoragePreview",StringComparison.OrdinalIgnoreCase) ||
                String.Equals(name,"StrandedDeepBetterLabels",StringComparison.OrdinalIgnoreCase);
        }
        internal static bool ValidId(string value)
        {
            Guid parsed;
            return Guid.TryParseExact(value,"D",out parsed) && parsed!=Guid.Empty;
        }
        internal static bool SupportedCrate(uint prefab, IList<string> hierarchy)
        {
            if(prefab!=224 || hierarchy==null || hierarchy.Count==0)return false;
            if(hierarchy[0]!="CONTAINER_CRATE(Clone)" && hierarchy[0]!="CONTAINER_CRATE")return false;
            // Deliberately narrow positive hierarchy observed in native FIELD: root directly in SaveContainer.
            // Other locations are delegated to vanilla until their ownership is field-verified.
            if(hierarchy.Count<3 || hierarchy[1]!="SaveContainer" || String.IsNullOrEmpty(hierarchy[2]) || !hierarchy[2].StartsWith("Zone (",StringComparison.Ordinal))return false;
            foreach(string name in hierarchy)
                if(String.IsNullOrEmpty(name) || name.StartsWith("__",StringComparison.Ordinal) ||
                    name.IndexOf("proxy",StringComparison.OrdinalIgnoreCase)>=0)return false;
            return true;
        }
        // Native IDs actually observed in pinned Vanilla5 JSON; unobserved IDs require provider or manual label.
        private static readonly HashSet<uint> NativeIds = new HashSet<uint>(new uint[] {
            1, 4, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 35, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 81, 83, 85, 91, 93, 95, 97, 98, 99, 111, 114, 115, 125, 128, 129, 130, 131, 132, 134, 138, 140, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 172, 173, 174, 175, 176, 177, 179, 180, 181, 182, 184, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207, 208, 212, 213, 215, 218, 219, 220, 221, 222, 223, 224, 225, 226, 228, 229, 230, 239, 247, 248, 249, 250, 251, 256, 257, 265, 266, 267, 268, 269, 270, 271, 272, 273, 274, 275, 276, 277, 278, 279, 280, 281, 282, 283, 284, 285, 286, 287, 288, 289, 290, 293, 294, 295, 298, 300, 302, 303, 308, 309, 310, 311, 312, 313, 314, 315, 316, 317, 318, 319, 320, 321, 322, 323, 324, 325, 326, 327, 328, 329, 331, 332, 333, 334, 337, 338, 339, 340, 341, 342, 344, 345, 346, 354
        });
        internal static bool KnownNativeItem(uint id){return NativeIds.Contains(id);}
        internal static string NativeTypeKey(uint prefab,int attribute,int interactive)
        {
            if(!KnownNativeItem(prefab))return null;
            return "CT:"+attribute.ToString(CultureInfo.InvariantCulture)+":"+interactive.ToString(CultureInfo.InvariantCulture)+":PF:"+prefab.ToString(CultureInfo.InvariantCulture);
        }
        internal static bool ValidName(string value)
        {
            if(String.IsNullOrWhiteSpace(value)||value.Length>20)return false;
            for(int i=0;i<value.Length;i++)
            {
                char c=value[i];
                if(Char.IsControl(c)||c=='<'||c=='>')return false;
                if(Char.IsHighSurrogate(c)) { if(i+1>=value.Length||!Char.IsLowSurrogate(value[++i]))return false; }
                else if(Char.IsLowSurrogate(c))return false;
            }
            return true;
        }
        internal static string DeleteLast(string value)
        {
            if(String.IsNullOrEmpty(value))return "";
            int count=value.Length;
            return value.Substring(0,count>=2 && Char.IsSurrogatePair(value[count-2],value[count-1])?count-2:count-1);
        }
        internal static bool ShouldCommit(bool requested,bool edited,bool supported,bool ownerCurrent,string atOpen,string current,string initial,string proposed,bool explicitBinding)
        {
            return requested && edited && supported && ownerCurrent && ValidName(proposed) &&
                String.Equals(atOpen,current,StringComparison.Ordinal) &&
                (explicitBinding || !String.Equals(initial,proposed,StringComparison.Ordinal));
        }
        internal static bool OwnsKeyboard(int owner,int player){return (player==0||player==1)&&owner==player;}
        internal static bool SameTarget(string first,string second){return ValidId(first)&&ValidId(second)&&String.Equals(first,second,StringComparison.OrdinalIgnoreCase);}
        internal static bool ShouldRestoreMap(bool current,bool changedTo){return current==changedTo;}
        internal static bool SameRecord(BSRecord a,BSRecord b)
        {
            if(a==null||b==null||a.Binding==null||b.Binding==null)return false;
            BSBinding x=a.Binding,y=b.Binding;
            if(a.CrateId!=b.CrateId||a.LastNativeName!=b.LastNativeName||x.Kind!=y.Kind||x.TemplateId!=y.TemplateId||x.Title!=y.Title||x.IsAuto!=y.IsAuto)return false;
            string[] ka=x.ItemKeys??new string[0], kb=y.ItemKeys??new string[0];
            if(ka.Length!=kb.Length)return false;
            for(int i=0;i<ka.Length;i++)if(ka[i]!=kb[i])return false;
            return true;
        }
        internal static BSRecordCollection ReadMetadata(string json,string world)
        {
            // Strict parser: JsonUtility can silently default missing fields or skip unknown ones.
            // Only historical empty collections may omit Records (confirmed real fixture).
            Dictionary<string,object> root=Obj(new StrictJson(json).Parse());
            Fields(root,"Version","WorldKey","Records");
            if(!(Require(root,"Version") is long) || (long)root["Version"]!=1L || Str(Require(root,"WorldKey"))!=world)
                throw new FormatException("Metadata version/world mismatch");
            BSRecordCollection result=new BSRecordCollection(); result.WorldKey=world;
            if(!root.ContainsKey("Records"))return result;
            HashSet<string> ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(object raw in Arr(root["Records"]))
            {
                Dictionary<string,object> record=Obj(raw);
                Fields(record,"CrateId","LastNativeName","Binding");
                BSRecord r=new BSRecord(); r.CrateId=Str(Require(record,"CrateId")); r.LastNativeName=Str(Require(record,"LastNativeName"));
                if(!ValidId(r.CrateId)||!ids.Add(r.CrateId))throw new FormatException("Invalid or duplicate crate identity");
                Dictionary<string,object> b=Obj(Require(record,"Binding"));
                Fields(b,"Kind","TemplateId","ItemKeys","Title","IsAuto");
                r.Binding.Kind=Str(Require(b,"Kind"));
                r.Binding.TemplateId=b.ContainsKey("TemplateId")?Str(b["TemplateId"]):"";
                r.Binding.Title=Str(Require(b,"Title"));
                if(b.ContainsKey("IsAuto")) { if(!(b["IsAuto"] is bool))throw new FormatException("Bad IsAuto");r.Binding.IsAuto=(bool)b["IsAuto"]; }
                List<string> keys=new List<string>();
                if(b.ContainsKey("ItemKeys"))foreach(object k in Arr(b["ItemKeys"]))keys.Add(Str(k));
                r.Binding.ItemKeys=keys.ToArray();
                if(r.Binding.Kind=="types") { if(keys.Count==0)throw new FormatException("Missing item keys"); }
                else if(r.Binding.Kind=="template"||r.Binding.Kind=="category") { if(String.IsNullOrEmpty(r.Binding.TemplateId))throw new FormatException("Missing template/category"); }
                else throw new FormatException("Unsupported label kind");
                result.Records.Add(r);
            }
            return result;
        }
        // Explicit v1 JSON codec; no Unity field serialization. Historical absent arrays
        // are accepted on read, but every newly written record is emitted in full.
        private static string Quote(string value)
        {
            if(value==null)throw new FormatException("Null string");
            StringBuilder b=new StringBuilder();b.Append('"');
            foreach(char c in value)
            {
                if(c=='"'||c=='\\') { b.Append('\\');b.Append(c); }
                else if(c<32 || Char.IsSurrogate(c)) { b.Append("\\u");b.Append(((int)c).ToString("x4",CultureInfo.InvariantCulture)); }
                else b.Append(c);
            }
            b.Append('"');return b.ToString();
        }
        internal static bool SameCollection(BSRecordCollection a,BSRecordCollection b)
        {
            if(a==null||b==null||a.Version!=b.Version||a.WorldKey!=b.WorldKey||a.Records.Count!=b.Records.Count)return false;
            for(int i=0;i<a.Records.Count;i++)if(!SameRecord(a.Records[i],b.Records[i]))return false;
            return true;
        }
        internal static string WriteMetadata(BSRecordCollection c)
        {
            if(c==null||c.Version!=1)throw new FormatException("Unsupported metadata version");
            StringBuilder b=new StringBuilder();b.Append("{\"Version\":1,\"WorldKey\":").Append(Quote(c.WorldKey)).Append(",\"Records\":[");
            for(int i=0;i<c.Records.Count;i++)
            {
                if(i!=0)b.Append(',');BSRecord r=c.Records[i];BSBinding x=r.Binding;
                b.Append("{\"CrateId\":").Append(Quote(r.CrateId)).Append(",\"LastNativeName\":").Append(Quote(r.LastNativeName));
                b.Append(",\"Binding\":{\"Kind\":").Append(Quote(x.Kind)).Append(",\"TemplateId\":").Append(Quote(x.TemplateId));
                b.Append(",\"ItemKeys\":[");string[] keys=x.ItemKeys??new string[0];
                for(int j=0;j<keys.Length;j++){if(j!=0)b.Append(',');b.Append(Quote(keys[j]));}
                b.Append("],\"Title\":").Append(Quote(x.Title)).Append(",\"IsAuto\":").Append(x.IsAuto?"true":"false").Append("}}");
            }
            b.Append("]}");string result=b.ToString();
            if(!SameCollection(c,ReadMetadata(result,c.WorldKey)))throw new FormatException("Metadata roundtrip mismatch");
            return result;
        }
        private static string[] OptionalStrings(Dictionary<string,object> d,string key)
        {
            List<string> list=new List<string>();object v;
            if(d.TryGetValue(key,out v))foreach(object o in Arr(v))list.Add(Str(o));
            return list.ToArray();
        }
        internal static BSTemplateCollection ReadCatalog(string json)
        {
            Dictionary<string,object> root=Obj(new StrictJson(json).Parse());Fields(root,"Templates","Categories");
            BSTemplateCollection result=new BSTemplateCollection();HashSet<string> ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            object raw;
            if(root.TryGetValue("Templates",out raw))foreach(object entry in Arr(raw))
            {
                Dictionary<string,object> d=Obj(entry);Fields(d,"Id","Category","RU","EN","DE","InteractiveTypes","AttributeTypes");
                BSTemplate t=new BSTemplate();t.Id=Str(Require(d,"Id"));t.Category=Str(Require(d,"Category"));
                t.RU=Str(Require(d,"RU"));t.EN=Str(Require(d,"EN"));t.DE=Str(Require(d,"DE"));
                t.InteractiveTypes=OptionalStrings(d,"InteractiveTypes");t.AttributeTypes=OptionalStrings(d,"AttributeTypes");
                if(String.IsNullOrWhiteSpace(t.Id)||!ids.Add(t.Id))throw new FormatException("Invalid or duplicate template id");
                result.Templates.Add(t);
            }
            ids.Clear();
            if(root.TryGetValue("Categories",out raw))foreach(object entry in Arr(raw))
            {
                Dictionary<string,object> d=Obj(entry);Fields(d,"Id","RU","EN","DE");
                BSCategoryDefinition c=new BSCategoryDefinition();c.Id=Str(Require(d,"Id"));c.RU=Str(Require(d,"RU"));c.EN=Str(Require(d,"EN"));c.DE=Str(Require(d,"DE"));
                if(String.IsNullOrWhiteSpace(c.Id)||!ids.Add(c.Id))throw new FormatException("Invalid or duplicate category id");result.Categories.Add(c);
            }
            if(!root.ContainsKey("Templates")&&!root.ContainsKey("Categories"))throw new FormatException("Missing catalog collections");
            return result;
        }
        private static object Require(Dictionary<string,object> d,string key){object v;if(!d.TryGetValue(key,out v))throw new FormatException("Missing "+key);return v;}
        private static string Str(object value){string s=value as string;if(s==null)throw new FormatException("String required");return s;}
        private static Dictionary<string,object> Obj(object value){Dictionary<string,object> d=value as Dictionary<string,object>;if(d==null)throw new FormatException("Object required");return d;}
        private static List<object> Arr(object value){List<object> a=value as List<object>;if(a==null)throw new FormatException("Array required");return a;}
        private static void Fields(Dictionary<string,object> d,params string[] allowed)
        { foreach(string k in d.Keys)if(Array.IndexOf(allowed,k)<0)throw new FormatException("Unknown metadata field "+k); }
        private sealed class StrictJson
        {
            private readonly string text;private int at;
            internal StrictJson(string text){if(text==null||text.Length>16*1024*1024)throw new FormatException("Invalid JSON size");this.text=text;}
            private void Ws(){while(at<text.Length && (text[at]==' '||text[at]=='\t'||text[at]=='\r'||text[at]=='\n'))at++;}
            private bool Eat(char c){Ws();if(at<text.Length&&text[at]==c){at++;return true;}return false;}
            private void Need(char c){if(!Eat(c))throw new FormatException("Expected "+c+" at "+at);}
            internal object Parse(){object o=Value(0);Ws();if(at!=text.Length)throw new FormatException("Trailing JSON");return o;}
            private object Value(int depth)
            {
                if(depth>32)throw new FormatException("JSON nesting limit");Ws();if(at>=text.Length)throw new FormatException("Incomplete JSON");
                char c=text[at];
                if(c=='{')
                {
                    at++;Dictionary<string,object> d=new Dictionary<string,object>(StringComparer.Ordinal);
                    if(Eat('}'))return d;
                    do{string key=StringValue();Need(':');if(d.ContainsKey(key))throw new FormatException("Duplicate JSON key");d.Add(key,Value(depth+1));}while(Eat(','));Need('}');return d;
                }
                if(c=='['){at++;List<object> a=new List<object>();if(Eat(']'))return a;do{a.Add(Value(depth+1));}while(Eat(','));Need(']');return a;}
                if(c=='"')return StringValue();
                if(c=='t'){Word("true");return true;}if(c=='f'){Word("false");return false;}if(c=='n'){Word("null");return null;}
                int start=at;if(c=='-')at++;
                if(at>=text.Length||text[at]<'0'||text[at]>'9')throw new FormatException("Invalid integer");
                if(text[at]=='0')at++;else while(at<text.Length&&text[at]>='0'&&text[at]<='9')at++;
                long n;if(!Int64.TryParse(text.Substring(start,at-start),NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out n))throw new FormatException("Invalid integer");return n;
            }
            private void Word(string word){if(at+word.Length>text.Length||String.CompareOrdinal(text,at,word,0,word.Length)!=0)throw new FormatException("Invalid literal");at+=word.Length;}
            private static string ValidUnicode(string s)
            {
                for(int i=0;i<s.Length;i++)
                {
                    if(Char.IsHighSurrogate(s[i])) { if(i+1>=s.Length||!Char.IsLowSurrogate(s[++i]))throw new FormatException("Unpaired JSON surrogate"); }
                    else if(Char.IsLowSurrogate(s[i]))throw new FormatException("Unpaired JSON surrogate");
                }
                return s;
            }
            private string StringValue()
            {
                Need('"');StringBuilder b=new StringBuilder();
                while(at<text.Length)
                {
                    char c=text[at++];if(c=='"')return ValidUnicode(b.ToString());if(c<32)throw new FormatException("Unescaped control");
                    if(c!='\\'){b.Append(c);continue;}if(at>=text.Length)throw new FormatException("Incomplete escape");c=text[at++];
                    switch(c){case '"':case '\\':case '/':b.Append(c);break;case 'b':b.Append('\b');break;case 'f':b.Append('\f');break;case 'n':b.Append('\n');break;case 'r':b.Append('\r');break;case 't':b.Append('\t');break;
                    case 'u':ushort code;if(at+4>text.Length||!UInt16.TryParse(text.Substring(at,4),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out code))throw new FormatException("Invalid Unicode escape");b.Append((char)code);at+=4;break;
                    default:throw new FormatException("Invalid escape");}
                }
                throw new FormatException("Unterminated string");
            }
        }
    }
}
