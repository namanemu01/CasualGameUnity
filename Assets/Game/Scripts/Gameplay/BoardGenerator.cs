using UnityEngine; // 引入 Unity 的基础功能，例如 MonoBehaviour、Vector3、Transform、GameObject 和 Instantiate。

namespace CasualGame // 使用项目自己的命名空间，避免脚本类名和其他插件发生冲突。
{
    public sealed class BoardGenerator : MonoBehaviour // 定义挂载到 PuzzleBoard 上的棋盘与场景元素生成器。
    {
        [SerializeField] private float cellSize = 2f; // 保存每个格子的边长，单位是 Unity 世界单位。
        [SerializeField] private float cellGap = 0.15f; // 保存相邻格子之间的间距，避免边缘紧贴。
        [SerializeField] private PipeCell cellPrefab; // 保存单个格子预制体，棋盘会复制它来构造网格。
        [SerializeField] private GameObject entranceMarkerPrefab; // 起点入口标志物预制体槽位：留空时使用占位图自动拼一个。
        [SerializeField] private GameObject homeMarkerPrefab; // 终点家园标志物预制体槽位：留空时使用占位图自动拼一个。
        [SerializeField] private GameObject characterPrefab; // 主角 OC 预制体槽位：需要挂 OCCharacter 脚本，留空时使用占位图自动拼一个。
        [SerializeField] private int startLevelIndex = 0; // 保存启动时从第几关开始，方便调试时直接跳到某一关。

        private PipeCell[,] cells; // 二维数组缓存所有生成的管道格子。
        private GameObject entranceMarker; // 缓存起点入口（角色初始出发点）的视觉标志物。
        private GameObject homeMarker; // 缓存终点小屋（OC 的温馨家园）的视觉标志物。
        private OCCharacter character; // 缓存场景中的主角 OC 实例。
        private LevelDefinition currentLevel; // 缓存当前正在玩的关卡数据。

        public LevelDefinition CurrentLevel => currentLevel; // 对外提供当前关卡数据。
        public int CurrentLevelIndex { get; private set; } // 对外提供当前关卡序号。
        public int Columns => currentLevel != null ? currentLevel.Columns : 0; // 列数改由关卡数据决定。
        public int Rows => currentLevel != null ? currentLevel.Rows : 0; // 行数改由关卡数据决定。
        public OCCharacter Character => character; // 对外提供场景主角引用。
        public Vector2Int EntranceCell => currentLevel != null ? currentLevel.EntranceCell : Vector2Int.zero; // 入口坐标来自关卡数据。
        public Vector2Int ExitCell => currentLevel != null ? currentLevel.ExitCell : Vector2Int.zero; // 出口坐标来自关卡数据。
        public PipeDirection EntranceSide => currentLevel != null ? currentLevel.EntranceSide : PipeDirection.Left; // 入口方向来自关卡数据。
        public PipeDirection ExitSide => currentLevel != null ? currentLevel.ExitSide : PipeDirection.Right; // 出口方向来自关卡数据。
        public int RotationBudget => currentLevel != null ? currentLevel.RotationBudget : 3; // 旋转次数上限来自关卡数据。
        public bool HasNextLevel => LevelLibrary.HasLevel(CurrentLevelIndex + 1); // 对外提供后面是否还有关卡。

        private void Awake() // Unity 唤醒生命周期，自动确保核心配套组件完备。
        {
            LoadLevelData(startLevelIndex); // 先把要玩的关卡数据准备好，后面的生成与寻路都依赖它。
            EnsureDependencies(); // 自动检查并补齐路线检测器与界面组件。
        }

        public void LoadLevel(int levelIndex) // 切换到指定关卡并按新数据重建棋盘。
        {
            LoadLevelData(levelIndex); // 换掉当前关卡数据。
            GenerateBoard(); // 立刻按新数据重建棋盘。
        }

        public bool IsInsideBoard(Vector2Int cell) // 判断一个网格坐标是否落在当前棋盘范围内。
        {
            return cell.x >= 0 && cell.x < Columns && cell.y >= 0 && cell.y < Rows; // 横纵坐标都在范围内才算有效。
        }

