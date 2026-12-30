using UnityEngine; // 引入 MonoBehaviour 和 GameObject。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class ScreenController : MonoBehaviour // 简易界面管理器：同一时刻只保留一个激活的界面面板。
    {
        [SerializeField] private GameObject startScreen; // 开始界面，玩家还没进入关卡时显示。
        [SerializeField] private GameObject hudScreen; // 游戏内 HUD，进入关卡后显示。
        [SerializeField] private GameObject levelSelectScreen; // 关卡选择界面，从开始界面进入。
        [SerializeField] private GameObject victoryScreen; // 通关结算界面，完成一关后显示。

        private GameStateController stateController; // 缓存游戏状态控制器，用它驱动界面切换。

        private void Awake() // Unity 唤醒生命周期。
        {
            stateController = FindObjectOfType<GameStateController>(); // 场景中查找状态控制器。

            if (stateController == null) // 没有状态控制器时。
            {
                Debug.LogError("ScreenController 找不到 GameStateController，界面将无法自动切换。", this); // 输出错误。
            }
        }

        private void Start() // 场景加载完成后先按当前状态刷新一次。
        {
            Refresh(); // 避免初始状态与面板不一致。
        }

        private void OnEnable() // 订阅状态变化事件。
        {
            if (stateController != null) // 控制器存在时。
            {
                stateController.StateChanged += HandleStateChanged; // 订阅状态切换事件。
            }
        }

        private void OnDisable() // 取消订阅，避免组件销毁后仍收到事件。
        {
            if (stateController != null) // 控制器存在时。
            {
                stateController.StateChanged -= HandleStateChanged; // 退订事件。
            }
        }

        public void ShowStartScreen() // 切回开始界面。
        {
            SetActiveScreen(startScreen); // 只显示开始界面。
        }

        public void ShowHudScreen() // 显示游戏内 HUD。
        {
            SetActiveScreen(hudScreen); // 只显示 HUD。
        }

        public void ShowLevelSelectScreen() // 显示关卡选择界面。
        {
            SetActiveScreen(levelSelectScreen); // 只显示关卡选择。
        }

        public void ShowVictoryScreen() // 显示通关结算界面。
        {
            SetActiveScreen(victoryScreen); // 只显示结算界面。
        }

        public void HideAllScreens() // 隐藏所有界面，供特殊过渡阶段使用。
        {
            SetActiveScreen(null); // 传入空表示全部隐藏。
        }

        private void HandleStateChanged(GameState previousState, GameState nextState) // 状态变化时刷新界面。
        {
            Refresh(); // 直接根据最新状态整体刷新。
        }

        private void Refresh() // 根据当前游戏状态决定显示哪个界面。
        {
            if (stateController == null) // 没有状态控制器时。
            {
                return; // 不做任何切换。
            }

            switch (stateController.CurrentState) // 根据状态选择界面。
            {
                case GameState.MainMenu: // 主菜单状态。
                    ShowStartScreen(); // 显示开始界面。
                    break; // 结束分支。
                case GameState.Playing: // 游戏进行中。
                case GameState.Paused: // 暂停状态也属于游戏内。
                    ShowHudScreen(); // 显示 HUD。
                    break; // 结束分支。
                case GameState.LevelComplete: // 通关状态。
                    ShowVictoryScreen(); // 显示结算界面。
                    break; // 结束分支。
                default: // 其他未处理的状态。
                    HideAllScreens(); // 全部隐藏。
                    break; // 结束分支。
            }
        }

        private void SetActiveScreen(GameObject activeScreen) // 只保留一个界面激活，其余全部隐藏。
        {
            SetScreenActive(startScreen, activeScreen); // 处理开始界面。
            SetScreenActive(hudScreen, activeScreen); // 处理 HUD。
            SetScreenActive(levelSelectScreen, activeScreen); // 处理关卡选择界面。
            SetScreenActive(victoryScreen, activeScreen); // 处理结算界面。
        }

        private void SetScreenActive(GameObject screen, GameObject activeScreen) // 比较目标界面与需要激活的界面。
        {
            if (screen == null) // 没有绑定该界面时。
            {
                return; // 直接跳过。
            }

            screen.SetActive(screen == activeScreen); // 只有匹配的对象才会被激活。
        }
    }
}
