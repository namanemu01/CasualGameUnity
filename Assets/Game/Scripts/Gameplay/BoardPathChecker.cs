using System.Collections.Generic; // 引入泛型集合命名空间，支持 List 动态列表。
using UnityEngine; // 引入 Unity 基础功能，让脚本可以使用 MonoBehaviour、SerializeField、Time、Vector3 和 Debug。

namespace CasualGame // 使用项目命名空间，避免和其他代码中的同名类冲突。
{
    public sealed class BoardPathChecker : MonoBehaviour // 定义关卡路线检测与胜利回家流程控制器。
    {
        [SerializeField] private BoardGenerator boardGenerator; // 保存棋盘生成器引用，用于读取每个格子的连接状态。
        [SerializeField] private GameStateController gameStateController; // 保存游戏状态控制器引用，用于同步关卡阶段。
        [SerializeField] private float successHoldSeconds = 2f; // 保存路线连通后需要保持两秒才判定成功启动回家动画。
        [SerializeField] private bool debugDrawRoute = true; // 是否在场景视图里用绿色线段画出当前通路，方便验证拐弯路线是否被正确识别。

        private static readonly Vector2Int NoParent = new Vector2Int(-1, -1); // 用这个特殊坐标表示“没有上一个格子”。

        private readonly Queue<Vector2Int> searchFrontier = new Queue<Vector2Int>(); // 复用广度优先搜索的待访问队列，避免每帧产生垃圾。
        private readonly List<Vector2Int> workingPath = new List<Vector2Int>(); // 复用当前找到的通路，顺序从入口排到出口。
        private readonly List<Vector2Int> highlightedPath = new List<Vector2Int>(); // 记录当前已经点亮的格子，方便路线断开时准确熄灭。

        private bool[,] visitedCells; // 寻路用的访问标记，尺寸跟随棋盘。
        private Vector2Int[,] previousCells; // 寻路用的来源记录，用于从出口回溯出完整路径。
        private int bufferedColumns; // 记录寻路缓存对应的列数，棋盘尺寸变化时重新分配。
        private int bufferedRows; // 记录寻路缓存对应的行数，棋盘尺寸变化时重新分配。

        private float connectedTime; // 记录本次路线持续连通了多少秒。
        private bool hasCompleted; // 记录本关是否已经达成通关，防止重复触发。
        private bool isWalking; // 记录角色当前是否正行走在回家的路上。

        public float ConnectedTime => connectedTime; // 对外提供当前连通持续时间。
        public float SuccessHoldSeconds => successHoldSeconds; // 对外提供判定阈值时长。
        public bool HasCompleted => hasCompleted; // 对外提供通关状态。
        public bool IsWalking => isWalking; // 对外提供角色移动中状态。
        public bool IsRouteConnected { get; private set; } // 对外提供入口到出口当前是否连通，供界面显示状态。
        public int CurrentPathLength => workingPath.Count; // 对外提供当前通路经过的格子数量。

        private void Awake() // Unity 在对象唤醒时调用，用于补齐组件引用。
        {
            if (boardGenerator == null) // 如果 Inspector 还没有手动指定棋盘生成器。
            {
                boardGenerator = GetComponent<BoardGenerator>(); // 尝试从同一个 PuzzleBoard 物体上自动取得它。
            }

            if (gameStateController == null) // 如果未在 Inspector 中手动绑定状态控制器。
            {
                gameStateController = FindObjectOfType<GameStateController>(); // 在场景中自动寻找全局状态控制器。
            }
        }

        private void Start() // 游戏启动生命周期。
        {
            if (gameStateController != null) // 如果状态控制器有效。
            {
                if (gameStateController.CurrentState == GameState.MainMenu) // 如果当前仍处于开始界面状态。
                {
                    boardGenerator?.SetAllCellsLocked(true); // 开始游戏前锁定棋盘，防止玩家绕过开始界面操作格子。
                }
                else // 如果未来场景直接以游戏状态启动。
                {
                    gameStateController.SetState(GameState.Playing); // 将初始阶段设置为进行中。
                    boardGenerator?.SetAllCellsLocked(false); // 允许玩家操作棋盘。
                }
            }
        }

