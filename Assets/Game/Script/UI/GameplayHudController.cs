using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GameplayHudController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject gameplayHud;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (gameManager != null)
            {
                gameManager.StateChanged -= HandleStateChanged;
                gameManager.StateChanged += HandleStateChanged;
                ApplyState(gameManager.State);
            }
        }

        private void Start()
        {
            if (gameManager != null)
            {
                ApplyState(gameManager.State);
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.StateChanged -= HandleStateChanged;
            }
        }

        private void ResolveReferences()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameplayHud == null)
            {
                Transform hud = transform.Find("GameplayHUD");
                gameplayHud = hud != null ? hud.gameObject : null;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            ApplyState(state);
        }

        private void ApplyState(GameState state)
        {
            if (gameplayHud != null)
            {
                gameplayHud.SetActive(state != GameState.Won && state != GameState.Lost);
            }
        }
    }
}
