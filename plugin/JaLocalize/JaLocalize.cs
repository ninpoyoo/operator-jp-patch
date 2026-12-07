using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using I2.Loc;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OperatorJp
{
    // 1. BepInEx/opjp/ja_terms.json の訳を I2 Localization の日本語欄に流し込む
    // 2. 設定の言語一覧で日本語を選べるようにする(配布版の制限を外し、無ければ追加する)
    [BepInPlugin("local.opjp.jalocalize", "JaLocalize", "0.1.0")]
    public class JaLocalize : BaseUnityPlugin
    {
        private Dictionary<string, string> _terms = new Dictionary<string, string>();
        private readonly HashSet<LanguageSourceData> _filled = new HashSet<LanguageSourceData>();
        private readonly HashSet<int> _unlocked = new HashSet<int>();

        private void Awake()
        {
            var path = Path.Combine(Paths.BepInExRootPath, "opjp", "ja_terms.json");
            if (File.Exists(path))
            {
                _terms = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path));
                Logger.LogInfo($"訳を {_terms.Count} 件読み込みました: {path}");
            }
            else
            {
                Logger.LogWarning($"訳のファイルがありません: {path}");
            }
            SceneManager.sceneLoaded += (scene, _) => Apply();
            StartCoroutine(ApplyPeriodically());
        }

        // 設定やソースが後から読み込まれることがあるので、定期的に見直す
        private IEnumerator ApplyPeriodically()
        {
            while (true)
            {
                Apply();
                yield return new WaitForSeconds(3f);
            }
        }

        private void Apply()
        {
            var changed = FillJapanese();
            UnlockJapaneseSetting();
            if (changed) LocalizationManager.LocalizeAll(true);
        }

        private bool FillJapanese()
        {
            LocalizationManager.UpdateSources();
            var changed = false;
            foreach (var source in LocalizationManager.Sources)
            {
                if (_filled.Contains(source)) continue;
                var ja = source.GetLanguageIndex("Japanese", true, false);
                if (ja < 0) continue;
                source.mLanguages[ja].SetEnabled(true);

                var count = 0;
                foreach (var term in source.mTerms)
                {
                    if (!_terms.TryGetValue(term.Term, out var text)) continue;
                    if (term.Languages.Length <= ja)
                    {
                        var grown = new string[source.mLanguages.Count];
                        term.Languages.CopyTo(grown, 0);
                        term.Languages = grown;
                    }
                    // ja_terms.json には公式訳の無い項目と、公式訳を上書きする項目だけが入っている
                    term.Languages[ja] = text;
                    count++;
                }
                _filled.Add(source);
                source.UpdateDictionary(true);
                changed = true;
                Logger.LogInfo($"日本語欄に {count} 件を流し込みました(言語コード: {source.mLanguages[ja].Code})");
            }
            return changed;
        }

        private void UnlockJapaneseSetting()
        {
            foreach (var setting in Resources.FindObjectsOfTypeAll<SettingLanguage>())
            {
                if (!_unlocked.Add(setting.GetInstanceID())) continue;

                var before = setting._languageRestrictions?.Length ?? 0;
                if (setting._languageRestrictions != null)
                {
                    setting._languageRestrictions = setting._languageRestrictions
                        .Where(r => r._languageToRemove != SystemLanguage.Japanese).ToArray();
                }
                var removed = before - (setting._languageRestrictions?.Length ?? 0);

                var values = setting._possibleValues?.ToList() ?? new List<DataWrapperLanguage>();
                Logger.LogInfo("設定の言語候補: " + string.Join(", ", values.Select(v => $"{v.Data._language}({v.Data._code})")));
                if (!values.Any(v => v.Data._language == SystemLanguage.Japanese))
                {
                    // DataWrapperLanguage は JsonUtility の JSON 文字列から作る
                    var descriptor = new LanguageDescriptor
                    {
                        _language = SystemLanguage.Japanese,
                        _code = "ja",
                        _languageUserFriendly = "日本語",
                    };
                    values.Add(new DataWrapperLanguage(JsonUtility.ToJson(descriptor)));
                    setting._possibleValues = values.ToArray();
                    Logger.LogInfo("設定の言語候補に日本語を追加しました");
                }
                Logger.LogInfo($"日本語の制限を {removed} 件外しました");
            }
        }
    }
}