        private void Update() // Unity 每一帧调用，用于持续检查玩家旋转后的路线连通状态。
        {
            if (hasCompleted || isWalking) // 如果已通关或者角色正在通行，则不再检查。
            {
                return; // 提前结束本帧逻辑。
            }

            if (TryFindRoute(workingPath)) // 用广度优先搜索找一条从入口通向出口的完整水路。
            {
                IsRouteConnected = true; // 记录当前处于连通状态，供界面读取。
                ApplyRouteHighlight(workingPath); // 只点亮真正参与通路的格子。
                DrawRouteDebug(workingPath); // 在场景视图里画出这条通路，方便肉眼确认。
                connectedTime += Time.deltaTime; // 累加保持连通的时间。

                if (connectedTime >= successHoldSeconds) // 当持续时间达到判定阈值。
                {
                    StartCharacterWalkHome(workingPath); // 正式触发角色回家动画。
                }
            }
            else // 只要路线未连通。
            {
                IsRouteConnected = false; // 记录当前不连通。
                ClearRouteHighlight(); // 熄灭所有已点亮的格子。
                connectedTime = 0f; // 重置计时器，玩家需要重新让路线保持两秒。
            }
        }

        public void RestartLevel() // 重置关卡并重新挑战。
        {
            hasCompleted = false; // 重置通关状态。
            isWalking = false; // 重置移动状态。
            IsRouteConnected = false; // 重置连通标记。
            connectedTime = 0f; // 重置计时器。
            ClearRouteHighlight(); // 熄灭上一次留下的高亮。

            if (boardGenerator != null) // 检查棋盘引用。
            {
                boardGenerator.ResetBoard(); // 重置棋盘上所有格子与角色站位。
                boardGenerator.SetAllCellsLocked(false); // 解锁交互。
            }

            if (gameStateController != null) // 检查状态控制器。
            {
                gameStateController.SetState(GameState.Playing); // 重新切回游戏中状态。
            }
        }

        public void LoadLevel(int levelIndex) // 切换到指定关卡，并把所有通关相关的状态清干净。
        {
            hasCompleted = false; // 新关卡还没有通关。
            isWalking = false; // 新关卡没有角色在走路。
            IsRouteConnected = false; // 新关卡还没有连通。
            connectedTime = 0f; // 连通计时清零。
            ClearRouteHighlight(); // 熄灭上一关留下的高亮；必须在重建棋盘之前做，否则会找不到旧格子。

            if (boardGenerator != null) // 检查棋盘引用。
            {
                boardGenerator.LoadLevel(levelIndex); // 让棋盘按新关卡数据重建。
                boardGenerator.SetAllCellsLocked(false); // 新关卡允许玩家操作。
            }

            if (gameStateController != null) // 检查状态控制器。
            {
                gameStateController.SetState(GameState.Playing); // 保持在游戏中状态。
            }
        }

