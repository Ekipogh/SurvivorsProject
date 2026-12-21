using UnityEngine;

public enum GameStage
{
    Battle,
    PostBattle,
    Build,
    GameOver
}

public class GameStageManager : MonoBehaviour
{
    public static GameStageManager Instance { get; private set; }

    public GameStage CurrentGameStage { get; private set; }
    public bool CanCollectLoot => CurrentGameStage == GameStage.Battle || CurrentGameStage == GameStage.PostBattle;

    [SerializeField, Min(0f)] private float postBattleDuration = 5f;
    private double _postBattleEndsAt;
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

    private void Update()
    {
        if (CurrentGameStage != GameStage.PostBattle)
            return;

        double remaining = _postBattleEndsAt - Time.timeAsDouble;
        if (remaining <= 0 || !enemyController.HasPendingPickups)
        {
            SetGameStage(GameStage.Build);
            return;
        }

        buildManager.ShowLootCountdown(Mathf.CeilToInt((float)remaining));
    }

    private void UpdateObjectsForCurrentStage()
    {
        switch (CurrentGameStage)
        {
            case GameStage.Battle:
                buildManager.EnableBuildingMode(false);
                enemyController.StartBattleStage();
                break;
            case GameStage.PostBattle:
                enemyController.StopBattleStage();
                _postBattleEndsAt = Time.timeAsDouble + postBattleDuration;
                break;
            case GameStage.Build:
                enemyController.StopBattleStage();
                enemyController.ClearPickups();
                buildManager.EnableBuildingMode(true);
                break;
            case GameStage.GameOver:
                if (gameOverUI != null)
                {
                    gameOverUI.gameObject.SetActive(true);
                }
                enemyController.StopBattleStage();
                enemyController.ClearPickups();
                buildManager.EnableBuildingMode(false);
                break;
        }
    }

    public void SetGameStage(GameStage newStage)
    {
        if (CurrentGameStage == GameStage.PostBattle && newStage != GameStage.PostBattle)
            buildManager.ShowLootCountdown(0);

        if ((newStage == GameStage.Build || newStage == GameStage.GameOver) && enemyController.Player)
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
        if (enemyController.Player)
        {
            enemyController.Player.SetControlEnabled(CanCollectLoot);
        }
        UpdateObjectsForCurrentStage();
    }
}
