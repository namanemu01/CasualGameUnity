using UnityEngine; // 引入 UI 事件与组件。
using UnityEngine.UI; // 引入 Button、Text 等 UGUI 控件。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class StartScreenController : MonoBehaviour // 开始界面的逻辑控制器，负责按钮点击与关卡入口选择。
    {
        [SerializeField] private Button startButton; // “开始游戏”按钮。
        [SerializeField] private Button levelSelectButton; // “选择关卡”按钮。
        [SerializeField] private Text progressText; // 显示当前进度的文本。
        [SerializeField] private ScreenController screenController; // 界面管理器，用于切到关卡选择界面。

        private GameStateController stateController; // 游戏状态控制器。
        private BoardGenerator boardGenerator; // 棋盘生成器，进入关卡前需要解锁。
        private BoardPathChecker pathChecker; // 路线检测器，进入关卡前需要重置状态。

        private void Awake() // Unity 唤醒生命周期。
        {
            if (screenController == null) // 如果未在 Inspector 中手动绑定。
            {
                screenController = FindObjectOfType<ScreenController>(); // 自动在场景中寻找界面管理器。
            }

            stateController = FindObjectOfType<GameStateController>(); // 查找状态控制器。
            boardGenerator = FindObjectOfType<BoardGenerator>(); // 查找棋盘生成器。
            pathChecker = FindObjectOfType<BoardPathChecker>(); // 查找路线检测器。
        }

        private void OnEnable() // 每次界面激活时刷新按钮和进度显示。
        {
            RefreshUI(); // 先刷新一次，避免显示过期数据。

            if (startButton != null) // 绑定开始按钮点击事件。
            {
                startButton.onClick.AddListener(HandleStartClicked); // 订阅点击回调。
            }

            if (levelSelectButton != null) // 绑定选择关卡按钮点击事件。
            {
                levelSelectButton.onClick.AddListener(HandleLevelSelectClicked); // 订阅点击回调。
            }
        }

        private void OnDisable() // 每次界面隐藏时取消事件订阅，防止重复触发。
        {
            if (startButton != null) // 开始按钮存在时。
            {
                startButton.onClick.RemoveListener(HandleStartClicked); // 退订点击回调。
            }

            if (levelSelectButton != null) // 选择关卡按钮存在时。
            {
                levelSelectButton.onClick.RemoveListener(HandleLevelSelectClicked); // 退订点击回调。
            }
        }

        private void RefreshUI() // 根据存档和关卡库刷新界面显示。
        {
            int totalLevels = LevelLibrary.Count; // 读取关卡总数。
            int completedLevels = GameSaveSystem.CompletedCount; // 读取已通关数量。

            if (progressText != null) // 进度文本存在时。
            {
                progressText.text = $"已通过 {completedLevels} / {totalLevels} 关"; // 显示进度。
            }

            if (startButton != null) // 开始按钮存在时。
            {
                startButton.interactable = totalLevels > 0; // 没有关卡时禁用按钮。
            }
        }

        private void HandleStartClicked() // 处理“开始游戏”按钮点击。
        {
            int levelCount = LevelLibrary.Count; // 读取关卡总数。

            if (levelCount == 0) // 没有可用关卡时。
            {
                Debug.LogWarning("当前没有任何关卡，无法开始游戏。"); // 输出警告。
                return; // 不执行后续逻辑。
            }

            int targetLevel = GameSaveSystem.GetNextPlayableLevel(levelCount); // 根据存档计算下一关。

            if (pathChecker != null) // 路线检测器存在时。
            {
                pathChecker.LoadLevel(targetLevel); // 直接加载目标关卡并重置通关状态。
            }
            else if (boardGenerator != null) // 没有检测器时退化为只加载棋盘。
            {
                boardGenerator.LoadLevel(targetLevel); // 加载指定关卡。
                boardGenerator.SetAllCellsLocked(false); // 解锁所有格子。
            }

            if (stateController != null) // 状态控制器存在时。
            {
                stateController.SetState(GameState.Playing); // 切换到游戏状态。
            }
        }

        private void HandleLevelSelectClicked() // 处理“选择关卡”按钮点击。
        {
            if (screenController != null) // 界面管理器存在时。
            {
                screenController.ShowLevelSelectScreen(); // 显示关卡选择界面。
            }
        }
    }
}
