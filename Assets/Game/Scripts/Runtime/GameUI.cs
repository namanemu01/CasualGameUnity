using UnityEngine; // 引入 Unity 基础功能，让脚本可以使用 MonoBehaviour、GUI、Rect、GUIStyle 等界面绘制工具。

namespace CasualGame // 使用项目命名空间，保持与项目整体架构一致。
{
    public sealed class GameUI : MonoBehaviour // 定义关卡即时界面 HUD 与通关交互组件。
    {
        [SerializeField] private BoardPathChecker pathChecker; // 保存路线检测器引用，用于获取通关与连通进度。
        [SerializeField] private GameStateController gameStateController; // 保存游戏状态控制器引用。
        [SerializeField] private BoardGenerator boardGenerator; // 保存棋盘生成器引用，用于读取当前关卡信息。

        private GUIStyle titleStyle; // 缓存标题文字样式。
        private GUIStyle tipStyle; // 缓存提示与状态文字样式。
        private GUIStyle victoryBoxStyle; // 缓存胜利弹窗背景框样式。
        private GUIStyle buttonStyle; // 缓存按钮交互样式。

        private void Awake() // 组件生命周期唤醒方法。
        {
            if (pathChecker == null) // 如果未在 Inspector 中手动指定。
            {
                pathChecker = FindObjectOfType<BoardPathChecker>(); // 自动在场景中寻找路线检测器。
            }

            if (gameStateController == null) // 如果未手动绑定状态控制器。
            {
                gameStateController = FindObjectOfType<GameStateController>(); // 自动在场景中寻找状态控制器。
            }

            if (boardGenerator == null) // 如果还没有棋盘生成器引用。
            {
                boardGenerator = FindObjectOfType<BoardGenerator>(); // 自动在场景中寻找棋盘生成器。
            }
        }

        private void OnGUI() // Unity 原生即时 UI 绘制回调。
        {
            EnsureStyles(); // 确保界面样式已正确初始化。
            DrawTopHUD(); // 绘制顶部关卡目标与状态信息。

            if (pathChecker != null && pathChecker.HasCompleted) // 当关卡已顺利完成时。
            {
                DrawVictoryDialog(); // 弹出通关祝贺与重玩弹窗。
            }
        }

        private void EnsureStyles() // 检查并创建统一美观的 GUI 绘制样式。
        {
            if (titleStyle != null) // 如果已经初始化过。
            {
                return; // 直接复用。
            }

            titleStyle = new GUIStyle(GUI.skin.label); // 基于默认标签创建标题样式。
            titleStyle.fontSize = 24; // 设置大号字号。
            titleStyle.fontStyle = FontStyle.Bold; // 加粗显示。
            titleStyle.alignment = TextAnchor.MiddleCenter; // 居中对齐。
            titleStyle.normal.textColor = new Color(1f, 0.95f, 0.7f); // 温暖金黄色。

            tipStyle = new GUIStyle(GUI.skin.label); // 创建说明文本样式。
            tipStyle.fontSize = 16; // 设置标准字号。
            tipStyle.alignment = TextAnchor.MiddleCenter; // 居中对齐。
            tipStyle.normal.textColor = Color.white; // 白色文本。

            victoryBoxStyle = new GUIStyle(GUI.skin.box); // 创建胜利弹窗底框样式。
            victoryBoxStyle.fontSize = 20; // 设置弹窗文本字号。
            victoryBoxStyle.alignment = TextAnchor.UpperCenter; // 顶部居中。
            victoryBoxStyle.normal.textColor = Color.white; // 白色文本。

            buttonStyle = new GUIStyle(GUI.skin.button); // 创建重玩按钮样式。
            buttonStyle.fontSize = 18; // 设置按钮字号。
            buttonStyle.fontStyle = FontStyle.Bold; // 加粗字体。
            buttonStyle.normal.textColor = Color.white; // 白色字体。
        }

        private void DrawTopHUD() // 绘制屏幕顶部的常驻信息面板。
        {
            float screenWidth = Screen.width; // 获取当前屏幕宽度。
            Rect panelRect = new Rect(screenWidth * 0.5f - 300f, 15f, 600f, 95f); // 计算居中顶部面板区域。
            GUI.Box(panelRect, GUIContent.none); // 绘制半透明底板。

            Rect titleRect = new Rect(panelRect.x, panelRect.y + 8f, panelRect.width, 30f); // 标题区域。
            GUI.Label(titleRect, GetLevelTitle(), titleStyle); // 绘制主标题，标题内容跟随当前关卡变化。

            string statusText = GetCurrentStatusText(); // 提取当前游戏动态提示文案。
            Rect tipRect = new Rect(panelRect.x, panelRect.y + 45f, panelRect.width, 38f); // 状态文案区域。
            GUI.Label(tipRect, statusText, tipStyle); // 绘制状态文案。
        }

