using System.Collections.Generic; // 引入泛型集合，便于保存任意数量的通关记录。
using UnityEngine; // 引入 PlayerPrefs、JsonUtility、Debug。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public static class GameSaveSystem // 本地存档：记录每关通关状态，供开始游戏与关卡选择界面读取。
    {
        private const string CompletedLevelsKey = "GameSave.CompletedLevels"; // PlayerPrefs 中保存通关记录列表的键。

        private static HashSet<int> cachedCompletedLevels; // 运行时缓存，避免每帧反序列化字符串。
        private static bool saveLoaded; // 标记是否已经读过一次存档。

        public static bool IsLevelCompleted(int levelIndex) // 查询指定关卡是否已经通关。
        {
            EnsureLoaded(); // 先确保缓存已经准备好。
            return cachedCompletedLevels.Contains(levelIndex); // 直接查集合，速度快。
        }

        public static int CompletedCount // 对外提供已通关数量，关卡选择界面需要它做汇总展示。
        {
            get
            {
                EnsureLoaded(); // 先确保缓存已经准备好。
                return cachedCompletedLevels.Count; // 返回集合大小。
            }
        }

        public static void MarkLevelCompleted(int levelIndex) // 标记一关已经通关并立刻写盘。
        {
            if (levelIndex < 0) // 防御非法序号。
            {
                return; // 直接忽略。
            }

            EnsureLoaded(); // 先确保缓存已经准备好。

            if (cachedCompletedLevels.Add(levelIndex)) // 只有尚未通关时才需要保存。
            {
                SaveToDisk(); // 写入 PlayerPrefs，保证退出游戏后仍然保留。
            }
        }

        public static int GetNextPlayableLevel(int levelCount) // 根据通关记录找到下一个应该进入的关卡。
        {
            if (levelCount <= 0) // 没有关卡时直接返回零。
            {
                return 0; // 第一关兜底。
            }

            for (int index = 0; index < levelCount; index++) // 从头开始找第一关还没通关的。
            {
                if (!IsLevelCompleted(index)) // 这关还没通过。
                {
                    return index; // 它就是下一关。
                }
            }

            return levelCount - 1; // 全部通关后回到最后一关，方便玩家重玩。
        }

        private static void EnsureLoaded() // 第一次使用时读取存档并构建缓存。
        {
            if (saveLoaded) // 已经读过就直接返回。
            {
                return; // 避免重复解析。
            }

            saveLoaded = true; // 标记已经读取过。
            cachedCompletedLevels = new HashSet<int>(); // 创建空集合。

            if (!PlayerPrefs.HasKey(CompletedLevelsKey)) // 没有存档时。
            {
                return; // 保持空集合即可。
            }

            string json = PlayerPrefs.GetString(CompletedLevelsKey, string.Empty); // 取出保存的 JSON 字符串。

            if (string.IsNullOrWhiteSpace(json)) // 存档内容为空时。
            {
                return; // 保持空集合即可。
            }

            try // JsonUtility 解析失败时会抛异常，这里转成日志。
            {
                CompletedLevelData data = JsonUtility.FromJson<CompletedLevelData>(json); // 解析存档。

                if (data == null || data.Indices == null) // 存档内容不完整时。
                {
                    return; // 保持空集合。
                }

                for (int index = 0; index < data.Indices.Length; index++) // 逐个加入缓存。
                {
                    cachedCompletedLevels.Add(data.Indices[index]); // 直接放进集合，重复的会自动忽略。
                }
            }
            catch (System.Exception exception) // 捕获解析错误。
            {
                Debug.LogWarning($"读取通关存档失败，已重置为空存档。{exception.Message}"); // 输出警告而不是报错，避免阻塞玩家。
            }
        }

        private static void SaveToDisk() // 把当前通关集合写回 PlayerPrefs。
        {
            CompletedLevelData data = new CompletedLevelData // 准备可序列化对象。
            {
                Indices = new List<int>(cachedCompletedLevels).ToArray() // 把集合转成数组。
            };

            string json = JsonUtility.ToJson(data); // 序列化为 JSON 字符串。
            PlayerPrefs.SetString(CompletedLevelsKey, json); // 写入本地。
            PlayerPrefs.Save(); // 立刻保存到磁盘，避免依赖退出时的自动写入。
        }

        [System.Serializable] // 标记为可序列化，JsonUtility 才能处理。
        private sealed class CompletedLevelData // 存档内部格式：只保存一串关卡序号。
        {
            public int[] Indices = new int[0]; // 已通关关卡的索引列表。
        }
    }
}
