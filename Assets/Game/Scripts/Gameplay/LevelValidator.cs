using UnityEngine; // 引入 Unity 基础类型，用来表示格子坐标和做数值取值。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public static class LevelValidator // 关卡校验器：判断一关能不能被解开，并算出最少需要旋转多少次。
    {
        public readonly struct Result // 校验结果。
        {
            public readonly bool IsSolvable; // 是否存在解。
            public readonly int MinimumClicks; // 最少需要旋转的格次；无解时为零。

            public Result(bool isSolvable, int minimumClicks) // 构造结果。
            {
                IsSolvable = isSolvable; // 记录是否可解。
                MinimumClicks = minimumClicks; // 记录最少旋转次数。
            }
        }

        private const int DirectionCount = 4; // 每个格子有四个可能的进水方向。
        private const int Unreachable = int.MaxValue; // 用来表示"还没走到这个状态"。

        public static Result Validate(LevelDefinition level) // 校验一关是否可以解开。
        {
            if (level == null) // 关卡数据不能为空。
            {
                return new Result(false, 0); // 直接报告无解。
            }

            int stateCount = level.Columns * level.Rows * DirectionCount; // 状态总数 = 格子数 x 四个进水方向。
            int[] bestCost = new int[stateCount]; // 到达每个状态所需的最少旋转次数。
            bool[] settled = new bool[stateCount]; // 该状态的最优值是否已经确定。

            for (int index = 0; index < stateCount; index++) // 初始化所有状态为不可达。
            {
                bestCost[index] = Unreachable; // 标记不可达。
            }

            int startState = ToStateIndex(level, level.EntranceCell, level.EntranceSide); // 起点：从入口方向流进入口格。
            bestCost[startState] = 0; // 起点不需要任何旋转。

            int solvedClicks = Unreachable; // 记录目前找到的最优解。

            while (true) // 反复取出当前代价最小的状态，这就是 Dijkstra 的思路。
            {
                int current = PickCheapest(bestCost, settled, stateCount); // 取出当前最优且未确定的状态。

                if (current < 0) // 已经没有可达状态了。
                {
                    break; // 搜索结束。
                }

                settled[current] = true; // 标记这个状态的最优值已经确定。

                Vector2Int cell = ToCell(level, current); // 还原出格子坐标。
                PipeDirection entryDirection = ToDirection(current); // 还原出进水方向。

                if (cell == level.ExitCell && entryDirection != level.ExitSide) // 如果走到了出口格，并且不是从出口方向倒着进来。
                {
                    if (TryGetRotationClicks(level, cell, entryDirection, level.ExitSide, out int finishClicks)) // 判断出口格能不能同时朝进水和出水两个方向开口。
                    {
                        int totalClicks = bestCost[current] + finishClicks; // 加上出口格自己要转的次数。

                        if (totalClicks < solvedClicks) // 比目前的最优解更好。
                        {
                            solvedClicks = totalClicks; // 更新最优解。
                        }
                    }
                }

                PipeDirection[] directions = PipeDirectionUtility.Directions; // 取得四个待尝试的方向。

                for (int index = 0; index < directions.Length; index++) // 逐个尝试从这一格流出去的方向。
                {
                    PipeDirection exitDirection = directions[index]; // 当前尝试的出水方向。

                    if (exitDirection == entryDirection) // 从进来的方向原路返回没有意义。
                    {
                        continue; // 换下一个方向。
                    }

                    if (!TryGetRotationClicks(level, cell, entryDirection, exitDirection, out int clicks)) // 这一格能不能同时朝进水和出水两个方向开口。
                    {
                        continue; // 做不到就换下一个方向。
                    }

                    Vector2Int next = cell + exitDirection.ToGridOffset(); // 算出水流出去之后到达的相邻格。

                    if (!level.IsInside(next.x, next.y)) // 水流不能流出棋盘。
                    {
                        continue; // 换下一个方向。
                    }

                    int nextState = ToStateIndex(level, next, exitDirection.Opposite()); // 相邻格是从相反方向被流进来的。
                    int candidateCost = bestCost[current] + clicks; // 累计旋转次数。

                    if (candidateCost < bestCost[nextState]) // 找到了一条更省旋转次数的走法。
                    {
                        bestCost[nextState] = candidateCost; // 更新这个状态的最优代价。
                    }
                }
            }

            if (solvedClicks == Unreachable) // 搜索完仍然没有解。
            {
                return new Result(false, 0); // 报告无解。
            }

            return new Result(true, solvedClicks); // 报告可解，并给出最少旋转次数。
        }

        private static bool TryGetRotationClicks(LevelDefinition level, Vector2Int cell, PipeDirection entryDirection, PipeDirection exitDirection, out int clicks) // 判断这一格能否同时朝两个方向开口，并给出最少要转几次。
        {
            clicks = 0; // 默认不需要旋转。

            if (entryDirection == exitDirection) // 进和出是同一个方向时不成立。
            {
                return false; // 直接失败。
            }

            PipeShape shape = level.GetShape(cell.x, cell.y); // 取出这一格的管型。
            int initialSteps = level.GetRotationSteps(cell.x, cell.y); // 取出这一格的初始朝向。
            int maxUsed = Mathf.Min(level.RotationBudget, 3); // 转四次等于没转，所以最多只需要考虑三次。
            int bestUsed = Unreachable; // 记录满足条件的最少旋转次数。

            for (int used = 0; used <= maxUsed; used++) // 枚举玩家最多会转的每一次。
            {
                int steps = (initialSteps + used) % 4; // 算出转 used 次之后的方向。

                if (!PipeShapeUtility.HasOpening(shape, steps, entryDirection)) // 必须朝进水方向有开口。
                {
                    continue; // 不满足就试下一次。
                }

                if (!PipeShapeUtility.HasOpening(shape, steps, exitDirection)) // 同时必须朝出水方向也有开口。
                {
                    continue; // 不满足就试下一次。
                }

                if (used < bestUsed) // 找到更省的转法。
                {
                    bestUsed = used; // 记录下来。
                }
            }

            if (bestUsed == Unreachable) // 所有转法都做不到。
            {
                return false; // 报告失败。
            }

            clicks = bestUsed; // 输出最少旋转次数。
            return true; // 报告成功。
        }

        private static int PickCheapest(int[] bestCost, bool[] settled, int stateCount) // 找出当前代价最小且还没确定的状态。
        {
            int best = -1; // 默认没有找到。
            int bestValue = Unreachable; // 当前最小值。

            for (int index = 0; index < stateCount; index++) // 线性扫描所有状态；状态数量很小，这样写最简单也最不容易出错。
            {
                if (settled[index]) // 已经确定过的跳过。
                {
                    continue; // 换下一个。
                }

                if (bestCost[index] >= bestValue) // 不比自己记录的最小值更小。
                {
                    continue; // 换下一个。
                }

                bestValue = bestCost[index]; // 更新最小值。
                best = index; // 记录状态编号。
            }

            return best; // 返回找到的状态；-1 表示没有可达状态。
        }

        private static int ToStateIndex(LevelDefinition level, Vector2Int cell, PipeDirection entryDirection) // 把"格子 + 进水方向"压缩成一个数组下标。
        {
            int cellIndex = cell.x + cell.y * level.Columns; // 先把格子坐标压成一维。
            return cellIndex * DirectionCount + ToDirectionIndex(entryDirection); // 再乘上方向数量并加上方向编号。
        }

        private static int ToDirectionIndex(PipeDirection direction) // 查表得到方向编号。
        {
            PipeDirection[] directions = PipeDirectionUtility.Directions; // 取出统一的方向顺序表。

            for (int index = 0; index < directions.Length; index++) // 逐个比对。
            {
                if (directions[index] == direction) // 找到了目标方向。
                {
                    return index; // 返回它的编号。
                }
            }

            return 0; // 理论上不会走到这里；返回零保证不会产生越界下标。
        }

        private static Vector2Int ToCell(LevelDefinition level, int stateIndex) // 从数组下标还原格子坐标。
        {
            int cellIndex = stateIndex / DirectionCount; // 去掉方向部分。
            return new Vector2Int(cellIndex % level.Columns, cellIndex / level.Columns); // 还原列和行。
        }

        private static PipeDirection ToDirection(int stateIndex) // 从数组下标还原进水方向。
        {
            return PipeDirectionUtility.Directions[stateIndex % DirectionCount]; // 用方向表还原，避免直接依赖枚举的数值顺序。
        }
    }
}
