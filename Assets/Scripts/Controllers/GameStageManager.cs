using UnityEngine;

public enum GameStage
{
    Battle,
    Build,
    GameOver
}

public class GameStageManager : MonoBehaviour
{
    public static GameStageManager Instance { get; private set; }

    public GameStage CurrentGameStage { get; private set; }
    private Transform _battleEffects;

    public Transform BattleEffects
    {
        get
        {
            if (_battleEffects == null)
            {
                _battleEffects = new GameObject("Battle Effects").transform;
                _battleEffects.SetParent(transform, true);
            }
            return _battleEffects;
        }
    }

    [SerializeField] BuildManager buildManager;
    [SerializeField] Transform gameOverUI;
    [SerializeField] EnemyController enemyController;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    private void Start()
    {
        // Initialize the game stage to Battle at the start of the game
        SetGameStage(GameStage.Battle);
    }

    private void UpdateObjectsForCurrentStage()
    {
        switch (CurrentGameStage)
        {
            case GameStage.Battle:
                buildManager.EnableBuildingMode(false);
                enemyController.StartBattleStage();
                break;
            case GameStage.Build:
                buildManager.EnableBuildingMode(true);
                enemyController.StopBattleStage();
                break;
            case GameStage.GameOver:
                if (gameOverUI != null)
                {
                    gameOverUI.gameObject.SetActive(true);
                }
                enemyController.StopBattleStage();
                buildManager.EnableBuildingMode(false);
                break;
        }
    }

    public void SetGameStage(GameStage newStage)
    {
        if (CurrentGameStage == GameStage.Battle && newStage != GameStage.Battle && enemyController && enemyController.Player)
        {
            enemyController.Player.ClearTemporaryBonuses();
        }

        if (newStage != GameStage.Battle && _battleEffects != null)
        {
            _battleEffects.gameObject.SetActive(false);
            Destroy(_battleEffects.gameObject);
            _battleEffects = null;
        }
        CurrentGameStage = newStage;
        UpdateObjectsForCurrentStage();
    }
}