        public bool TryFindRoute(List<Vector2Int> result) // 用广度优先搜索寻找一条从入口到出口的水路，找到就写入 result 并返回 true。
        {
            result.Clear(); // 先清空上一次的寻路结果。

            if (boardGenerator == null) // 校验棋盘引用。
            {
                return false; // 没有棋盘就无法寻路。
            }

            int columnCount = boardGenerator.Columns; // 读取当前列数。
            int rowCount = boardGenerator.Rows; // 读取当前行数。

            if (columnCount <= 0 || rowCount <= 0) // 校验棋盘尺寸是否合理。
            {
                return false; // 尺寸非法时直接失败。
            }

            EnsureSearchBuffers(columnCount, rowCount); // 确保寻路缓存与当前棋盘尺寸匹配。

            Vector2Int start = boardGenerator.EntranceCell; // 取得入口格子坐标。
            Vector2Int goal = boardGenerator.ExitCell; // 取得出口格子坐标。

            if (!IsInside(start) || !IsInside(goal)) // 校验出入口是否都在棋盘内。
            {
                return false; // 坐标越界时不可能连通。
            }

            PipeCell startCell = boardGenerator.GetCell(start.x, start.y); // 取得入口格子。
            PipeCell goalCell = boardGenerator.GetCell(goal.x, goal.y); // 取得出口格子。

            if (startCell == null || goalCell == null) // 校验格子是否已经生成。
            {
                return false; // 格子缺失时无法判定连通。
            }

            if (!startCell.HasOpening(boardGenerator.EntranceSide)) // 入口格子必须朝入口那一侧开口，水才流得进来。
            {
                return false; // 入口没对齐，路线不成立。
            }

            if (!goalCell.HasOpening(boardGenerator.ExitSide)) // 出口格子必须朝出口那一侧开口，水才流得出去。
            {
                return false; // 出口没对齐，路线不成立。
            }

            System.Array.Clear(visitedCells, 0, visitedCells.Length); // 清空访问标记，准备这一次搜索。
            searchFrontier.Clear(); // 清空待访问队列。

            visitedCells[start.x, start.y] = true; // 标记入口已经访问。
            previousCells[start.x, start.y] = NoParent; // 入口没有上一个格子。
            searchFrontier.Enqueue(start); // 从入口开始向外搜索。

            bool reachedGoal = false; // 记录是否成功走到出口。

            while (searchFrontier.Count > 0) // 只要还有待访问的格子就继续搜索。
            {
                Vector2Int current = searchFrontier.Dequeue(); // 取出一个格子。

                if (current == goal) // 如果已经走到出口。
                {
                    reachedGoal = true; // 记录搜索成功。
                    break; // 结束搜索。
                }

                PipeCell currentCell = boardGenerator.GetCell(current.x, current.y); // 取得当前格子的水管。

                if (currentCell == null) // 防御性检查：格子可能尚未生成。
                {
                    continue; // 跳过这个格子。
                }

                PipeDirection[] directions = PipeDirectionUtility.Directions; // 取得四个待检查方向。

                for (int index = 0; index < directions.Length; index++) // 依次尝试四个方向。
                {
                    PipeDirection direction = directions[index]; // 取出当前方向。

                    if (!currentCell.HasOpening(direction)) // 当前格子必须朝这个方向有出口，水才能流出去。
                    {
                        continue; // 没有出口就换下一个方向。
                    }

                    Vector2Int next = current + direction.ToGridOffset(); // 算出相邻格子的坐标。

                    if (!IsInside(next)) // 相邻格子必须在棋盘内。
                    {
                        continue; // 越界就换下一个方向。
                    }

                    if (visitedCells[next.x, next.y]) // 已经访问过的格子不再重复入队，避免来回绕圈。
                    {
                        continue; // 换下一个方向。
                    }

                    PipeCell nextCell = boardGenerator.GetCell(next.x, next.y); // 取得相邻格子的水管。

                    if (nextCell == null) // 相邻格子必须存在。
                    {
                        continue; // 缺失就换下一个方向。
                    }

                    if (!nextCell.HasOpening(direction.Opposite())) // 相邻格子必须朝回来的方向也有出口，两根管子才真正对接。
                    {
                        continue; // 只有单边开口属于漏水，换下一个方向。
                    }

                    visitedCells[next.x, next.y] = true; // 标记相邻格子已访问。
                    previousCells[next.x, next.y] = current; // 记录它是由当前格子走过来的。
                    searchFrontier.Enqueue(next); // 把它加入待访问队列。
                }
            }

            if (!reachedGoal) // 如果搜索结束仍没走到出口。
            {
                return false; // 说明当前不存在完整水路。
            }

            Vector2Int cursor = goal; // 从出口开始回溯。

            while (cursor != NoParent) // 一路沿着来源记录往回走，直到入口。
            {
                result.Add(cursor); // 记录经过的格子。
                cursor = previousCells[cursor.x, cursor.y]; // 移动到上一个格子。
            }

            result.Reverse(); // 回溯得到的顺序是出口到入口，翻转后正好是角色前进的方向。
            return true; // 报告寻路成功。
        }

        private bool IsInside(Vector2Int cell) // 判断坐标是否在当前棋盘范围内。
        {
            return boardGenerator != null && boardGenerator.IsInsideBoard(cell); // 直接复用棋盘生成器的边界判断。
        }

        private void EnsureSearchBuffers(int columnCount, int rowCount) // 按需分配或复用寻路缓存。
        {
            if (visitedCells != null && bufferedColumns == columnCount && bufferedRows == rowCount) // 尺寸没变就继续用旧缓存。
            {
                return; // 无需重新分配。
            }

            bufferedColumns = columnCount; // 记录新的列数。
            bufferedRows = rowCount; // 记录新的行数。
            visitedCells = new bool[columnCount, rowCount]; // 重新分配访问标记。
            previousCells = new Vector2Int[columnCount, rowCount]; // 重新分配来源记录。
        }

        private void ApplyRouteHighlight(List<Vector2Int> path) // 点亮当前通路上真正参与连接的格子。
        {
            if (boardGenerator == null) // 校验棋盘引用。
            {
                return; // 为空直接返回。
            }

            if (IsSamePath(path, highlightedPath)) // 如果通路和上一帧完全一致。
            {
                return; // 无需重复设置颜色，省掉每帧修改材质的开销。
            }

            ClearRouteHighlight(); // 先熄灭上一帧的旧通路。

            for (int index = 0; index < path.Count; index++) // 遍历新通路的每个格子。
            {
                PipeCell cell = boardGenerator.GetCell(path[index].x, path[index].y); // 取得对应的水管格子。

                if (cell == null) // 防御性检查。
                {
                    continue; // 跳过缺失的格子。
                }

                cell.SetConnected(true); // 点亮这个格子。
                highlightedPath.Add(path[index]); // 记录下来，方便之后熄灭。
            }
        }

