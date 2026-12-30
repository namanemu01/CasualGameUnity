using UnityEngine;

namespace CasualGame
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private GameStateController stateController;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] // 在第一个场景加载前就准备好存档，避免界面读取时出现空存档。
        private static void InitializeSaveSystem() // 提前预热本地存档。
        {
            GameSaveSystem.IsLevelCompleted(0); // 触发一次读取，把通关记录加载进缓存。
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            if (stateController == null)
            {
                stateController = GetComponent<GameStateController>();
            }

            // 原来的 StartMenuUI 是 IMGUI 临时界面，已经被 UGUI 的 ScreenController 接管，这里不再自动创建。
        }
    }
}