        private void LoadLevelData(int levelIndex) // 记录关卡序号并从关卡库取出数据。
        {
            CurrentLevelIndex = Mathf.Max(0, levelIndex); // 序号不允许为负。
            currentLevel = LevelLibrary.GetLevel(CurrentLevelIndex); // 取出对应关卡。
        }

        private void Start() // Unity 在场景运行开始时自动调用。
        {
            GenerateBoard(); // 生成棋盘及相关出入口和角色。
        }

        public PipeCell GetCell(int column, int row) // 根据列号和行号返回指定位置的格子。
        {
            if (cells == null || column < 0 || column >= Columns || row < 0 || row >= Rows) // 校验数组与坐标边界合法性。
            {
                return null; // 非法坐标返回空。
            }

            return cells[column, row]; // 返回对应单元格。
        }

        public Vector3 GetCellWorldPosition(int column, int row) // 获取指定格子的世界空间中心坐标。
        {
            PipeCell cell = GetCell(column, row); // 先获取格子对象。

            if (cell != null) // 如果格子存在。
            {
                return cell.transform.position; // 返回格子的世界坐标。
            }

            return transform.position; // 容错处理：若无格子则返回棋盘中心。
        }

        public Vector3 GetEntrancePosition() // 获取起点入口的世界坐标。
        {
            if (entranceMarker != null) // 如果入口对象已生成。
            {
                return entranceMarker.transform.position; // 返回入口的世界坐标。
            }

            return transform.position + EntranceSide.ToWorldOffset() * (cellSize + cellGap); // 兜底：按入口方向从棋盘中心朝外推算一个格距。
        }

        public Vector3 GetHomePosition() // 获取终点家园的世界坐标。
        {
            if (homeMarker != null) // 如果家园对象已生成。
            {
                return homeMarker.transform.position; // 返回家园的世界坐标。
            }

            return transform.position + ExitSide.ToWorldOffset() * (cellSize + cellGap); // 兜底：按出口方向从棋盘中心朝外推算一个格距。
        }

        public void SetAllCellsLocked(bool locked) // 批量锁定或解锁棋盘上所有格子的交互。
        {
            if (cells == null) // 检查网格数组是否存在。
            {
                return; // 为空直接返回。
            }

            for (int r = 0; r < Rows; r++) // 遍历所有行。
            {
                for (int c = 0; c < Columns; c++) // 遍历所有列。
                {
                    if (cells[c, r] != null) // 确保格子有效。
                    {
                        cells[c, r].SetLocked(locked); // 设置锁定状态。
                    }
                }
            }
        }

        public void ResetBoard() // 重置整个棋盘到关卡初始状态。
        {
            if (cells != null) // 检查格子数组。
            {
                for (int r = 0; r < Rows; r++) // 遍历行。
                {
                    for (int c = 0; c < Columns; c++) // 遍历列。
                    {
                        if (cells[c, r] != null) // 检查单元格。
                        {
                            cells[c, r].ResetRotation(); // 重置旋转角度与状态。
                        }
                    }
                }
            }

            if (character != null) // 检查主角对象。
            {
                character.ResetCharacter(GetEntrancePosition()); // 将主角复位至入口处。
            }
        }

        private void EnsureDependencies() // 检查并自动挂载路线检测与用户界面组件。
        {
            if (GetComponent<BoardPathChecker>() == null) // 如果当前物体上没有路线检测器。
            {
                gameObject.AddComponent<BoardPathChecker>(); // 自动添加路线检测组件。
            }

            // 原来自动挂载的 GameUI 是 IMGUI 临时界面，已经被 UGUI 的 ScreenController 接管，这里不再自动创建。
        }

