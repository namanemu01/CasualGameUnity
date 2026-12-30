using UnityEngine; // 引入 MonoBehaviour 和 GameObject。
using UnityEngine.UI; // 引入 Text、Button 等 UGUI 控件。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class HudController : MonoBehaviour // 游戏内 HUD 的逻辑控制器，负责显示关卡信息和操作按钮。
    {
        [SerializeField] private Text levelTitleText; // 显示当前关卡序号与名称。
        [SerializeField] private Text statusText; // 显示当前游戏状态提示。
        [SerializeField] private Button restartButton; // 重开本关按钮。
        [SerializeField] private Button backButton; // 返回主菜单按钮。

        private BoardGenerator boardGenerator; // 棋盘生成器，用于读取当前关卡数据。
        private BoardPathChecker pathChecker; // 路线检测器，用于读取连通与通关状态。
        private GameStateController stateController; // 游戏状态控制器。
        private ScreenController screenController; // 界面管理器，用于返回开始界面。

        private void Awake() // Unity 唤醒生命周期。
        {
            boardGenerator = FindObjectOfType<BoardGenerator>(); // 查找棋盘生成器。
            pathChecker = FindObjectOfType<BoardPathChecker>(); // 查找路线检测器。
            stateController = FindObjectOfType<GameStateController>(); // 查找状态控制器。
            screenController = FindObjectOfType<ScreenController>(); // 查找界面管理器。
        }

        private void OnEnable() // 每次 HUD 激活时订阅按钮事件。
        {
            if (restartButton != null) // 重开按钮存在时。
            {
                restartButton.onClick.AddListener(HandleRestartClicked); // 订阅点击回调。
            }

            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.AddListener(HandleBackClicked); // 订阅点击回调。
            }
        }

        private void OnDisable() // 每次 HUD 隐藏时取消事件订阅。
        {
            if (restartButton != null) // 重开按钮存在时。
            {
                restartButton.onClick.RemoveListener(HandleRestartClicked); // 退订点击回调。
            }

            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.RemoveListener(HandleBackClicked); // 退订点击回调。
            }
        }

        private void Update() // 每帧刷新 HUD 文本，保证关卡切换后立刻更新。
        {
            RefreshLevelTitle(); // 刷新关卡标题。
            RefreshStatusText(); // 刷新状态提示。
        }

        private void RefreshLevelTitle() // 根据当前关卡数据刷新标题。
        {
            if (levelTitleText == null) // 文本组件未绑定时。
            {
                return; // 不做任何刷新。
            }

            if (boardGenerator == null || boardGenerator.CurrentLevel == null) // 当前没有关卡数据时。
            {
                levelTitleText.text = "OC 回家计划"; // 显示游戏名作为占位。
                return; // 结束刷新。
            }

            int levelNumber = boardGenerator.CurrentLevelIndex + 1; // 序号从 1 开始显示。
            levelTitleText.text = $"第 {levelNumber} 关 · {boardGenerator.CurrentLevel.DisplayName}"; // 组合显示。
        }

        private void RefreshStatusText() // 根据路线检测器状态刷新提示文本。
        {
            if (statusText == null) // 文本组件未绑定时。
            {
                return; // 不做任何刷新。
            }

            if (pathChecker == null) // 路线检测器未绑定时。
            {
                statusText.text = "点击旋转水管，接通回家的路。"; // 显示默认引导。
                return; // 结束刷新。
            }

            if (pathChecker.HasCompleted) // 已经通关。
            {
                statusText.text = "🎉 通关成功！"; // 显示通关提示。
            }
            else if (pathChecker.IsWalking) // 角色正在回家。
            {
                statusText.text = "🚶 OC 正在回家..."; // 显示行走提示。
            }
            else if (pathChecker.IsRouteConnected) // 路线已连通，等待确认。
            {
                statusText.text = $"⚡ 保持连通 {pathChecker.ConnectedTime:F1} / {pathChecker.SuccessHoldSeconds:F1} 秒"; // 显示倒计时。
            }
            else // 其他情况。
            {
                statusText.text = "💡 旋转水管，把入口和家园接通。"; // 显示操作引导。
            }
        }

        private void HandleRestartClicked() // 处理重开按钮点击。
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
