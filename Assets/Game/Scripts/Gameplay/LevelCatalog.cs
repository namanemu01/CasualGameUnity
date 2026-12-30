using System; // 引入 Serializable 特性，让 JsonUtility 可以解析关卡文件。
using UnityEngine; // 引入 Debug，用于在解析失败时输出原因。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    [Serializable] // 标记为可序列化，JsonUtility 才能从 JSON 还原这个对象。
    public sealed class LevelCatalog // 对应 levels.json 的根节点。
    {
        public int Version = 1; // 数据格式版本，后续字段变化时可以据此做兼容。
        public LevelRecord[] Levels = Array.Empty<LevelRecord>(); // 按数组顺序保存每一关。
    }

    [Serializable] // 标记为可序列化，作为关卡文件的单关数据结构。
    public sealed class LevelRecord // 关卡文件里的"一关"，方向用可读英文单词保存，方便策划手写和审阅。
    {
        public string DisplayName = "未命名关卡"; // 关卡显示名。
        public string[] ShapeRows = Array.Empty<string>(); // 每行一个字符串，字符表示管型。
        public string[] RotationRows = Array.Empty<string>(); // 与形状逐格对应的初始朝向，字符 0 到 3。
        public int EntranceColumn; // 入口所在列。
        public int EntranceRow; // 入口所在文本行号，0 表示最上面一行。
        public string EntranceSide = "Left"; // 入口贴靠的边：Up、Right、Down、Left。
        public int ExitColumn; // 出口所在列。
        public int ExitRow; // 出口所在文本行号。
        public string ExitSide = "Right"; // 出口贴靠的边。
        public int RotationBudget = 3; // 每格允许玩家旋转的次数上限。

        public bool TryConvert(out LevelSource source, out string error) // 把关卡文件记录转换成运行时使用的 LevelSource。
        {
            source = null; // 默认没有结果。
            error = null; // 默认没有错误。

            if (!TryParseDirection(EntranceSide, out PipeDirection entranceSide)) // 入口方向必须是四个合法单词之一。
            {
                error = $"EntranceSide 无法识别：'{EntranceSide}'，可用值为 Up、Right、Down、Left。"; // 给出可以直接修改的提示。
                return false; // 报告失败。
            }

            if (!TryParseDirection(ExitSide, out PipeDirection exitSide)) // 出口方向同样必须合法。
            {
                error = $"ExitSide 无法识别：'{ExitSide}'，可用值为 Up、Right、Down、Left。"; // 给出提示。
                return false; // 报告失败。
            }

            source = new LevelSource // 构建运行时关卡源数据。
            {
                DisplayName = DisplayName, // 复制显示名。
                ShapeRows = ShapeRows ?? Array.Empty<string>(), // 防止空引用导致后续校验崩溃。
                RotationRows = RotationRows ?? Array.Empty<string>(), // 防止空引用。
                EntranceColumn = EntranceColumn, // 复制入口列。
                EntranceRow = EntranceRow, // 复制入口行。
                EntranceSide = entranceSide, // 写入解析后的入口方向。
                ExitColumn = ExitColumn, // 复制出口列。
                ExitRow = ExitRow, // 复制出口行。
                ExitSide = exitSide, // 写入解析后的出口方向。
                RotationBudget = RotationBudget // 复制旋转上限。
            };

            return true; // 报告成功。
        }

        private static bool TryParseDirection(string text, out PipeDirection direction) // 把可读单词转换成方向枚举。
        {
            direction = PipeDirection.Left; // 给一个占位值，保证 out 参数一定被赋值。

            if (string.IsNullOrWhiteSpace(text)) // 空字符串直接判为非法。
            {
                return false; // 报告失败。
            }

            return Enum.TryParse(text.Trim(), true, out direction); // 忽略大小写解析，允许策划写成 left 或 LEFT。
        }
    }
}
