using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;

namespace OperatorJp
{
    // Windows の日本語フォントから動的な TMP フォントを作り、ゲーム内のすべての TextMeshPro フォントの補助(フォールバック)に登録する。
    // ゲームの日本語フォント(SourceHanSans)は公式訳で使う字だけの部分セットなので、それ以外の字が □ になる。
    [BepInPlugin("local.opjp.fontfix", "FontFix", "0.1.0")]
    public class FontFix : BaseUnityPlugin
    {
        // 上から順に試す Windows の日本語フォント
        private static readonly (string family, string style)[] SystemFonts =
        {
            ("Yu Gothic UI", "Regular"),
            ("Yu Gothic", "Regular"),
            ("Meiryo", "Regular"),
            ("BIZ UDGothic", "Regular"),
            ("MS Gothic", "Regular"),
        };
        private readonly HashSet<int> _patched = new HashSet<int>();
        private bool _fontTried;
        private TMP_FontAsset _japanese;

        private void Awake()
        {
            SceneManager.sceneLoaded += (scene, _) => Patch("scene:" + scene.name);
            StartCoroutine(PatchPeriodically());
        }

        // シーンの途中で読み込まれるフォントもあるので、定期的に見直す
        private IEnumerator PatchPeriodically()
        {
            while (true)
            {
                yield return new WaitForSeconds(5f);
                Patch(null);
            }
        }

        // 必要な字をその場で描き足す動的フォントを作る。
        // (XUnity 同梱のフォントバンドルは TMP の版が古く、補助にしても字を引けなかった)
        private TMP_FontAsset FindJapaneseFont()
        {
            if (_fontTried) return _japanese;
            _fontTried = true;
            foreach (var (family, style) in SystemFonts)
            {
                var font = TMP_FontAsset.CreateFontAsset(family, style, 90);
                if (font == null) continue;
                font.name = "OPJP " + family;
                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                if (!font.HasCharacter('あ', false, true)) continue;
                _japanese = font;
                Logger.LogInfo($"日本語フォントを作りました: {family} {style}");
                return _japanese;
            }
            Logger.LogWarning("Windows の日本語フォントから日本語フォントを作れませんでした");
            return null;
        }

        // 禁則処理: 行頭に置かない文字(句読点・閉じかっこ・小書きの仮名・長音など)と、行末に置かない文字(開きかっこ)
        private const string NotAtLineStart = "、。，．・：；？！゛゜ヽヾゝゞ々ー」』）】〕〉》］｝〟’”ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶ…‥!?)]}";
        private const string NotAtLineEnd = "「『（【〔〈《［｛〝‘“([{";
        private bool _kinsokuDone;

        // ゲームの TextMeshPro の禁則一覧に日本語の文字を足す(一覧の型は TMP の版によって違うので、どちらでも足せるようにする)
        private void AddKinsoku()
        {
            if (_kinsokuDone) return;
            _kinsokuDone = true;
            var table = TMP_Settings.linebreakingRules;
            if (table == null)
            {
                Logger.LogWarning("TMP の禁則一覧が見つかりません");
                return;
            }
            var added = AddTo(table, "leadingCharacters", NotAtLineStart) + AddTo(table, "followingCharacters", NotAtLineEnd);
            Logger.LogInfo($"禁則処理の文字を {added} 個足しました");
        }

        private static int AddTo(object table, string field, string chars)
        {
            var set = table.GetType().GetField(field)?.GetValue(table);
            var added = 0;
            foreach (var c in chars)
            {
                switch (set)
                {
                    case Dictionary<int, char> dict when !dict.ContainsKey(c):
                        dict.Add(c, c);
                        added++;
                        break;
                    case HashSet<uint> hash when hash.Add(c):
                        added++;
                        break;
                    case HashSet<int> hashInt when hashInt.Add(c):
                        added++;
                        break;
                }
            }
            return added;
        }

        // 繁体字用のフォント(端末画面の SarasaMonoTC、エンディング字幕の匯文明朝體 など)は句読点が文字枠の中央に付く。
        // 日本語設定のときは、その字形を文字枠の左下へ動かす。
        // (フォントから字を外す方法は、動的フォントが元のフォントファイルから字を描き足してしまうので効かなかった)
        private const string LowPunctuation = "、。，．";
        private readonly HashSet<Glyph> _checkedGlyphs = new HashSet<Glyph>();

