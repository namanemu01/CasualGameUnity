using System;
using UnityEngine;

namespace CasualGame
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        LevelComplete,
        GameOver
    }

    public sealed class GameStateController : MonoBehaviour
    {
        [SerializeField] private GameState initialState = GameState.MainMenu;

        public GameState CurrentState { get; private set; }

        public event Action<GameState, GameState> StateChanged;

        private void Awake()
        {
            CurrentState = initialState;
        }

        public void SetState(GameState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            GameState previousState = CurrentState;
            CurrentState = nextState;
            StateChanged?.Invoke(previousState, nextState);
        }
    }
}
