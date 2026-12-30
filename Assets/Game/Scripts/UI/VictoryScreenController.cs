using UnityEngine; // 引入 MonoBehaviour 和 GameObject。
using UnityEngine.UI; // 引入 Text、Button 等 UGUI 控件。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class VictoryScreenController : MonoBehaviour // 通关结算界面的逻辑控制器。
    {
        [SerializeField] private Text titleText; // 通关标题。
        [SerializeField] private Text messageText; // 通关祝贺文案。
        [SerializeField] private Button nextLevelButton; // 下一关按钮。
        [SerializeField] private Button replayButton; // 重玩本关按钮。
        [SerializeField] private Button backButton; // 返回主菜单按钮。

        private BoardGenerator boardGenerator; // 棋盘生成器，用于读取当前关卡序号。
        private BoardPathChecker pathChecker; // 路线检测器，用于加载下一关或重玩。
        private GameStateController stateController; // 游戏状态控制器。
        private ScreenController screenController; // 界面管理器，用于返回开始界面。

        private void Awake() // Unity 唤醒生命周期。
        {
            boardGenerator = FindObjectOfType<BoardGenerator>(); // 查找棋盘生成器。
            pathChecker = FindObjectOfType<BoardPathChecker>(); // 查找路线检测器。
            stateController = FindObjectOfType<GameStateController>(); // 查找状态控制器。
            screenController = FindObjectOfType<ScreenController>(); // 查找界面管理器。
        }

        private void OnEnable() // 每次界面激活时刷新显示并订阅事件。
        {
            Refresh(); // 刷新标题和按钮状态。

            if (nextLevelButton != null) // 下一关按钮存在时。
            {
                nextLevelButton.onClick.AddListener(HandleNextLevelClicked); // 订阅点击回调。
            }

            if (replayButton != null) // 重玩按钮存在时。
            {
                replayButton.onClick.AddListener(HandleReplayClicked); // 订阅点击回调。
            }

            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.AddListener(HandleBackClicked); // 订阅点击回调。
            }
        }

        private void OnDisable() // 每次界面隐藏时取消事件订阅。
        {
            if (nextLevelButton != null) // 下一关按钮存在时。
            {
                nextLevelButton.onClick.RemoveListener(HandleNextLevelClicked); // 退订点击回调。
            }

            if (replayButton != null) // 重玩按钮存在时。
            {
                replayButton.onClick.RemoveListener(HandleReplayClicked); // 退订点击回调。
            }

            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.RemoveListener(HandleBackClicked); // 退订点击回调。
            }
        }

        private void Refresh() // 根据当前关卡状态刷新界面显示。
        {
            int currentIndex = boardGenerator != null ? boardGenerator.CurrentLevelIndex : 0; // 当前关卡序号。
            bool hasNext = boardGenerator != null && boardGenerator.HasNextLevel; // 是否存在下一关。

            if (titleText != null) // 标题文本存在时。
            {
                int levelNumber = currentIndex + 1; // 序号从 1 开始。
                titleText.text = $"第 {levelNumber} 关通关！"; // 显示通关标题。
            }

            if (messageText != null) // 祝贺文本存在时。
            {
                messageText.text = "道路已经完整贯通！\nOC 平安到家，顺利完成了本次冒险！"; // 显示祝贺文案。
            }

            if (nextLevelButton != null) // 下一关按钮存在时。
            {
                nextLevelButton.gameObject.SetActive(hasNext); // 没有下一关时隐藏按钮。
            }
        }

        private void HandleNextLevelClicked() // 处理下一关按钮点击。
        {
            if (boardGenerator == null || pathChecker == null) // 缺少必要组件时。
            {
                return; // 不做任何操作。
            }

            int nextIndex = boardGenerator.CurrentLevelIndex + 1; // 计算下一关序号。

            if (!LevelLibrary.HasLevel(nextIndex)) // 下一关不存在时。
            {
                return; // 不做任何操作。
            }

            pathChecker.LoadLevel(nextIndex); // 加载下一关。

            if (stateController != null) // 状态控制器存在时。
            {
                stateController.SetState(GameState.Playing); // 切换到游戏状态。
            }
        }

        private void HandleReplayClicked() // 处理重玩本关按钮点击。
        {
            if (pathChecker != null) // 路线检测器存在时。
            {
                pathChecker.RestartLevel(); // 重置当前关卡。
            }
        }

        private void HandleBackClicked() // 处理返回主菜单按钮点击。
        {
            if (stateController != null) // 状态控制器存在时。
            {
                stateController.SetState(GameState.MainMenu); // 切换回主菜单状态。
            }

            if (screenController != null) // 界面管理器存在时。
            {
                screenController.ShowStartScreen(); // 显示开始界面。
            }
        }
    }
}
