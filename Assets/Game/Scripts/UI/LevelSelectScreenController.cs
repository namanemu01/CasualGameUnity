using UnityEngine; // 引入 MonoBehaviour、Transform、RectTransform、GameObject。
using UnityEngine.UI; // 引入 Button、Text、ScrollRect 等 UGUI 控件。

namespace CasualGame // 使用项目命名空间，保持与整体架构一致。
{
    public sealed class LevelSelectScreenController : MonoBehaviour // 关卡选择界面的逻辑控制器，负责生成关卡按钮列表。
    {
        [SerializeField] private Button levelButtonPrefab; // 关卡按钮预制体，运行时循环实例化。
        [SerializeField] private RectTransform levelButtonContainer; // 按钮容器，通常是一个 Grid Layout Group。
        [SerializeField] private Button backButton; // 返回开始界面的按钮。
        [SerializeField] private ScreenController screenController; // 界面管理器，用于返回开始界面。

        private bool contentBuilt; // 标记按钮列表是否已经生成，避免重复创建。

        private void Awake() // Unity 唤醒生命周期。
        {
            if (screenController == null) // 如果未在 Inspector 中手动绑定。
            {
                screenController = FindObjectOfType<ScreenController>(); // 自动在场景中寻找界面管理器。
            }
        }

        private void OnEnable() // 每次界面激活时确保按钮列表已经生成。
        {
            EnsureContentBuilt(); // 如果还没有按钮就生成一次。

            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.AddListener(HandleBackClicked); // 订阅点击回调。
            }
        }

        private void OnDisable() // 每次界面隐藏时取消事件订阅。
        {
            if (backButton != null) // 返回按钮存在时。
            {
                backButton.onClick.RemoveListener(HandleBackClicked); // 退订点击回调。
            }
        }

        private void EnsureContentBuilt() // 保证关卡按钮只生成一次。
        {
            if (contentBuilt) // 已经生成过。
            {
                return; // 直接返回。
            }

            if (levelButtonPrefab == null || levelButtonContainer == null) // 预制体或容器缺失时。
            {
                Debug.LogError("LevelSelectScreenController 缺少关卡按钮预制体或容器引用。", this); // 输出错误。
                return; // 不做任何生成。
            }

            int totalLevels = LevelLibrary.Count; // 读取关卡总数。

            for (int index = 0; index < totalLevels; index++) // 逐个生成按钮。
            {
                Button button = Instantiate(levelButtonPrefab, levelButtonContainer); // 实例化按钮。
                button.name = $"LevelButton_{index + 1:00}"; // 给按钮一个有序的名字，方便调试。

                Text label = button.GetComponentInChildren<Text>(true); // 取按钮上的文字组件。

                if (label != null) // 文字组件存在时。
                {
                    label.text = $"{index + 1}"; // 显示关卡序号，从 1 开始。
                }

                int capturedIndex = index; // 捕获当前序号，避免闭包共享变量问题。

                button.onClick.AddListener(() => HandleLevelButtonClicked(capturedIndex)); // 绑定点击回调。
            }

            contentBuilt = true; // 标记内容已经生成。
        }

        private void HandleLevelButtonClicked(int levelIndex) // 处理某个关卡按钮被点击。
        {
            BoardPathChecker pathChecker = FindObjectOfType<BoardPathChecker>(); // 查找路线检测器。
            BoardGenerator boardGenerator = FindObjectOfType<BoardGenerator>(); // 查找棋盘生成器。
            GameStateController stateController = FindObjectOfType<GameStateController>(); // 查找状态控制器。

            if (pathChecker != null) // 路线检测器存在时。
            {
                pathChecker.LoadLevel(levelIndex); // 加载指定关卡并重置状态。
            }
            else if (boardGenerator != null) // 没有检测器时退化为只加载棋盘。
            {
                boardGenerator.LoadLevel(levelIndex); // 加载指定关卡。
                boardGenerator.SetAllCellsLocked(false); // 解锁所有格子。
            }

            if (stateController != null) // 状态控制器存在时。
            {
                stateController.SetState(GameState.Playing); // 切换到游戏状态。
            }
        }

        private void HandleBackClicked() // 处理返回按钮点击。
        {
            if (screenController != null) // 界面管理器存在时。
            {
                screenController.ShowStartScreen(); // 返回开始界面。
            }
        }
    }
}
