using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

public class ArFix : MonoBehaviour
{
    public TMP_Text t; public string logical; public bool pending; public bool matFixed; public bool fontFixed; float lastW = -1; float winStart; int cnt; public float maxAvail; public string lastSet; int wait; string waitFor;
    void OnDisable() { maxAvail = 0; }
    static string TagNm(string full) { int e = 0; while (e < full.Length && full[e] != '=' && full[e] != ' ') e++; return full.Substring(0, e); }
    // tags still open at position `upto` of V (full tag text without the angle brackets)
    static List<string> OpenTags(string V, int upto)
    {
        var st = new List<string>();
        int i = 0;
        while (i < upto && i < V.Length)
        {
            if (V[i] == '<')
            {
                int j = V.IndexOf('>', i);
                if (j < 0 || j >= V.Length) break;
                string tag = V.Substring(i + 1, j - i - 1);
                if (tag.StartsWith("/")) { string n = tag.Substring(1); for (int k = st.Count - 1; k >= 0; k--) if (TagNm(st[k]) == n) { st.RemoveAt(k); break; } }
                else { string n = TagNm(tag); if (n != "br" && n != "sprite" && n != "space" && n != "quad" && n != "page" && n != "nbsp") st.Add(tag); }
                i = j + 1;
            }
            else i++;
        }
        return st;
    }
    void LateUpdate()
    {
        if (t == null || logical == null) return;
        // the game cleared or replaced the text without Arabic: never restore the old one
        if (t.text != lastSet) { logical = null; pending = false; return; }
        if (pending)
        {
            // let the layout settle first: a content-sized label gets its full width a few frames later
            if (waitFor != logical) { waitFor = logical; wait = 3; }
            if (wait > 0) { wait--; return; }
            pending = false; waitFor = null;
            try
            {
                t.ForceMeshUpdate();
                var ti = t.textInfo;
                if (ti.lineCount > 1)
                {
                    string V = t.text;
                    var starts = new List<int>(); var texts = new List<string>();
                    for (int i = 0; i < ti.lineCount; i++)
                    {
                        var li = ti.lineInfo[i];
                        int fc = li.firstCharacterIndex, lc = li.lastCharacterIndex;
                        if (fc < 0 || lc >= ti.characterCount || fc > lc) continue;
                        int st = ti.characterInfo[fc].index;
                        int en;
                        if (i + 1 < ti.lineCount && ti.lineInfo[i + 1].firstCharacterIndex >= 0 && ti.lineInfo[i + 1].firstCharacterIndex < ti.characterCount) en = ti.characterInfo[ti.lineInfo[i + 1].firstCharacterIndex].index - 1;
                        else en = V.Length - 1;
                        if (st < 0 || en >= V.Length || en < st) continue;
                        string ls = V.Substring(st, en - st + 1).Replace("\n", "").Trim();
                        if (ls.EndsWith("<cspace=-0.05em>")) ls = ls.Substring(0, ls.Length - 16).TrimEnd();
                        if (ls.Length == 0) continue;
                        var open0 = OpenTags(V, st); var open1 = OpenTags(V, en + 1);
                        var pre = new System.Text.StringBuilder(); foreach (string o in open0) pre.Append('<').Append(o).Append('>');
                        var post = new System.Text.StringBuilder(); for (int k = open1.Count - 1; k >= 0; k--) post.Append("</").Append(TagNm(open1[k])).Append('>');
                        starts.Add(st); texts.Add(pre.ToString() + ls + post.ToString());
                    }
                    // lines are reversed inside each paragraph only; paragraphs keep their order
                    string[] paras = V.Split('\n');
                    var res = new System.Text.StringBuilder();
                    int pos = 0;
                    for (int p = 0; p < paras.Length; p++)
                    {
                        int ps = pos, pe = pos + paras[p].Length; pos = pe + 1;
                        if (p > 0) res.Append('\n');
                        bool firstLine = true;
                        for (int k = starts.Count - 1; k >= 0; k--)
                            if (starts[k] >= ps && starts[k] <= pe) { if (!firstLine) res.Append('\n'); res.Append(texts[k]); firstLine = false; }
                    }
                    t.text = res.ToString(); lastSet = t.text;
                }
            }
            catch (Exception e) { Debug.LogError("[ArabicFont] reorder: " + e); }
            return;
        }
        float w = t.rectTransform.rect.width;
        if (Mathf.Abs(w - lastW) > 1.5f)
        {
            bool first = lastW < 0;
            lastW = w;
            if (!first || w > 20)
            {
                // re-wrap for the new width, but never in a tight loop (that makes the text flicker)
                float now = Time.unscaledTime;
                if (now - winStart > 1f) { winStart = now; cnt = 0; }
                if (cnt < 3)
                {
                    cnt++;
                    string l = logical;
                    string nr = ArabicFont.Relayout(t, l);
                    if (nr != t.text) t.text = l;
                }
            }
        }
    }
}

