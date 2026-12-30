using System; // 引入基础类型，用于空数组和日志拼接。
using System.Collections.Generic; // 引入泛型集合，用来保存解析后的关卡列表。
using UnityEngine; // 引入 Unity 的 Resources、TextAsset 和 Debug。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public static class LevelLibrary // 关卡库：负责把关卡数据文件解析成运行时可以直接使用的 LevelDefinition。
    {
        private const string CatalogResourcePath = "Levels/levels"; // Resources 下的相对路径，对应 Assets/Game/Resources/Levels/levels.json。

        private static List<LevelDefinition> cachedLevels; // 解析结果缓存，保证所有关卡只构建一次。
        private static string cachedCatalogError; // 记录最近一次加载失败的原因，方便界面或调试工具读取。

        public static int Count // 对外提供关卡总数。
        {
            get
            {
                EnsureLoaded(); // 先确保关卡已经解析完成。
                return cachedLevels.Count; // 返回数量。
            }
        }

        public static string CatalogError => cachedCatalogError ?? string.Empty; // 对外提供加载错误，空字符串表示没有错误。

        public static bool HasLevel(int index) // 判断某个序号是否存在关卡。
        {
            EnsureLoaded(); // 先确保关卡已经解析完成。
            return index >= 0 && index < cachedLevels.Count; // 序号必须落在有效区间内。
        }

        public static LevelDefinition GetLevel(int index) // 取得指定序号的关卡。
        {
            EnsureLoaded(); // 先确保关卡已经解析完成。

            if (cachedLevels.Count == 0) // 如果一关都没解析成功。
            {
                Debug.LogError($"关卡库是空的，请检查 Resources/{CatalogResourcePath}.json 是否存在且格式正确。{CatalogError}"); // 输出明确错误。
                return null; // 返回空。
            }

            if (!HasLevel(index)) // 序号越界时不让调用方拿到空引用。
            {
                Debug.LogWarning($"关卡序号 {index} 不存在，已回退到第 0 关。"); // 提醒调用方。
                return cachedLevels[0]; // 回退到第一关。
            }

            return cachedLevels[index]; // 返回对应关卡。
        }

        public static string GetDisplayName(int index) // 提供只读接口，让关卡选择界面不需要处理空引用。
        {
            LevelDefinition level = GetLevel(index); // 取出关卡。
            return level != null ? level.DisplayName : "未命名关卡"; // 没有数据时返回安全占位名。
        }

        public static void Reload() // 开发期强制重新读取数据文件，方便改完 JSON 后不重启编辑器就能验证。
        {
            cachedLevels = null; // 清空缓存。
            cachedCatalogError = null; // 清空错误。
            EnsureLoaded(); // 立即重新加载。
        }

        private static void EnsureLoaded() // 只在第一次访问时构建关卡列表。
        {
            if (cachedLevels != null) // 已经构建过就直接返回。
            {
                return; // 避免重复解析。
            }

            cachedLevels = new List<LevelDefinition>(); // 创建列表。
            cachedCatalogError = string.Empty; // 先假设没有错误。
            LevelSource[] sources = LoadSources(); // 从 JSON 文件读取所有关卡的原始数据。

            for (int index = 0; index < sources.Length; index++) // 逐个校验并解析。
            {
                if (LevelDefinition.TryCreate(sources[index], out LevelDefinition level, out string error)) // 数据合法时。
                {
                    cachedLevels.Add(level); // 加入可用关卡列表。
                }
                else // 数据有问题时。
                {
                    Debug.LogError($"第 {index} 个关卡「{sources[index].DisplayName}」数据有误：{error}"); // 输出具体原因，方便定位。
                }
            }

            ReportSolvability(); // 全部解析完成后立刻做一次可解性自检，把无解的关卡直接暴露出来。
        }

        private static void ReportSolvability() // 对所有关卡跑一遍可解性校验，并汇总成一条日志。
        {
            if (cachedLevels.Count == 0) // 一关都没有就没必要自检了。
            {
                return; // 直接返回。
            }

            System.Text.StringBuilder summary = new System.Text.StringBuilder(); // 汇总每一关的最少旋转次数。
            int unsolvableCount = 0; // 记录无解的关卡数量。

            for (int index = 0; index < cachedLevels.Count; index++) // 逐关校验。
            {
                LevelDefinition level = cachedLevels[index]; // 取出当前关卡。
                LevelValidator.Result result = LevelValidator.Validate(level); // 跑一次可解性校验。

                if (!result.IsSolvable) // 无解的关卡是最严重的错误，因为它会让玩家永远卡住却没有任何报错。
                {
                    unsolvableCount++; // 计数加一。
                    Debug.LogError($"关卡自检：第 {index + 1} 关「{level.DisplayName}」没有解，请检查关卡数据。"); // 明确报错并指出是哪一关。
                    continue; // 继续检查下一关。
                }

                if (summary.Length > 0) // 不是第一条时补一个分隔符。
                {
                    summary.Append("，"); // 加上中文顿号。
                }

                summary.Append($"第 {index + 1} 关 {result.MinimumClicks} 步"); // 记录这一关的最少旋转次数。
            }

            if (unsolvableCount == 0) // 全部可解时只输出一条简洁日志，避免刷屏。
            {
                Debug.Log($"关卡自检通过：{cachedLevels.Count} 关全部可解（最少旋转次数：{summary}）。"); // 输出汇总结果。
            }
        }

        private static LevelSource[] LoadSources() // 从 Resources 读取 JSON 并转换成 LevelSource 数组。
        {
            LevelSource[] jsonSources = TryLoadJsonSources(); // 先尝试从 JSON 数据文件读取关卡。

            if (jsonSources != null && jsonSources.Length > 0) // JSON 文件可用时优先使用文件里的数据。
            {
                return jsonSources; // 直接返回文件中的关卡列表。
            }

            Debug.LogWarning($"关卡 JSON 加载失败（{cachedCatalogError}），已回退到内置关卡数据。"); // 明确告知回退原因，方便排查。
            return BuiltInSources(); // 文件缺失或损坏时使用代码内置关卡兜底，保证游戏永远可玩。
        }

        private static LevelSource[] TryLoadJsonSources() // 尝试从 Resources 里的 levels.json 解析关卡。
        {
            TextAsset jsonAsset = Resources.Load<TextAsset>(CatalogResourcePath); // 加载关卡文本资源。

            if (jsonAsset == null) // 文件不存在时。
            {
                cachedCatalogError = $"找不到 Resources/{CatalogResourcePath}.json。"; // 记录失败原因。
                return null; // 报告失败。
            }

            try // JSON 解析失败会抛异常，这里统一捕获并转成错误记录。
            {
                LevelCatalog catalog = JsonUtility.FromJson<LevelCatalog>(jsonAsset.text); // 把文本解析成关卡目录对象。

                if (catalog == null || catalog.Levels == null || catalog.Levels.Length == 0) // 内容为空或结构不对时。
                {
                    cachedCatalogError = "关卡 JSON 内容为空或格式不正确。"; // 记录失败原因。
                    return null; // 报告失败。
                }

                List<LevelSource> sources = new List<LevelSource>(); // 收集转换成功的关卡。

                for (int index = 0; index < catalog.Levels.Length; index++) // 逐个转换文件里的关卡。
                {
                    if (catalog.Levels[index].TryConvert(out LevelSource source, out string error)) // 转换成功时。
                    {
                        sources.Add(source); // 加入结果列表。
                    }
                    else // 某一关数据不合法时。
                    {
                        cachedCatalogError = $"第 {index + 1} 关转换失败：{error}"; // 记录具体原因，方便直接改文件。
                    }
                }

                return sources.Count > 0 ? sources.ToArray() : null; // 至少有一关可用就返回，否则报告失败走兜底。
            }
            catch (Exception exception) // 捕获解析异常。
            {
                cachedCatalogError = $"解析关卡 JSON 出错：{exception.Message}"; // 记录失败原因。
                return null; // 报告失败。
            }
        }

        private static LevelSource[] BuiltInSources() // 内置关卡数据：JSON 文件不可用时兜底。
        {
            return new LevelSource[] // 返回完整的内置关卡数组。
            {
                new LevelSource // 第 1 关：3 x 3，教学关，校验最少 3 步。
                {
                    DisplayName = "把路拉直", // 关卡名。
                    ShapeRows = new[] { "SSS", "SSS", "SSS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "000", "000", "000" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 1, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 2 关：3 x 3，教学关，校验最少 4 步。
                {
                    DisplayName = "第一次转弯", // 关卡名。
                    ShapeRows = new[] { "SSS", "SCS", "SSS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "010", "210", "000" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 1, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Up, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 3 关：3 x 3，校验最少 5 步。
                {
                    DisplayName = "小巷拐弯", // 关卡名。
                    ShapeRows = new[] { "CST", "CSS", "XCS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "303", "220", "012" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 4 关：3 x 3，校验最少 8 步。
                {
                    DisplayName = "穿过街角", // 关卡名。
                    ShapeRows = new[] { "XSC", "CCX", "XSS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "103", "231", "111" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 1, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Down, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 5 关：3 x 3，校验最少 8 步。
                {
                    DisplayName = "花园小径", // 关卡名。
                    ShapeRows = new[] { "CSS", "CCT", "CST" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "020", "333", "121" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 6 关：3 x 3，校验最少 8 步。
                {
                    DisplayName = "水管迷宫", // 关卡名。
                    ShapeRows = new[] { "CSC", "CST", "CTT" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "230", "130", "031" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Up, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 7 关：3 x 3，校验最少 10 步。
                {
                    DisplayName = "赶在天黑前", // 关卡名。
                    ShapeRows = new[] { "CCC", "SCT", "CTC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "023", "031", "222" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 0, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 8 关：3 x 3，校验最少 10 步。
                {
                    DisplayName = "旧城回路", // 关卡名。
                    ShapeRows = new[] { "TXS", "SSC", "TSC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "221", "003", "330" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 0, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Down, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 9 关：4 x 4，校验最少 10 步。
                {
                    DisplayName = "新区开幕", // 关卡名。
                    ShapeRows = new[] { "CTXC", "CCCS", "SXTC", "TCCS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "2023", "2200", "1101", "1202" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 10 关：4 x 4，校验最少 10 步。
                {
                    DisplayName = "十字路口", // 关卡名。
                    ShapeRows = new[] { "CTTT", "STCC", "CTST", "SXSC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "3331", "2002", "0011", "2302" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 1, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 11 关：4 x 4，校验最少 13 步。
                {
                    DisplayName = "环城北路", // 关卡名。
                    ShapeRows = new[] { "SCCC", "CCXT", "CCSX", "TTCC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "1021", "3131", "2023", "2231" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Up, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 12 关：4 x 4，校验最少 13 步。
                {
                    DisplayName = "地铁施工", // 关卡名。
                    ShapeRows = new[] { "STXC", "SXXS", "CSST", "TCCS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "2100", "1201", "3100", "2022" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 3, // 出口文本行号。
                    ExitSide = PipeDirection.Down, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 13 关：4 x 4，校验最少 13 步。
                {
                    DisplayName = "夜市小巷", // 关卡名。
                    ShapeRows = new[] { "SXCS", "CCTX", "SCST", "CSXC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "1122", "3301", "1000", "1022" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 14 关：4 x 4，校验最少 14 步。
                {
                    DisplayName = "高架桥下", // 关卡名。
                    ShapeRows = new[] { "SSCT", "SXCC", "CSCS", "TSXC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "0020", "3111", "3230", "1210" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Up, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 15 关：4 x 4，校验最少 17 步。
                {
                    DisplayName = "迷宫深处", // 关卡名。
                    ShapeRows = new[] { "SCSC", "SCTC", "SSCX", "SCSC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "0233", "0103", "2233", "2201" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 1, // 出口列。
                    ExitRow = 3, // 出口文本行号。
                    ExitSide = PipeDirection.Down, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 16 关：4 x 4，校验最少 17 步。
                {
                    DisplayName = "风暴前夜", // 关卡名。
                    ShapeRows = new[] { "SCCT", "XCCS", "TCTS", "CSTC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "2221", "1203", "1233", "1131" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 3, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 17 关：4 x 4，校验最少 17 步。
                {
                    DisplayName = "城市心脏", // 关卡名。
                    ShapeRows = new[] { "TCTC", "CCCS", "SSCS", "SSXC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "3103", "0133", "2221", "2001" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 1, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 2, // 出口列。
                    ExitRow = 3, // 出口文本行号。
                    ExitSide = PipeDirection.Down, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 18 关：4 x 4，校验最少 18 步。
                {
                    DisplayName = "黎明之前", // 关卡名。
                    ShapeRows = new[] { "XCST", "CSSS", "CCTC", "CCCC" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "2333", "0013", "3002", "2021" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 3, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 19 关：5 x 5，校验最少 19 步。
                {
                    DisplayName = "五环之外", // 关卡名。
                    ShapeRows = new[] { "TSXCT", "SCSCC", "CCCCS", "CSCSS", "CSSTS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "02112", "32002", "01013", "33103", "22133" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 4, // 出口列。
                    ExitRow = 2, // 出口文本行号。
                    ExitSide = PipeDirection.Right, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                },
                new LevelSource // 第 20 关：5 x 5，校验最少 21 步。
                {
                    DisplayName = "回家的路", // 关卡名。
                    ShapeRows = new[] { "CXCTS", "SCCCC", "CTSSC", "SCCSS", "SXTCS" }, // 管型文本，第一行是棋盘最上面一行。
                    RotationRows = new[] { "23213", "32030", "01323", "20321", "30212" }, // 初始朝向，与形状文本逐格对应。
                    EntranceColumn = 0, // 入口列。
                    EntranceRow = 2, // 入口文本行号。
                    EntranceSide = PipeDirection.Left, // 入口贴靠的边。
                    ExitColumn = 4, // 出口列。
                    ExitRow = 0, // 出口文本行号。
                    ExitSide = PipeDirection.Up, // 出口贴靠的边。
                    RotationBudget = 3 // 每格最多旋转三次。
                }
            };
        }
    }
}
