using System; // 引入基础类型支持，例如 Array.Empty 和字符串转换。
using UnityEngine; // 引入 Unity 的 Vector2Int，用来表示格子坐标。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class LevelSource // 描述"作者写出来的那一份关卡原始数据"，是文本格式和程序格式之间的中间层。
    {
        public string DisplayName = "未命名关卡"; // 关卡显示名，会出现在界面标题上。
        public string[] ShapeRows = Array.Empty<string>(); // 每行一个字符串，每个字符代表一格的管型。
        public string[] RotationRows = Array.Empty<string>(); // 与形状文本一一对应，每个字符代表该格的初始朝向。
        public int EntranceColumn; // 入口格所在列。
        public int EntranceRow; // 入口格所在行，使用"文本行号"：0 表示最上面一行。
        public PipeDirection EntranceSide = PipeDirection.Left; // 入口贴靠在哪一边，该格必须朝这一边开口。
        public int ExitColumn; // 出口格所在列。
        public int ExitRow; // 出口格所在行，同样使用文本行号。
        public PipeDirection ExitSide = PipeDirection.Right; // 出口贴靠在哪一边，该格必须朝这一边开口。
        public int RotationBudget = 3; // 每格允许玩家旋转的次数上限。
    }

    public sealed class LevelDefinition // 描述一关的静态数据：棋盘尺寸、每格管型与初始朝向、出入口位置与旋转预算。
    {
        private readonly PipeShape[] shapes; // 按棋盘坐标保存每格管型，索引为 column + row * columns。
        private readonly int[] rotationSteps; // 按棋盘坐标保存每格初始朝向。
        private readonly int columns; // 棋盘列数。
        private readonly int rows; // 棋盘行数。

        public string DisplayName { get; } // 关卡显示名。
        public int Columns => columns; // 对外提供列数。
        public int Rows => rows; // 对外提供行数。
        public int RotationBudget { get; } // 对外提供每格旋转次数上限。
        public Vector2Int EntranceCell { get; } // 对外提供入口格子的棋盘坐标。
        public Vector2Int ExitCell { get; } // 对外提供出口格子的棋盘坐标。
        public PipeDirection EntranceSide { get; } // 对外提供入口贴靠的边。
        public PipeDirection ExitSide { get; } // 对外提供出口贴靠的边。

        private LevelDefinition(LevelSource source, int columnCount, int rowCount, PipeShape[] parsedShapes, int[] parsedRotations) // 私有构造，强制外部只能通过校验过的 TryCreate 创建。
        {
            DisplayName = string.IsNullOrWhiteSpace(source.DisplayName) ? "未命名关卡" : source.DisplayName; // 名字为空时给一个默认值。
            columns = columnCount; // 记录列数。
            rows = rowCount; // 记录行数。
            RotationBudget = source.RotationBudget; // 记录旋转次数上限。
            shapes = parsedShapes; // 记录已经解析好的管型。
            rotationSteps = parsedRotations; // 记录已经解析好的初始朝向。

            EntranceCell = new Vector2Int(source.EntranceColumn, rowCount - 1 - source.EntranceRow); // 文本行号是"从上往下"，棋盘行号是"从下往上"，这里做一次翻转。
            ExitCell = new Vector2Int(source.ExitColumn, rowCount - 1 - source.ExitRow); // 出口做同样的翻转。
            EntranceSide = source.EntranceSide; // 方向不受行号翻转影响，直接沿用。
            ExitSide = source.ExitSide; // 方向不受行号翻转影响，直接沿用。
        }

        public static bool TryCreate(LevelSource source, out LevelDefinition level, out string error) // 校验并构建关卡；数据有问题时返回 false 并给出原因。
        {
            level = null; // 默认没有结果。
            error = null; // 默认没有错误。

            if (source == null) // 数据本身不能为空。
            {
                error = "关卡数据为空。"; // 给出原因。
                return false; // 报告失败。
            }

            if (source.ShapeRows == null || source.ShapeRows.Length == 0) // 至少要有一行形状。
            {
                error = "形状文本为空。"; // 给出原因。
                return false; // 报告失败。
            }

            if (source.RotationRows == null || source.RotationRows.Length != source.ShapeRows.Length) // 朝向行数必须和形状行数一致。
            {
                error = "朝向文本的行数必须和形状文本保持一致。"; // 给出原因。
                return false; // 报告失败。
            }

            if (source.RotationBudget < 0) // 旋转次数上限不能是负数。
            {
                error = "旋转次数上限不能为负数。"; // 给出原因。
                return false; // 报告失败。
            }

            int rowCount = source.ShapeRows.Length; // 记录行数。
            int columnCount = source.ShapeRows[0] == null ? 0 : source.ShapeRows[0].Length; // 以第一行长度作为列数。

            if (columnCount == 0) // 第一行不能是空字符串。
            {
                error = "形状文本的第一行没有任何格子。"; // 给出原因。
                return false; // 报告失败。
            }

            for (int textRow = 0; textRow < rowCount; textRow++) // 逐行检查文本是否对齐。
            {
                string shapeRow = source.ShapeRows[textRow]; // 取出这一行的形状文本。
                string rotationRow = source.RotationRows[textRow]; // 取出这一行的朝向文本。

                if (shapeRow == null || shapeRow.Length != columnCount) // 每行的列数必须相同，否则网格会错位。
                {
                    error = $"形状文本第 {textRow} 行的列数和其他行不一致。"; // 给出原因。
                    return false; // 报告失败。
                }

                if (rotationRow == null || rotationRow.Length != columnCount) // 朝向文本也必须对齐。
                {
                    error = $"朝向文本第 {textRow} 行的列数和其他行不一致。"; // 给出原因。
                    return false; // 报告失败。
                }
            }

            if (!IsTextCellInside(source.EntranceColumn, source.EntranceRow, columnCount, rowCount)) // 检查入口是否在范围内。
            {
                error = $"入口坐标（列 {source.EntranceColumn}，行 {source.EntranceRow}）超出 {columnCount} x {rowCount} 的关卡范围。"; // 给出原因。
                return false; // 报告失败。
            }

            if (!IsTextCellInside(source.ExitColumn, source.ExitRow, columnCount, rowCount)) // 检查出口是否在范围内。
            {
                error = $"出口坐标（列 {source.ExitColumn}，行 {source.ExitRow}）超出 {columnCount} x {rowCount} 的关卡范围。"; // 给出原因。
                return false; // 报告失败。
            }

            PipeShape[] parsedShapes = new PipeShape[columnCount * rowCount]; // 准备按棋盘坐标存放管型。
            int[] parsedRotations = new int[columnCount * rowCount]; // 准备按棋盘坐标存放朝向。

            for (int textRow = 0; textRow < rowCount; textRow++) // 逐行解析。
            {
                int boardRow = rowCount - 1 - textRow; // 把"从上往下"的文本行号换算成"从下往上"的棋盘行号。

                for (int column = 0; column < columnCount; column++) // 逐列解析。
                {
                    char shapeSymbol = source.ShapeRows[textRow][column]; // 取出管型字符。

                    if (!TryParseShape(shapeSymbol, out PipeShape shape)) // 解析管型。
                    {
                        error = $"形状文本第 {textRow} 行第 {column} 列的字符 '{shapeSymbol}' 无法识别，可用字符为 S（直管）、C（弯管）、T（三通）、X（十字）。"; // 给出原因。
                        return false; // 报告失败。
                    }

                    char rotationSymbol = source.RotationRows[textRow][column]; // 取出朝向字符。

                    if (rotationSymbol < '0' || rotationSymbol > '3') // 朝向只能是 0 到 3。
                    {
                        error = $"朝向文本第 {textRow} 行第 {column} 列的字符必须是 0 到 3 之间的数字。"; // 给出原因。
                        return false; // 报告失败。
                    }

                    int index = column + boardRow * columnCount; // 计算这一格在平面数组里的位置。
                    parsedShapes[index] = shape; // 保存管型。
                    parsedRotations[index] = rotationSymbol - '0'; // 把字符转成数字后保存朝向。
                }
            }

            level = new LevelDefinition(source, columnCount, rowCount, parsedShapes, parsedRotations); // 构建最终关卡对象。
            return true; // 报告成功。
        }

        public bool IsInside(int column, int row) // 判断棋盘坐标是否落在本关范围内。
        {
            return column >= 0 && column < columns && row >= 0 && row < rows; // 横纵都要在范围内。
        }

        public PipeShape GetShape(int column, int row) // 取得某一格的管型。
        {
            if (!IsInside(column, row)) // 越界时给一个安全默认值，避免调用方崩溃。
            {
                return PipeShape.Straight; // 返回直管。
            }

            return shapes[column + row * columns]; // 按棋盘坐标取值。
        }

        public int GetRotationSteps(int column, int row) // 取得某一格的初始朝向。
        {
            if (!IsInside(column, row)) // 越界时给一个安全默认值。
            {
                return 0; // 返回零度。
            }

            return rotationSteps[column + row * columns]; // 按棋盘坐标取值。
        }

        private static bool IsTextCellInside(int column, int textRow, int columnCount, int rowCount) // 判断文本坐标是否在范围内。
        {
            return column >= 0 && column < columnCount && textRow >= 0 && textRow < rowCount; // 文本行号同样是 0 到行数减一。
        }

        private static bool TryParseShape(char symbol, out PipeShape shape) // 把单个字符解析成管型。
        {
            switch (char.ToUpperInvariant(symbol)) // 统一转成大写，允许作者写小写字母。
            {
                case 'S': // S 表示直管。
                    shape = PipeShape.Straight; // 返回直管。
                    return true; // 解析成功。
                case 'C': // C 表示弯管。
                    shape = PipeShape.Corner; // 返回弯管。
                    return true; // 解析成功。
                case 'T': // T 表示三通。
                    shape = PipeShape.Tee; // 返回三通。
                    return true; // 解析成功。
                case 'X': // X 表示十字。
                    shape = PipeShape.Cross; // 返回十字。
                    return true; // 解析成功。
                default: // 其他字符都不认识。
                    shape = PipeShape.Straight; // 给一个占位值。
                    return false; // 解析失败。
            }
        }
    }
}