        private string GetCurrentStatusText() // 根据检测器状态组装友好的人性化提示。
        {
            if (pathChecker == null) // 防空校验。
            {
                return "点击旋转水管格子，把起点和家园接通。"; // 默认引导。
            }

            if (pathChecker.HasCompleted) // 已经通关。
            {
                return "🎉 太棒了！OC 已经成功回到温馨的小家！"; // 胜利文案。
            }

            if (pathChecker.IsWalking) // 角色移动中。
            {
                return "🚶‍♂️ 水流已通！OC 正在开心地踩着水管回家..."; // 行走文案。
            }

            if (pathChecker.IsRouteConnected) // 当前已经连通，正在保持充能。
            {
                return $"⚡ 道路已连通！保持通畅中... ({pathChecker.ConnectedTime:F1}s / {pathChecker.SuccessHoldSeconds:F1}s)"; // 充能文案。
            }

            return "💡 提示：顺着入口的方向逐格旋转，把水路一格一格接到家园！"; // 常规探索指引。
        }

        private string GetLevelTitle() // 组装顶部标题，关卡序号和名字都来自当前关卡数据。
        {
            if (boardGenerator == null || boardGenerator.CurrentLevel == null) // 关卡数据还没准备好时。
            {
                return "🌊 接通水管，送 OC 回家"; // 退回到通用标题。
            }

            int levelNumber = boardGenerator.CurrentLevelIndex + 1; // 序号从 1 开始显示，更符合玩家习惯。
            return $"🌊 第 {levelNumber} 关 · {boardGenerator.CurrentLevel.DisplayName}"; // 组合成「第 N 关 · 关卡名」。
        }

        private void DrawVictoryDialog() // 绘制居中的胜利结算弹窗。
        {
            float boxWidth = 380f; // 弹窗宽度。
            float boxHeight = 200f; // 弹窗高度。
            float centerX = (Screen.width - boxWidth) * 0.5f; // 计算水平居中坐标。
            float centerY = (Screen.height - boxHeight) * 0.5f; // 计算垂直居中坐标。
            Rect dialogRect = new Rect(centerX, centerY, boxWidth, boxHeight); // 组合弹窗矩形区域。

            GUI.Box(dialogRect, "🎉 关卡胜利！", victoryBoxStyle); // 绘制弹窗外框及标题。

            Rect contentRect = new Rect(centerX + 20f, centerY + 55f, boxWidth - 40f, 50f); // 内容文本区域。
            GUI.Label(contentRect, "道路已经完整贯通！\nOC 平安到家，顺利完成了本次冒险！", tipStyle); // 绘制恭贺文案。

            bool hasNextLevel = boardGenerator != null && boardGenerator.HasNextLevel; // 判断后面还有没有关卡。
            float buttonWidth = 170f; // 每个按钮的宽度。
            float buttonHeight = 48f; // 每个按钮的高度。
            float buttonGap = 16f; // 两个按钮之间的间距。
            float totalWidth = hasNextLevel ? buttonWidth * 2f + buttonGap : buttonWidth; // 根据按钮个数计算总宽度，让它们整体居中。
            float buttonX = centerX + (boxWidth - totalWidth) * 0.5f; // 计算第一个按钮的横向起点。
            float buttonY = centerY + 125f; // 计算按钮的纵向位置。

            if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, buttonHeight), "🔄 再玩一次", buttonStyle)) // 绘制重玩按钮并在点击时响应。
            {
                if (pathChecker != null) // 检查检测器。
                {
                    pathChecker.RestartLevel(); // 执行重置并重新挑战本关。
                }
            }

            if (hasNextLevel) // 只有确实存在下一关时才显示这个按钮。
            {
                Rect nextButtonRect = new Rect(buttonX + buttonWidth + buttonGap, buttonY, buttonWidth, buttonHeight); // 计算下一个按钮的位置。

                if (GUI.Button(nextButtonRect, "➡️ 下一关", buttonStyle)) // 绘制下一关按钮并在点击时响应。
                {
                    if (pathChecker != null) // 检查检测器。
                    {
                        pathChecker.LoadLevel(boardGenerator.CurrentLevelIndex + 1); // 切到下一关并重置通关状态。
                    }
                }
            }
        }
    }
}
