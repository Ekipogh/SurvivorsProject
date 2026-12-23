using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public enum GameStage
{
    Battle,
    PostBattle,
    Build,
    GameOver,
    BattleSummary,
    Victory
}

public class GameStageManager : MonoBehaviour
{
    private const int BattlesToWin = 20;

    public static GameStageManager Instance { get; private set; }

    public GameStage CurrentGameStage { get; private set; }
    public bool CanCollectLoot => CurrentGameStage == GameStage.Battle || CurrentGameStage == GameStage.PostBattle;

    [SerializeField, Min(0f)] private float postBattleDuration = 5f;
    private double _postBattleEndsAt;
    private double _battleStartedAt;
    private bool _stageInitialized;
    private bool _retryInProgress;
    private bool _battleAddedToRun;
    private GameStats _runStats;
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
        _runStats = ScriptableObject.CreateInstance<GameStats>();
    }

    private void OnDestroy()
    {
        if (_runStats != null)
            Destroy(_runStats);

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
            SetGameStage(enemyController.GetCompletedBattleCount() >= BattlesToWin
                ? GameStage.Victory
                : GameStage.BattleSummary);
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
                _battleAddedToRun = false;
                _battleStartedAt = Time.timeAsDouble;
                enemyController.StartBattleStage();
                RefreshKillProgress();
                RefreshBattleNumber();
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
            case GameStage.BattleSummary:
            case GameStage.GameOver:
            case GameStage.Victory:
                bool runEnded = CurrentGameStage != GameStage.BattleSummary;
                enemyController.StopBattleStage();
                enemyController.ClearPickups();
                buildManager.EnableBuildingMode(false);
                Action action = runEnded ? RestartRun : ContinueToShop;
                GameStats battleStats = enemyController.BattleStats;
                if (!_battleAddedToRun)
                {
                    _runStats.AddBattle(battleStats);
                    _battleAddedToRun = true;
                }
                if (!buildManager.ShowBattleSummary(runEnded ? _runStats : battleStats, CurrentGameStage, action))
                {
                    if (CurrentGameStage == GameStage.GameOver && gameOverUI != null)
                        gameOverUI.gameObject.SetActive(true);
                    else if (!runEnded)
                        ContinueToShop();
                }
                break;
        }
    }

    private void RefreshBattleNumber()
    {
        buildManager.ShowBattleNumber(enemyController.BattleStats);
    }

    public void SetGameStage(GameStage newStage)
    {
        if (_stageInitialized && (CurrentGameStage == newStage || CurrentGameStage == GameStage.Victory))
            return;

        if (_stageInitialized && CurrentGameStage == GameStage.Battle)
            enemyController.BattleStats.BattleTime = (float)(Time.timeAsDouble - _battleStartedAt);

        if (CurrentGameStage == GameStage.PostBattle && newStage != GameStage.PostBattle)
            buildManager.ShowLootCountdown(0);

        if ((newStage is GameStage.BattleSummary or GameStage.GameOver or GameStage.Victory) && enemyController.Player)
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
        _stageInitialized = true;
        if (enemyController.Player)
        {
            enemyController.Player.SetControlEnabled(CanCollectLoot);
        }
        UpdateObjectsForCurrentStage();
    }

    public void StartNextBattle()
    {
        if (CurrentGameStage == GameStage.Build)
            SetGameStage(GameStage.Battle);
    }

    internal void RefreshKillProgress()
    {
        buildManager.ShowKillProgress(enemyController.BattleStats);
    }

    internal void RecordHealthChange(GameCharacter character, float change)
    {
        if (!_stageInitialized || !CanCollectLoot)
            return;

        GameStats stats = enemyController.BattleStats;
        if (character == enemyController.Player)
        {
            if (change > 0f)
                stats.HealingDone += change;
            else if (CurrentGameStage == GameStage.Battle)
                stats.DamageReceived -= change;
        }
        else if (CurrentGameStage == GameStage.Battle && change < 0f &&
                 character is Enemy enemy && enemy.EnemyController == enemyController)
        {
            stats.DamageDealt -= change;
        }
    }

    internal void RecordPoints(Player player, float points)
    {
        if (_stageInitialized && CanCollectLoot && player == enemyController.Player && points > 0f)
            enemyController.BattleStats.PointsEarned += points;
    }

    private void ContinueToShop()
    {
        if (CurrentGameStage == GameStage.BattleSummary)
            SetGameStage(GameStage.Build);
    }

    private void RestartRun()
    {
        if (CurrentGameStage is not (GameStage.GameOver or GameStage.Victory) || _retryInProgress)
            return;

        _retryInProgress = true;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
