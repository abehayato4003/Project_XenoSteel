using System;
using System.Collections.Generic;
using UnityEngine;

namespace XenoSteel.Units
{
    /// <summary>
    /// パイロットの通信台詞をCSVから読み込み、IDとカテゴリで取得する。
    /// </summary>
    public class XenoSteelPilotDialogueDatabase : MonoBehaviour
    {
        [Header("通信台詞CSV")]
        [SerializeField] private TextAsset dialogueCsv;

        private readonly Dictionary<string, List<string>> dialogueTable =
            new Dictionary<string, List<string>>();

        private void Awake()
        {
            LoadDialogue();
        }

        private void LoadDialogue()
        {
            dialogueTable.Clear();

            if (dialogueCsv == null)
            {
                Debug.LogError("通信台詞CSVが設定されていません。", this);
                return;
            }

            string[] lines = dialogueCsv.text.TrimStart('\uFEFF').Split('\n');

            // 先頭行はヘッダー
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                List<string> columns = ParseCsvLine(line);

                if (columns.Count < 3)
                {
                    Debug.LogWarning($"通信台詞CSVの形式が不正です。行番号: {i + 1}");
                    continue;
                }

                string pilotId = columns[0].Trim();
                string category = columns[1].Trim();
                string dialogue = columns[2].Trim();

                if (string.IsNullOrEmpty(pilotId) ||
                    string.IsNullOrEmpty(category) ||
                    string.IsNullOrEmpty(dialogue))
                {
                    continue;
                }

                string key = CreateKey(pilotId, category);

                if (!dialogueTable.TryGetValue(key, out List<string> dialogues))
                {
                    dialogues = new List<string>();
                    dialogueTable.Add(key, dialogues);
                }

                dialogues.Add(dialogue);
            }

            Debug.Log($"通信台詞を読み込みました。登録数: {dialogueTable.Count}");
        }

        /// <summary>
        /// パイロットIDとカテゴリに対応する台詞を取得する。
        /// 同じ組み合わせに複数の台詞がある場合はランダムに選ぶ。
        /// </summary>
        public string GetDialogue(string pilotId, string category)
        {
            if (string.IsNullOrEmpty(pilotId) ||
                string.IsNullOrEmpty(category))
            {
                return null;
            }

            string key = CreateKey(pilotId, category);

            if (!dialogueTable.TryGetValue(key, out List<string> dialogues) ||
                dialogues.Count == 0)
            {
                return null;
            }

            return dialogues[UnityEngine.Random.Range(0, dialogues.Count)];
        }

        private static string CreateKey(string pilotId, string category)
        {
            return $"{pilotId}|{category}";
        }

        /// <summary>
        /// カンマを含む台詞や、ダブルクォートで囲まれた項目に対応する。
        /// </summary>
        private static List<string> ParseCsvLine(string line)
        {
            var columns = new List<string>();
            var current = new System.Text.StringBuilder();
            bool insideQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (insideQuotes &&
                        i + 1 < line.Length &&
                        line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        insideQuotes = !insideQuotes;
                    }
                }
                else if (c == ',' && !insideQuotes)
                {
                    columns.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            columns.Add(current.ToString());
            return columns;
        }
    }
}