public static class ArabicFont
{
    static TMP_FontAsset asset;
    static bool stripped;

    // ---------- font ----------
    public static void Init(string language)
    {
        try
        {
            if (language != "Arabic") return;
            if (asset == null)
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\Fonts\\";
                string[] names = { "tahoma.ttf", "segoeui.ttf", "arial.ttf" };
                foreach (string n in names)
                {
                    if (!File.Exists(dir + n)) continue;
                    Font f = new Font(dir + n);
                    asset = TMP_FontAsset.CreateFontAsset(f);
                    if (asset != null) { asset.name = "ARFont"; Debug.Log("[ArabicFont] created from " + n); break; }
                }
                if (asset == null) { Debug.LogError("[ArabicFont] no font created"); return; }
                asset.isMultiAtlasTexturesEnabled = true;
            }
            var list = TMP_Settings.fallbackFontAssets;
            if (!list.Contains(asset)) list.Insert(0, asset);
            if (!stripped)
            {
                stripped = true;
                foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (fa == asset || fa.characterTable == null) continue;
                    int n = fa.characterTable.RemoveAll(c => (c.unicode >= 0x600 && c.unicode <= 0x6FF) || (c.unicode >= 0xFB50 && c.unicode <= 0xFEFF));
                    if (n > 0) { fa.ReadFontAssetDefinition(); Debug.Log("[ArabicFont] removed " + n + " arabic glyphs from " + fa.name); }
                }
            }
            TMPro_EventManager.ON_TMP_SETTINGS_CHANGED();
            Debug.Log("[ArabicFont] fallback installed, count=" + list.Count);
        }
        catch (Exception e) { Debug.LogError("[ArabicFont] " + e); }
    }

    // I2's own RTL fix is disabled: this module does shaping + ordering itself
    public static bool Skip(string s) { return true; }

    public static TextAlignmentOptions Mirror(TextAlignmentOptions a)
    {
        switch (a)
        {
            case TextAlignmentOptions.Left: return TextAlignmentOptions.Right;
            case TextAlignmentOptions.Right: return TextAlignmentOptions.Left;
            case TextAlignmentOptions.TopLeft: return TextAlignmentOptions.TopRight;
            case TextAlignmentOptions.TopRight: return TextAlignmentOptions.TopLeft;
            case TextAlignmentOptions.BottomLeft: return TextAlignmentOptions.BottomRight;
            case TextAlignmentOptions.BottomRight: return TextAlignmentOptions.BottomLeft;
            case TextAlignmentOptions.BaselineLeft: return TextAlignmentOptions.BaselineRight;
            case TextAlignmentOptions.BaselineRight: return TextAlignmentOptions.BaselineLeft;
            case TextAlignmentOptions.MidlineLeft: return TextAlignmentOptions.MidlineRight;
            case TextAlignmentOptions.MidlineRight: return TextAlignmentOptions.MidlineLeft;
            case TextAlignmentOptions.CaplineLeft: return TextAlignmentOptions.CaplineRight;
            case TextAlignmentOptions.CaplineRight: return TextAlignmentOptions.CaplineLeft;
        }
        return a;
    }

    // ---------- shaping tables ----------
    static Dictionary<char, int[]> forms;   // iso, fin, ini, med (0 = none)
    static void InitTables()
    {
        if (forms != null) return;
        var f = new Dictionary<char, int[]>();
        int[] dual = { 0x626, 0xFE89, 0x628, 0xFE8F, 0x62A, 0xFE95, 0x62B, 0xFE99, 0x62C, 0xFE9D, 0x62D, 0xFEA1, 0x62E, 0xFEA5,
            0x633, 0xFEB1, 0x634, 0xFEB5, 0x635, 0xFEB9, 0x636, 0xFEBD, 0x637, 0xFEC1, 0x638, 0xFEC5, 0x639, 0xFEC9, 0x63A, 0xFECD,
            0x641, 0xFED1, 0x642, 0xFED5, 0x643, 0xFED9, 0x644, 0xFEDD, 0x645, 0xFEE1, 0x646, 0xFEE5, 0x647, 0xFEE9, 0x64A, 0xFEF1 };
        for (int i = 0; i < dual.Length; i += 2) { int b = dual[i + 1]; f[(char)dual[i]] = new[] { b, b + 1, b + 2, b + 3 }; }
        int[] right = { 0x622, 0xFE81, 0x623, 0xFE83, 0x624, 0xFE85, 0x625, 0xFE87, 0x627, 0xFE8D, 0x629, 0xFE93, 0x62F, 0xFEA9,
            0x630, 0xFEAB, 0x631, 0xFEAD, 0x632, 0xFEAF, 0x648, 0xFEED, 0x649, 0xFEEF };
        for (int i = 0; i < right.Length; i += 2) { int b = right[i + 1]; f[(char)right[i]] = new[] { b, b + 1, 0, 0 }; }
        f['\u0621'] = new[] { 0xFE80, 0, 0, 0 };
        f['\u0640'] = new[] { 0x640, 0x640, 0x640, 0x640 };   // tatweel: joins both sides
        forms = f;
    }
    static bool IsDual(char c) { int[] x; return forms.TryGetValue(c, out x) && x[2] != 0; }
    static bool CanJoinNext(char c) { return IsDual(c); }
    static bool CanJoinPrev(char c) { int[] x; return forms.TryGetValue(c, out x) && x[1] != 0; }
    static bool IsMark(char c) { return (c >= '\u064B' && c <= '\u065F') || c == '\u0670' || c == '\u2060' || c == '\u200D' && false; }
    static bool IsArabicLetter(char c) { return (c >= '\u0621' && c <= '\u064A') || c == '\u0640' || (c >= '\u066E' && c <= '\u06D3') || (c >= '\u0750' && c <= '\u077F'); }
    static bool IsPresentation(char c) { return (c >= '\uFB50' && c <= '\uFDFF') || (c >= '\uFE70' && c <= '\uFEFF'); }

    // ---------- items ----------
    const int TR = 0, TL = 1, TEN = 2, TN = 3;
    class Item { public string text; public char ch; public int type; public int level; public List<string> stack; public bool atomic; public bool join; }

    static bool HasLogicalArabic(string s)
    {
        bool ar = false;
        foreach (char c in s) { if (IsPresentation(c)) return false; if (IsArabicLetter(c)) ar = true; }
        return ar;
    }

    static readonly HashSet<string> known = new HashSet<string>(("b u s color size style link mark align alpha font material gradient indent line-height line-indent margin mspace nobr noparse rotate scale smallcaps sub sup uppercase lowercase voffset width cspace allcaps page pos sprite br nbsp space quad font-weight strike").Split(' '));

    static string TagName(string tag)
    {
        int i = 1; if (i < tag.Length && tag[i] == '/') i++;
        int st = i;
        while (i < tag.Length && tag[i] != '=' && tag[i] != ' ' && tag[i] != '>') i++;
        return tag.Substring(st, i - st).ToLowerInvariant();
    }

    static List<Item> Tokenize(string s)
    {
        var items = new List<Item>();
        var stack = new List<string>();
        string low = s.ToLowerInvariant();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<')
            {
                int e = s.IndexOf('>', i);
                if (e > i && e - i < 80)
                {
                    string tag = s.Substring(i, e - i + 1);
                    string name = TagName(tag);
                    if (!known.Contains(name)) { i = e; continue; }
                    if (tag.Length > 2 && tag[1] == '/')
                    {
                        for (int k = stack.Count - 1; k >= 0; k--) if (TagName(stack[k]) == name) { stack.RemoveRange(k, stack.Count - k); break; }
                    }
                    else if (name.Length > 0 && low.IndexOf("</" + name, e) >= 0)
                    {
                        stack.Add(tag);
                    }
                    else
                    {
                        items.Add(new Item { text = tag, type = TN, atomic = true, stack = new List<string>(stack) });
                    }
                    i = e; continue;
                }
            }
            if (IsMark(c) && items.Count > 0 && !items[items.Count - 1].atomic) { items[items.Count - 1].text += c; continue; }
            var it = new Item { text = c.ToString(), ch = c, stack = new List<string>(stack) };
            if (IsArabicLetter(c)) it.type = TR;
            else if ((c >= '0' && c <= '9') || (c >= '\u0660' && c <= '\u0669') || (c >= '\u06F0' && c <= '\u06F9')) it.type = TEN;
            else if (char.IsLetter(c)) it.type = TL;
            else it.type = TN;
            items.Add(it);
        }
        return items;
    }

    static void Shape(List<Item> items)
    {
        InitTables();
        int n = items.Count;
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            if (it.type != TR || it.atomic) continue;
            int[] fm; if (!forms.TryGetValue(it.ch, out fm)) continue;
            Item prev = i > 0 && items[i - 1].type == TR && !items[i - 1].atomic ? items[i - 1] : null;
            bool prevJoin = prev != null && prev.ch != 0 && CanJoinNext(prev.ch) && CanJoinPrev(it.ch);
            if (prev != null && prev.text.Length > 0 && prev.ch == '\0') prevJoin = false;
            Item next = i + 1 < n && items[i + 1].type == TR && !items[i + 1].atomic ? items[i + 1] : null;
            // lam + alef ligature
            if (it.ch == '\u0644' && next != null && (next.ch == '\u0627' || next.ch == '\u0623' || next.ch == '\u0625' || next.ch == '\u0622'))
            {
                int iso = next.ch == '\u0627' ? 0xFEFB : next.ch == '\u0623' ? 0xFEF7 : next.ch == '\u0625' ? 0xFEF9 : 0xFEF5;
                string marks = it.text.Substring(1) + next.text.Substring(1);
                it.ch = '\0'; it.text = ((char)(prevJoin ? iso + 1 : iso)).ToString() + marks;
                items.RemoveAt(i + 1); n--;
                continue;
            }
            bool nextJoin = next != null && CanJoinNext(it.ch) && CanJoinPrev(next.ch);
            int form = 0; // iso
            if (it.ch == '\u0640') { continue; }
            if (IsDual(it.ch)) form = prevJoin && nextJoin ? 3 : prevJoin ? 1 : nextJoin ? 2 : 0;
            else form = prevJoin ? 1 : 0;
            int code = fm[form]; if (code == 0) code = fm[0];
            string marks2 = it.text.Substring(1);
            it.ch = (char)code; it.text = ((char)code).ToString() + marks2;
        }
    }

    // original joining chars are needed for neighbours, so shape against a snapshot of originals
    static void ShapeSafe(List<Item> items)
    {
        InitTables();
        int n = items.Count;
        var orig = new char[n];
        for (int i = 0; i < n; i++) orig[i] = items[i].atomic ? '\0' : items[i].ch;
        var outItems = new List<Item>();
        for (int i = 0; i < n; i++)
        {
            var it = items[i];
            if (it.type != TR || it.atomic || !forms.ContainsKey(orig[i])) { outItems.Add(it); continue; }
            bool prevJoin = i > 0 && items[i - 1].type == TR && !items[i - 1].atomic && forms.ContainsKey(orig[i - 1]) && CanJoinNext(orig[i - 1]) && CanJoinPrev(orig[i]);
            bool hasNext = i + 1 < n && items[i + 1].type == TR && !items[i + 1].atomic && forms.ContainsKey(orig[i + 1]);
            string marks = it.text.Substring(1);
            if (orig[i] == '\u0644' && hasNext && (orig[i + 1] == '\u0627' || orig[i + 1] == '\u0623' || orig[i + 1] == '\u0625' || orig[i + 1] == '\u0622'))
            {
                char a = orig[i + 1];
                int iso = a == '\u0627' ? 0xFEFB : a == '\u0623' ? 0xFEF7 : a == '\u0625' ? 0xFEF9 : 0xFEF5;
                it.join = prevJoin; it.ch = (char)(prevJoin ? iso + 1 : iso); it.text = it.ch.ToString() + marks + items[i + 1].text.Substring(1);
                outItems.Add(it); i++; continue;
            }
            bool nextJoin = hasNext && CanJoinNext(orig[i]) && CanJoinPrev(orig[i + 1]);
            int[] fm = forms[orig[i]];
            int form;
            if (orig[i] == '\u0640') form = 0;
            else if (IsDual(orig[i])) form = prevJoin && nextJoin ? 3 : prevJoin ? 1 : nextJoin ? 2 : 0;
            else form = prevJoin ? 1 : 0;
            int code = fm[form]; if (code == 0) code = fm[0];
            it.join = prevJoin && orig[i] != '\u0640'; it.ch = (char)code; it.text = ((char)code).ToString() + marks;
            outItems.Add(it);
        }
        items.Clear(); items.AddRange(outItems);
    }

    static char MirrorChar(char c)
    {
        switch (c)
        {
            case '(': return ')'; case ')': return '(';
            case '[': return ']'; case ']': return '[';
            case '{': return '}'; case '}': return '{';
            case '<': return '>'; case '>': return '<';
            case '\u00AB': return '\u00BB'; case '\u00BB': return '\u00AB';
        }
        return c;
    }

    static void Order(List<Item> items)
    {
        int n = items.Count;
        if (n == 0) return;
        var t = new int[n];
        for (int i = 0; i < n; i++) t[i] = items[i].type;
        // number separators between digits
        for (int i = 1; i + 1 < n; i++)
            if (t[i] == TN && !items[i].atomic && (items[i].ch == '.' || items[i].ch == ',' || items[i].ch == ':' || items[i].ch == '/') && t[i - 1] == TEN && t[i + 1] == TEN) t[i] = TEN;
        for (int i = 1; i < n; i++)
            if (t[i] == TN && !items[i].atomic && items[i].ch == '%' && t[i - 1] == TEN) t[i] = TEN;
        // W7: digits after Latin context are Latin
        int lastStrong = TR;
        for (int i = 0; i < n; i++)
        {
            if (t[i] == TL) lastStrong = TL; else if (t[i] == TR) lastStrong = TR;
            else if (t[i] == TEN && lastStrong == TL) t[i] = TL;
        }
        // neutrals
        var dir = new int[n];
        for (int i = 0; i < n; i++)
        {
            if (t[i] != TN) { dir[i] = (t[i] == TL) ? TL : TR; continue; }
            int j = i; while (j < n && t[j] == TN) j++;
            int left = i > 0 ? dir[i - 1] : TR;
            int right = j < n ? (t[j] == TL ? TL : TR) : TR;
            int d = left == right ? left : TR;
            for (int k = i; k < j; k++) dir[k] = d;
            i = j - 1;
        }
        int max = 0;
        for (int i = 0; i < n; i++)
        {
            int lv = dir[i] == TR ? (t[i] == TEN ? 2 : 1) : 2;
            if (t[i] == TL || t[i] == TEN) lv = 2;
            items[i].level = lv; if (lv > max) max = lv;
            if (lv == 1 && !items[i].atomic && items[i].text.Length == 1 && items[i].type == TN) items[i].text = MirrorChar(items[i].ch).ToString();
        }
        for (int lv = max; lv >= 1; lv--)
        {
            int i = 0;
            while (i < n)
            {
                if (items[i].level >= lv)
                {
                    int j = i; while (j < n && items[j].level >= lv) j++;
                    items.Reverse(i, j - i);
                    i = j;
                }
                else i++;
            }
        }
    }

    static string Emit(List<Item> items)
    {
        var sb = new StringBuilder();
        var cur = new List<string>();
        foreach (var it in items)
        {
            int k = 0;
            while (k < cur.Count && k < it.stack.Count && cur[k] == it.stack[k]) k++;
            for (int c = cur.Count - 1; c >= k; c--) sb.Append("</").Append(TagName(cur[c])).Append('>');
            cur.RemoveRange(k, cur.Count - k);
            for (int c = k; c < it.stack.Count; c++) { sb.Append(it.stack[c]); cur.Add(it.stack[c]); }
            if (it.join) sb.Append("<cspace=-0.05em>").Append(it.text).Append("</cspace>"); else sb.Append(it.text);
        }
        for (int c = cur.Count - 1; c >= 0; c--) sb.Append("</").Append(TagName(cur[c])).Append('>');
        return sb.ToString();
    }

    static bool AutoWidth(TMP_Text t)
    {
        Transform p = t.transform;
        for (int i = 0; i < 4 && p != null; i++, p = p.parent)
        {
            var c = p.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            if (c != null && c.horizontalFit != UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained) return true;
            if (i < 2 && p.parent != null)
            {
                var h = p.parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (h != null && h.childControlWidth) return true;
            }
        }
        return false;
    }

    static bool wrapSkipped;
    static List<List<Item>> Wrap(TMP_Text t, List<Item> items)
    {
        wrapSkipped = false;
        var lines = new List<List<Item>>();
        float avail = 0;
        try { avail = t.rectTransform.rect.width - t.margin.x - t.margin.z; } catch { }
        // never wrap narrower than the widest this label has been: our own line breaks
        // shrink content-sized labels, which would otherwise feed back into an endless loop
        var afx = t.GetComponent<ArFix>();
        if (afx != null) { if (avail > afx.maxAvail) afx.maxAvail = avail; else avail = afx.maxAvail; }
        bool canWrap = avail > 110 && t.enableWordWrapping && !AutoWidth(t);
        if (!canWrap) { wrapSkipped = true; lines.Add(items); return lines; }
        if (t.GetPreferredValues(Emit(items)).x <= avail) { lines.Add(items); return lines; }
        // words
        var cur = new List<Item>();
        int i = 0, n = items.Count;
        while (i < n)
        {
            int j = i; while (j < n && !(items[j].type == TN && !items[j].atomic && items[j].ch == ' ')) j++;
            var word = items.GetRange(i, j - i);
            var trial = new List<Item>(cur);
            if (trial.Count > 0) trial.Add(Space(items, i));
            trial.AddRange(word);
            if (cur.Count > 0 && t.GetPreferredValues(Emit(trial)).x > avail)
            {
                lines.Add(cur); cur = new List<Item>(word);
            }
            else cur = trial;
            i = j + 1;
        }
        if (cur.Count > 0) lines.Add(cur);
        return lines;
    }
    static Item Space(List<Item> items, int nextWordStart)
    {
        var st = nextWordStart - 1 >= 0 ? items[nextWordStart - 1].stack : new List<string>();
        return new Item { text = " ", ch = ' ', type = TN, stack = st };
    }

    static string Layout(TMP_Text t, string s)
    {
        string[] paras = s.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder();
        bool anySkipped = false;
        for (int p = 0; p < paras.Length; p++)
        {
            if (p > 0) sb.Append('\n');
            if (paras[p].Length == 0) continue;
            var items = Tokenize(paras[p]);
            ShapeSafe(items);
            var wrapped = Wrap(t, items);
            anySkipped |= wrapSkipped;
            foreach (var line in wrapped)
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append('\n');
                Order(line);
                sb.Append(Emit(line));
            }
        }
        wrapSkipped = anySkipped;
        return sb.ToString();
    }

    static TMP_FontAsset upright;
    static TMP_FontAsset Upright()
    {
        if (upright != null) return upright;
        TMP_FontAsset any = null;
        foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (f == null || f.name == "ARFont" || f.name.IndexOf("Italic", StringComparison.OrdinalIgnoreCase) >= 0 || f.name.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (f.name == "DefaultFont") { upright = f; return f; }
            if (any == null) any = f;
        }
        upright = any; return any;
    }
    public static string Relayout(TMP_Text t, string s) { return Layout(t, s); }

    // hook called from TMP_Text.text setter and SetText
    public static string Process(TMP_Text t, string s)
    {
        try
        {
            if (t == null || string.IsNullOrEmpty(s)) return s;
            if (!HasLogicalArabic(s)) return s;
            try { if (t.margin.z < 6f && t.rectTransform.rect.width > 150f) t.margin = new Vector4(t.margin.x, t.margin.y, 6f, t.margin.w); } catch { }
            string r = Layout(t, s);
            var fx = t.GetComponent<ArFix>();
            if (fx == null) fx = t.gameObject.AddComponent<ArFix>();
            fx.t = t; fx.logical = s; fx.lastSet = r;
            fx.pending = wrapSkipped && s.IndexOf('\n') < 0;
            try
            {
                if (!fx.fontFixed && t.font != null && (t.font.name.IndexOf("Italic", StringComparison.OrdinalIgnoreCase) >= 0 || (t.fontStyle & FontStyles.Italic) != 0))
                {
                    var up = Upright();
                    if (up != null && up != t.font) { t.font = up; fx.matFixed = false; }
                    t.fontStyle &= ~FontStyles.Italic;
                    fx.fontFixed = true;
                }
            }
            catch (Exception e1) { Debug.Log("[ArabicFont] italic: " + e1.Message); }
            t.isRightToLeftText = false;
            try
            {
                var m = t.fontSharedMaterial;
                if (m != null && !fx.matFixed && (m.HasProperty("_FaceDilate") && m.GetFloat("_FaceDilate") > 0.15f
                    || m.HasProperty("_UnderlayDilate") && m.GetFloat("_UnderlayDilate") > 0.15f
                    || m.HasProperty("_OutlineWidth") && m.GetFloat("_OutlineWidth") > 0.25f))
                {
                    var mi = t.fontMaterial;
                    if (mi != null)
                    {
                        if (mi.HasProperty("_FaceDilate")) mi.SetFloat("_FaceDilate", 0.15f);
                        if (mi.HasProperty("_UnderlayDilate")) mi.SetFloat("_UnderlayDilate", 0f);
                        if (mi.HasProperty("_OutlineWidth") && mi.GetFloat("_OutlineWidth") > 0.25f) mi.SetFloat("_OutlineWidth", 0.05f);
                        if (mi.HasProperty("_UnderlaySoftness")) mi.SetFloat("_UnderlaySoftness", 0f);
                        if (mi.HasProperty("_OutlineSoftness")) mi.SetFloat("_OutlineSoftness", 0f);
                        fx.matFixed = true;
                    }
                }
            }
            catch { }
            bool rotated = false;
            try { rotated = Mathf.Abs(Mathf.DeltaAngle(0f, t.transform.eulerAngles.z)) > 5f; } catch { }
            if (rotated)
            {
                // rotated labels (column headers) keep their original anchor so they stay above their column
                switch (t.alignment)
                {
                    case TextAlignmentOptions.Right:
                    case TextAlignmentOptions.TopRight:
                    case TextAlignmentOptions.BottomRight:
                    case TextAlignmentOptions.BaselineRight:
                    case TextAlignmentOptions.MidlineRight:
                    case TextAlignmentOptions.CaplineRight:
                        t.alignment = Mirror(t.alignment); break;
                }
                return r;
            }
            switch (t.alignment)
            {
                case TextAlignmentOptions.Left:
                case TextAlignmentOptions.TopLeft:
                case TextAlignmentOptions.BottomLeft:
                case TextAlignmentOptions.BaselineLeft:
                case TextAlignmentOptions.MidlineLeft:
                case TextAlignmentOptions.CaplineLeft:
                    t.alignment = Mirror(t.alignment); break;
                case TextAlignmentOptions.Justified: t.alignment = TextAlignmentOptions.Right; break;
                case TextAlignmentOptions.TopJustified: t.alignment = TextAlignmentOptions.TopRight; break;
                case TextAlignmentOptions.BottomJustified: t.alignment = TextAlignmentOptions.BottomRight; break;
                case TextAlignmentOptions.BaselineJustified: t.alignment = TextAlignmentOptions.BaselineRight; break;
                case TextAlignmentOptions.MidlineJustified: t.alignment = TextAlignmentOptions.MidlineRight; break;
                case TextAlignmentOptions.CaplineJustified: t.alignment = TextAlignmentOptions.CaplineRight; break;
            }
            if ((r.IndexOf('\n') >= 0 || (t.enableWordWrapping && t.rectTransform.rect.width > 150f)) && t.lineSpacing < 25f) t.lineSpacing = 25f;
            return r;
        }
        catch (Exception e) { Debug.LogError("[ArabicFont] Process: " + e); return s; }
    }
}
