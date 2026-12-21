
using System.Collections.Generic;
using UnityEngine;

namespace XenoSteel.AI
{
    /// <summary>
    /// pilotdialogue.csvを読み込み、
    /// パイロットIDと通信カテゴリに対応するセリフを取得する。
    /// </summary>
    public class XenoSteelPilotDialogueDatabase : MonoBehaviour
    {
        private const string CsvResourcePath = "pilotdialogue";

        private readonly Dictionary<string, List<string>> dialogues =
            new Dictionary<string, List<string>>();

        private bool isLoaded;

        private void Awake()
        {
            LoadCsv();
        }

        public void LoadCsv()
        {
            dialogues.Clear();
            isLoaded = true;

            TextAsset csv = Resources.Load<TextAsset>(CsvResourcePath);

            if (csv == null)
            {
                Debug.LogError(
                    "pilotdialogue.csvが見つかりません。" +
                    "Assets/XenoSteel/Data/Resources/pilotdialogue.csv " +
                    "を確認してください。"
                );

                isLoaded = false;
                return;
            }

            string[] lines = csv.text.Split(
                new[] { "\r\n", "\n" },
                System.StringSplitOptions.None
            );

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();

                if (string.IsNullOrEmpty(line))
                    continue;

                string[] columns = line.Split(',');

                if (columns.Length < 3)
                {
                    Debug.LogWarning(
                        $"pilotdialogue.csvの{i + 1}行目を読み込めません。"
                    );
                    continue;
                }

                string pilotId = columns[0].Trim();
                string category = columns[1].Trim();
                string text = string.Join(
                    ",",
                    columns,
                    2,
                    columns.Length - 2
                ).Trim();

                string key = CreateKey(pilotId, category);

                if (!dialogues.ContainsKey(key))
                    dialogues[key] = new List<string>();

                dialogues[key].Add(text);
            }

            Debug.Log(
                $"パイロット通信データを読み込みました。" +
                $" 登録件数: {CountDialogues()}"
            );
        }

        public bool TryGetDialogue(
            string pilotId,
            string category,
            out string dialogue)
        {
            dialogue = null;

            if (!isLoaded ||
                string.IsNullOrWhiteSpace(pilotId) ||
                string.IsNullOrWhiteSpace(category))
            {
                return false;
            }

            string key = CreateKey(pilotId, category);

            if (!dialogues.TryGetValue(key, out List<string> lines) ||
                lines.Count == 0)
            {
                return false;
            }

            // 同じパイロット・カテゴリに複数のセリフがある場合、
            // 現段階では先頭のセリフを使用する。
            dialogue = lines[0];
            return true;
        }

        private string CreateKey(string pilotId, string category)
        {
            return $"{pilotId}|{category}";
        }

        private int CountDialogues()
        {
            int count = 0;

            foreach (List<string> lines in dialogues.Values)
                count += lines.Count;

            return count;
        }
    }
}
