using UnityEngine; // 引入 Unity 的 Vector2Int 与 Vector3，方向工具需要把枚举换算成网格和世界坐标偏移。

namespace CasualGame // 使用项目命名空间，避免枚举名称和其他插件发生冲突。
{
    public enum PipeDirection // 定义道路出口可以指向的四个方向。
    {
        Up, // 表示格子的上边。
        Right, // 表示格子的右边。
        Down, // 表示格子的下边。
        Left // 表示格子的左边。
    }

    public enum PipeShape // 定义水管本体的基础形状。
    {
        Straight, // 直管的两个出口相对，例如上和下。
        Corner, // 弯管的两个出口相邻，例如上和右。
        Tee, // 三通管有三个出口。
        Cross // 十字管有四个出口，旋转后外观不变。
    }

    public static class PipeDirectionUtility // 集中存放方向枚举的换算方法，避免每个脚本重复写同一套 switch。
    {
        private static readonly PipeDirection[] AllDirections = // 固定按顺时针记录四个方向，寻路时遍历顺序稳定。
        {
            PipeDirection.Up, // 顺时针第一项：上。
            PipeDirection.Right, // 顺时针第二项：右。
            PipeDirection.Down, // 顺时针第三项：下。
            PipeDirection.Left // 顺时针第四项：左。
        };

        public static PipeDirection[] Directions => AllDirections; // 对外暴露四个方向的只读顺序表；调用方只读取、不要修改数组内容。

        public static PipeDirection Opposite(this PipeDirection direction) // 求某个方向的正对面方向。
        {
            switch (direction) // 根据当前方向返回它的反向。
            {
                case PipeDirection.Up: // 上方。
                    return PipeDirection.Down; // 上方的对面是下方。
                case PipeDirection.Right: // 右方。
                    return PipeDirection.Left; // 右方的对面是左方。
                case PipeDirection.Down: // 下方。
                    return PipeDirection.Up; // 下方的对面是上方。
                default: // 只剩下左方。
                    return PipeDirection.Right; // 左方的对面是右方。
            }
        }

        public static Vector2Int ToGridOffset(this PipeDirection direction) // 把方向换算成相邻格子的坐标增量。
        {
            switch (direction) // 根据方向返回对应增量。
            {
                case PipeDirection.Up: // 上方。
                    return new Vector2Int(0, 1); // 行号加一。
                case PipeDirection.Right: // 右方。
                    return new Vector2Int(1, 0); // 列号加一。
                case PipeDirection.Down: // 下方。
                    return new Vector2Int(0, -1); // 行号减一。
                default: // 只剩下左方。
                    return new Vector2Int(-1, 0); // 列号减一。
            }
        }

        public static Vector3 ToWorldOffset(this PipeDirection direction) // 把方向换算成世界空间的单位位移，用于摆放出入口标志物。
        {
            Vector2Int grid = direction.ToGridOffset(); // 先取得网格增量。
            return new Vector3(grid.x, grid.y, 0f); // 网格的横纵坐标正好对应世界的 XY 平面。
        }

        public static float ToZAngle(this PipeDirection direction) // 把方向换算成绕 Z 轴的旋转角度，让物体的本地 +X 指向该方向。
        {
            switch (direction) // 根据方向返回角度。
            {
                case PipeDirection.Up: // 上方对应逆时针旋转九十度。
                    return 90f; // 返回 90 度。
                case PipeDirection.Right: // 右方是默认朝向。
                    return 0f; // 返回 0 度。
                case PipeDirection.Down: // 下方对应顺时针旋转九十度。
                    return -90f; // 返回负 90 度。
                default: // 只剩下左方。
                    return 180f; // 返回 180 度。
            }
        }
    }

    public static class PipeShapeUtility // 集中定义"每种管型有哪些出口"，让玩法代码和关卡校验工具共用同一份规则。
    {
        private static readonly PipeDirection[] StraightOpenings = { PipeDirection.Up, PipeDirection.Down }; // 直管在零度时朝上和朝下。
        private static readonly PipeDirection[] CornerOpenings = { PipeDirection.Up, PipeDirection.Right }; // 弯管在零度时朝上和朝右。
        private static readonly PipeDirection[] TeeOpenings = { PipeDirection.Up, PipeDirection.Right, PipeDirection.Left }; // 三通在零度时朝上、右、左。
        private static readonly PipeDirection[] CrossOpenings = { PipeDirection.Up, PipeDirection.Right, PipeDirection.Down, PipeDirection.Left }; // 十字在零度时四个方向都通。
        private static readonly PipeDirection[] EmptyOpenings = new PipeDirection[0]; // 遇到未知管型时返回的空数组。

        public static PipeDirection[] GetBaseOpenings(PipeShape shape) // 返回某种管型在零度时的出口。
        {
            switch (shape) // 按管型选择固定出口。
            {
                case PipeShape.Straight: // 直管。
                    return StraightOpenings; // 返回共享数组；调用方只读取，不要修改内容。
                case PipeShape.Corner: // 弯管。
                    return CornerOpenings; // 返回共享数组。
                case PipeShape.Tee: // 三通。
                    return TeeOpenings; // 返回共享数组。
                case PipeShape.Cross: // 十字。
                    return CrossOpenings; // 返回共享数组。
                default: // 未知管型。
                    return EmptyOpenings; // 没有出口。
            }
        }

        public static PipeDirection Rotate(PipeDirection direction, int steps) // 把一个方向顺时针旋转若干次。
        {
            int normalized = ((steps % 4) + 4) % 4; // 把次数收敛到零到三之间，负数也能正确换算。
            PipeDirection result = direction; // 从原始方向开始。

            for (int index = 0; index < normalized; index++) // 每循环一次旋转九十度。
            {
                result = result switch // 取顺时针相邻的方向。
                {
                    PipeDirection.Up => PipeDirection.Right, // 上变成右。
                    PipeDirection.Right => PipeDirection.Down, // 右变成下。
                    PipeDirection.Down => PipeDirection.Left, // 下变成左。
                    _ => PipeDirection.Up // 左变成上。
                };
            }

            return result; // 返回旋转后的方向。
        }

        public static bool HasOpening(PipeShape shape, int rotationSteps, PipeDirection worldDirection) // 判断某种管型旋转之后在指定世界方向有没有出口。
        {
            PipeDirection[] baseOpenings = GetBaseOpenings(shape); // 取出零度时的出口。

            for (int index = 0; index < baseOpenings.Length; index++) // 逐个把出口换算成旋转后的方向。
            {
                if (Rotate(baseOpenings[index], rotationSteps) == worldDirection) // 正好指向目标方向。
                {
                    return true; // 说明有这个出口。
                }
            }

            return false; // 所有出口都不匹配。
        }
    }
}