        private bool MoveCenteredPunctuation()
        {
            if (LocalizationManager.CurrentLanguageCode != "ja") return false;
            var moved = new List<string>();
            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font == _japanese) continue;
                // 動的フォントは、画面に出る前に句読点を描き足しておいて、最初から左下に出す
                if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic) font.TryAddCharacters(LowPunctuation);
                var table = font.characterLookupTable;
                if (table == null) continue;
                var size = font.faceInfo.pointSize;
                var changed = false;
                foreach (var c in LowPunctuation)
                {
                    if (!table.TryGetValue(c, out var character) || character.glyph == null) continue;
                    var glyph = character.glyph;
                    if (!_checkedGlyphs.Add(glyph)) continue;
                    var m = glyph.metrics;
                    var left = m.horizontalBearingX + m.width / 2 < m.horizontalAdvance * 0.4f;
                    var low = m.horizontalBearingY - m.height < size * 0.15f;
                    if (left && low) continue;
                    glyph.metrics = new GlyphMetrics(m.width, m.height, m.horizontalAdvance * 0.08f, m.height - size * 0.04f, m.horizontalAdvance);
                    changed = true;
                }
                if (changed) moved.Add(font.name);
            }
            if (moved.Count > 0) Logger.LogInfo($"句読点を左下に動かしたフォント: {string.Join(", ", moved)}");
            return moved.Count > 0;
        }

        private void Patch(string reason)
        {
            AddKinsoku();
            if (_japanese != null && MoveCenteredPunctuation()) RedrawAll();
            var japanese = FindJapaneseFont();
            if (japanese == null) return;
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();

            // 補助フォントの先頭に入れる。後ろだと、先に並んでいる中国語フォント(SourceHanSansSC/TC など)の
            // 「。」「、」が使われ、句読点が文字枠の中央に表示される
            var global = TMP_Settings.fallbackFontAssets;
            if (global != null)
            {
                global.Remove(japanese);
                global.Insert(0, japanese);
            }

            var added = 0;
            foreach (var font in fonts)
            {
                if (font == japanese || !_patched.Add(font.GetInstanceID())) continue;
                if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                font.fallbackFontAssetTable.Remove(japanese);
                font.fallbackFontAssetTable.Insert(0, japanese);
                added++;
            }
            if (added > 0)
            {
                RedrawAll();
                Logger.LogInfo($"[{reason ?? "定期"}] {added} 個のフォントに日本語フォントを補助として登録しました");
            }
            ReportMissingGlyphs();
        }

        // フォントを変えただけでは表示中のテキストが描き直されないので、全部描き直させる
        private static void RedrawAll()
        {
            foreach (var text in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (text.gameObject.scene.IsValid()) text.SetAllDirty();
            }
        }

        // 補助を付けても表示できない字がある欄をログに出す。同じ欄・同じ文は一度しか調べない
        private readonly HashSet<(int, int)> _checked = new HashSet<(int, int)>();

        private void ReportMissingGlyphs()
        {
            foreach (var text in FindObjectsOfType<TMP_Text>())
            {
                if (text.font == null || string.IsNullOrEmpty(text.text)) continue;
                if (!_checked.Add((text.GetInstanceID(), text.text.GetHashCode()))) continue;
                ReportPunctuationFont(text);
                if (text.font.HasCharacters(text.text, out uint[] missing, true, true) || missing == null || missing.Length == 0) continue;
                var chars = new string(missing.Distinct().Take(10).Select(c => (char)c).ToArray());
                var fallbacks = text.font.fallbackFontAssetTable == null ? 0 : text.font.fallbackFontAssetTable.Count;
                Logger.LogWarning($"表示できない字: '{chars}' 欄={PathOf(text.transform)} フォント={text.font.name} 補助={fallbacks} 幅={text.rectTransform.rect.width:0} 文={Short(text.text)}");
            }
        }

        // 「。」がどのフォントから引かれているかを、フォントの組み合わせごとに1回だけログに出す(句読点の位置の調査用)
        private readonly HashSet<string> _punctReported = new HashSet<string>();

        private void ReportPunctuationFont(TMP_Text text)
        {
            if (text.text.IndexOf('。') < 0) return;
            var source = text.font.HasCharacter('。', false, false) ? text.font.name : null;
            if (source == null && text.font.fallbackFontAssetTable != null)
            {
                source = text.font.fallbackFontAssetTable.FirstOrDefault(f => f != null && f.HasCharacter('。', false, true))?.name;
            }
            var key = text.font.name + "|" + source;
            if (_punctReported.Add(key))
            {
                Logger.LogInfo($"「。」の出どころ: 本文フォント={text.font.name} → {source ?? "見つからない"}(例: {Short(text.text)})");
            }
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

        private static string Short(string s) => s.Length <= 40 ? s : s.Substring(0, 40) + "…";
    }
}