        private void GenerateBoard() // 构建棋盘网格、出入口及主角。
        {
            if (cellPrefab == null) // 校验预制体引用。
            {
                Debug.LogError("BoardGenerator 缺少 Cell Prefab 引用！", this); // 报错提示。
                return; // 退出生成流程。
            }

            if (currentLevel == null) // 校验关卡数据是否可用。
            {
                Debug.LogError("当前没有可用的关卡数据，无法生成棋盘。", this); // 报错提示。
                return; // 退出生成流程。
            }

            ClearBoard(); // 清除现有动态子对象。
            cells = new PipeCell[Columns, Rows]; // 按关卡尺寸重新分配单元格数组。

            for (int row = 0; row < Rows; row++) // 逐行生成。
            {
                for (int column = 0; column < Columns; column++) // 逐列生成。
                {
                    PipeCell cell = Instantiate(cellPrefab, transform); // 实例化单元格。
                    cell.name = $"Cell_{column}_{row}"; // 设置坐标命名。
                    cell.transform.localPosition = ComputeCellLocalPosition(column, row); // 按列行号算出居中排布的局部坐标。
                    cell.transform.localScale = Vector3.one * cellSize; // 按单元格大小缩放。
                    cell.Configure(currentLevel.GetShape(column, row), currentLevel.GetRotationSteps(column, row), currentLevel.RotationBudget); // 按关卡数据配置管型、初始朝向和旋转上限。
                    cells[column, row] = cell; // 存入二维数组。
                }
            }

            CreateEntranceMarker(EntranceCell, EntranceSide); // 在入口格子外侧创建起点标志物。
            CreateHomeMarker(ExitCell, ExitSide); // 在出口格子外侧创建终点家园标志物。
            SpawnCharacter(entranceMarker.transform.localPosition); // 在起点处生成主角 OC。
        }

        private Vector3 ComputeCellLocalPosition(int column, int row) // 计算某个格子在棋盘本地空间中的中心坐标。
        {
            float step = cellSize + cellGap; // 计算相邻两个格子中心之间的距离。
            float boardWidth = (Columns - 1) * step; // 计算网格从最左中心到最右中心的宽度。
            float boardHeight = (Rows - 1) * step; // 计算网格从最下中心到最上中心的高度。

            return new Vector3( // 返回把整盘居中之后的结果。
                column * step - boardWidth * 0.5f, // 横坐标从左到右递增，并整体居中。
                row * step - boardHeight * 0.5f, // 纵坐标从下到上递增，并整体居中。
                0f); // 所有格子都放在同一个平面上。
        }

        private Vector3 ComputeMarkerLocalPosition(Vector2Int cell, PipeDirection side) // 计算出入口标志物的局部坐标。
        {
            float step = cellSize + cellGap; // 标志物要贴在格子外侧，距离正好取一个格距。
            return ComputeCellLocalPosition(cell.x, cell.y) + side.ToWorldOffset() * step; // 从格子中心朝外偏移一个格距。
        }

        private void CreateEntranceMarker(Vector2Int cell, PipeDirection side) // 创建起点入口的立体标志物。
        {
            entranceMarker = new GameObject("Entrance_Marker"); // 创建标志物游戏对象。
            entranceMarker.transform.SetParent(transform, false); // 挂载至棋盘。
            entranceMarker.transform.localPosition = ComputeMarkerLocalPosition(cell, side); // 放到入口格子的外侧。
            entranceMarker.transform.localRotation = Quaternion.Euler(0f, 0f, side.Opposite().ToZAngle()); // 旋转标志物，让它的本地 +X 指向棋盘内部。

            if (entranceMarkerPrefab != null) // 如果已经在 Inspector 里指定了正式预制体。
            {
                GameObject instance = Instantiate(entranceMarkerPrefab, entranceMarker.transform, false); // 从预制体实例化一份。
                instance.transform.localPosition = Vector3.zero; // 对齐到标志物原点。
                StripColliders(instance); // 清掉预制体里可能带下来的碰撞体，避免遮挡点击。
                return; // 正式美术就位，不再生成占位图。
            }

            CreateMarkerSprite(entranceMarker.transform, "Platform", PlaceholderSpriteFactory.Circle, new Color(0.2f, 0.6f, 1f), new Vector3(1.6f, 1.6f, 1f), Vector3.zero, 0f); // 创建圆形出发地台，涂上清澈的天蓝色。
            CreateMarkerSprite(entranceMarker.transform, "PipeStub", PlaceholderSpriteFactory.PipeArm, new Color(0.35f, 0.65f, 0.95f), new Vector3(0.5f, 0.6f, 1f), new Vector3(0.55f, 0f, 0f), -90f); // 创建伸向棋盘的对接管道口，与常规管道同色。
        }

