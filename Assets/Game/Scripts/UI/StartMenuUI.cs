using UnityEngine; // 引入 Unity 基础功能，让脚本可以使用 MonoBehaviour、GUI 和 GUIStyle。

namespace CasualGame // 使用项目命名空间，避免和其他代码中的同名类冲突。
{
    public sealed class StartMenuUI : MonoBehaviour // 定义当前原型使用的开始界面控制器。
    {
        private GameStateController gameStateController; // 缓存全局游戏状态控制器引用。
        private BoardGenerator boardGenerator; // 缓存棋盘生成器引用，用于开始游戏时解锁格子。
        private GUIStyle titleStyle; // 缓存开始界面标题的绘制样式。
        private GUIStyle subtitleStyle; // 缓存开始界面副标题的绘制样式。
        private GUIStyle buttonStyle; // 缓存开始按钮的绘制样式。

        private void Awake() // Unity 在对象唤醒时调用一次，用于查找开始界面需要的组件。
        {
            gameStateController = FindObjectOfType<GameStateController>(); // 在当前场景中查找全局游戏状态控制器。
            boardGenerator = FindObjectOfType<BoardGenerator>(); // 在当前场景中查找棋盘生成器。
        }

        private void OnGUI() // Unity 每帧调用即时 GUI 绘制回调。
        {
            if (gameStateController == null || gameStateController.CurrentState != GameState.MainMenu) // 只有游戏处于主菜单状态时才绘制开始界面。
            {
                return; // 已经进入游戏后停止绘制开始界面。
            }

            EnsureStyles(); // 确保所有界面样式已经完成初始化。
            DrawOverlay(); // 绘制覆盖在测试棋盘上方的开始界面。
        }

        private void EnsureStyles() // 创建并缓存开始界面所需的文字和按钮样式。
        {
            if (titleStyle != null) // 如果样式已经创建过。
            {
                return; // 直接复用已有样式，避免每帧重复创建对象。
            }

            titleStyle = new GUIStyle(GUI.skin.label); // 基于 Unity 默认标签创建标题样式。
            titleStyle.fontSize = 34; // 使用较大字号突出游戏标题。
            titleStyle.fontStyle = FontStyle.Bold; // 将标题设置为粗体。
            titleStyle.alignment = TextAnchor.MiddleCenter; // 让标题在区域中水平和垂直居中。
            titleStyle.normal.textColor = Color.white; // 使用白色标题文字适配临时深色背景。

            subtitleStyle = new GUIStyle(GUI.skin.label); // 创建副标题文字样式。
            subtitleStyle.fontSize = 18; // 使用适合说明文字的字号。
            subtitleStyle.alignment = TextAnchor.MiddleCenter; // 将说明文字居中显示。
            subtitleStyle.normal.textColor = new Color(0.85f, 0.95f, 1f); // 使用浅蓝白色区分副标题。

            buttonStyle = new GUIStyle(GUI.skin.button); // 基于 Unity 默认按钮创建开始按钮样式。
            buttonStyle.fontSize = 22; // 设置适合点击的按钮文字大小。
            buttonStyle.fontStyle = FontStyle.Bold; // 加粗按钮文字，提升识别度。
        }

        private void DrawOverlay() // 绘制开始界面背景、标题、说明和开始按钮。
        {
            GUI.color = new Color(0.04f, 0.1f, 0.18f, 0.94f); // 设置深色半透明覆盖层颜色。
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture); // 用白色纹理铺满屏幕并显示覆盖层颜色。
            GUI.color = Color.white; // 恢复 GUI 默认颜色，避免影响后续其他界面绘制。

            float panelWidth = Mathf.Min(680f, Screen.width * 0.82f); // 根据窗口宽度计算适合桌面和手机的内容宽度。
            float centerX = (Screen.width - panelWidth) * 0.5f; // 计算内容区域的水平居中位置。
            float centerY = Screen.height * 0.32f; // 将开始界面内容放在屏幕上方偏中位置。

            GUI.Label(new Rect(centerX, centerY, panelWidth, 70f), "OC 回家计划", titleStyle); // 绘制当前原型的临时游戏标题。
            GUI.Label(new Rect(centerX, centerY + 82f, panelWidth, 46f), "旋转水管，接通回家的路", subtitleStyle); // 绘制一句简短玩法目标。

            float buttonWidth = Mathf.Min(360f, panelWidth * 0.78f); // 计算开始按钮宽度，避免窄屏溢出。
            float buttonX = (Screen.width - buttonWidth) * 0.5f; // 计算开始按钮水平居中位置。
            Rect buttonRect = new Rect(buttonX, centerY + 170f, buttonWidth, 64f); // 创建开始按钮的屏幕区域。

            if (GUI.Button(buttonRect, "开始游戏", buttonStyle)) // 绘制开始按钮并检测玩家点击。
            {
                StartGame(); // 点击后进入当前测试关卡。
            }
        }

        private void StartGame() // 执行从主菜单进入游戏的状态切换。
        {
            if (boardGenerator != null) // 检查棋盘生成器是否已经找到。
            {
                boardGenerator.SetAllCellsLocked(false); // 解锁所有管道格子，让玩家可以开始操作。
            }

            if (gameStateController != null) // 检查游戏状态控制器是否有效。
            {
                gameStateController.SetState(GameState.Playing); // 将游戏状态从主菜单切换为进行中。
            }
        }
    }
}