        private void ClearRouteHighlight() // 熄灭所有已点亮的格子。
        {
            if (boardGenerator != null) // 校验棋盘引用。
            {
                for (int index = 0; index < highlightedPath.Count; index++) // 遍历记录下来的每个格子。
                {
                    PipeCell cell = boardGenerator.GetCell(highlightedPath[index].x, highlightedPath[index].y); // 取得对应的水管格子。

                    if (cell != null) // 防御性检查。
                    {
                        cell.SetConnected(false); // 恢复默认颜色。
                    }
                }
            }

            highlightedPath.Clear(); // 清空记录，避免下次重复熄灭。
        }

        private void DrawRouteDebug(List<Vector2Int> path) // 在场景视图里把通路画成一条折线。
        {
            if (!debugDrawRoute || boardGenerator == null) // 调试绘制被关闭或棋盘不可用时。
            {
                return; // 不做任何绘制。
            }

            Vector3 previous = boardGenerator.GetEntrancePosition(); // 折线从入口地台开始。

            for (int index = 0; index < path.Count; index++) // 依次连接通路上的每个格子。
            {
                Vector3 current = boardGenerator.GetCellWorldPosition(path[index].x, path[index].y); // 取得当前格子的世界坐标。
                Debug.DrawLine(previous, current, Color.green); // 用绿色线段连接上一个点和当前点。
                previous = current; // 更新起点，准备连接下一段。
            }

            Debug.DrawLine(previous, boardGenerator.GetHomePosition(), Color.green); // 最后一段从末格连到家园。
        }

        private static bool IsSamePath(List<Vector2Int> first, List<Vector2Int> second) // 比较两条通路是否完全一致。
        {
            if (first.Count != second.Count) // 长度不同就一定不一致。
            {
                return false; // 直接返回不同。
            }

            for (int index = 0; index < first.Count; index++) // 逐个比较每个格子坐标。
            {
                if (first[index] != second[index]) // 只要有一个格子不同。
                {
                    return false; // 就认为两条通路不同。
                }
            }

            return true; // 全部相同。
        }

        private void StartCharacterWalkHome(List<Vector2Int> path) // 启动角色回家的移动队列。
        {
            isWalking = true; // 标记角色开始通行。

            if (boardGenerator != null) // 锁定棋盘，防止玩家在角色行走过程中转动破坏通路。
            {
                boardGenerator.SetAllCellsLocked(true); // 锁定全部格子交互。
            }

            List<Vector3> waypoints = new List<Vector3>(); // 创建路径点列表。
            waypoints.Add(boardGenerator.GetEntrancePosition()); // 起点：入口地台。

            for (int index = 0; index < path.Count; index++) // 依次把通路上的每个格子中心加入路径。
            {
                waypoints.Add(boardGenerator.GetCellWorldPosition(path[index].x, path[index].y)); // 加入当前格子的世界坐标。
            }

            waypoints.Add(boardGenerator.GetHomePosition()); // 终点：温馨小家。

            if (boardGenerator.Character != null) // 如果主角实例有效。
            {
                boardGenerator.Character.WalkToHome(waypoints.ToArray(), OnCharacterArrivedHome); // 呼叫主角沿路径移动。
            }
            else // 兜底：若无角色组件。
            {
                OnCharacterArrivedHome(); // 直接完成。
            }
        }

        private void OnCharacterArrivedHome() // 角色抵达家门时的回调。
        {
            if (boardGenerator != null) // 棋盘有效时才能拿到关卡序号。
            {
                GameSaveSystem.MarkLevelCompleted(boardGenerator.CurrentLevelIndex); // 写入通关存档，供开始界面与关卡选择界面读取。
            }

            hasCompleted = true; // 记录关卡已完成。
            isWalking = false; // 结束移动状态。

            if (boardGenerator.Character != null) // 检查主角对象。
            {
                boardGenerator.Character.Celebrate(); // 让主角欢快跳跃庆祝。
            }

            if (gameStateController != null) // 检查状态控制器。
            {
                gameStateController.SetState(GameState.LevelComplete); // 将全局状态推进至通关完成。
            }

            Debug.Log("关卡成功：OC 已安全回到温馨的家！", this); // 控制台输出祝贺日志。
        }
    }
}