        private void CreateHomeMarker(Vector2Int cell, PipeDirection side) // 创建终点小家的立体标志物。
        {
            homeMarker = new GameObject("Home_Marker"); // 创建家园游戏对象。
            homeMarker.transform.SetParent(transform, false); // 挂载至棋盘。
            homeMarker.transform.localPosition = ComputeMarkerLocalPosition(cell, side); // 放到出口格子的外侧。
            // 小屋整体保持不旋转，这样无论出口在上下左右哪一侧，屋顶和房子都始终端正地朝向相机。

            if (homeMarkerPrefab != null) // 如果已经在 Inspector 里指定了正式预制体。
            {
                GameObject instance = Instantiate(homeMarkerPrefab, homeMarker.transform, false); // 从预制体实例化一份。
                instance.transform.localPosition = Vector3.zero; // 对齐到标志物原点。
                StripColliders(instance); // 清掉可能带下来的碰撞体。
                return; // 正式美术就位，不再生成占位图。
            }

            CreateMarkerSprite(homeMarker.transform, "House", PlaceholderSpriteFactory.House, new Color(0.95f, 0.88f, 0.72f), new Vector3(1.6f, 1.6f, 1f), new Vector3(0f, -0.1f, 0f), 0f); // 创建小屋主体，涂上温暖的暖黄色。
        }

        private void SpawnCharacter(Vector3 entranceLocalPos) // 在起点入口位置实例化主角 OC。
        {
            GameObject charObj; // 声明主角游戏对象引用。

            if (characterPrefab != null) // 如果已经在 Inspector 里指定了正式角色预制体。
            {
                charObj = Instantiate(characterPrefab, transform, false); // 从预制体实例化一份。
            }
            else // 没有正式预制体。
            {
                charObj = new GameObject("OC_Character"); // 创建主角游戏对象。
                charObj.transform.SetParent(transform, false); // 挂载为棋盘子节点。
            }

            charObj.name = "OC_Character"; // 统一命名，便于层级视图识别。
            charObj.transform.SetParent(transform, false); // 挂载为棋盘子节点。
            charObj.transform.localPosition = entranceLocalPos; // 放置在起点坐标处。

            character = charObj.GetComponent<OCCharacter>(); // 尝试取预制体上已有的 OC 控制脚本。

            if (character == null) // 预制体上没有挂脚本时。
            {
                character = charObj.AddComponent<OCCharacter>(); // 自动补上 OC 控制脚本。
            }

            character.SetBasePosition(charObj.transform.position); // 初始化角色的基准站位。
        }

        private void ClearBoard() // 销毁现有所有动态生成的子对象。
        {
            for (int index = transform.childCount - 1; index >= 0; index--) // 倒序遍历所有子物体。
            {
                Destroy(transform.GetChild(index).gameObject); // 销毁当前子物体。
            }
        }

        private void StripColliders(GameObject targetObj) // 清除物体上的所有碰撞体。
        {
            Collider[] colliders = targetObj.GetComponentsInChildren<Collider>(true); // 检索全部碰撞体。

            for (int i = 0; i < colliders.Length; i++) // 遍历所有碰撞组件。
            {
                Destroy(colliders[i]); // 销毁碰撞组件。
            }
        }

        private static GameObject CreateMarkerSprite(Transform parent, string childName, Sprite sprite, Color color, Vector3 localScale, Vector3 localPos, float zAngle) // 创建标志物上的 Sprite 占位部件。
        {
            GameObject child = new GameObject(childName); // 创建子物体。
            child.transform.SetParent(parent, false); // 挂到标志物节点下。
            child.transform.localPosition = localPos; // 设置本地坐标。
            child.transform.localScale = localScale; // 设置显示尺寸。
            child.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle); // 应用自身朝向。
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>(); // 添加精灵渲染器。
            renderer.sprite = sprite; // 设置占位图。
            renderer.color = color; // 染色。
            return child; // 返回创建好的部件。
        }

    }
}
