using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public enum ShopItemType
{
    Weapon,
    ShipBlock,
    Upgrade
}

[System.Serializable]
public class ShopItemOption
{
    public int? CatalogId;
    public ShopItemType ItemType;
    public string DisplayName;
    public float Cost;
    public bool IsPurchasable;
    public Weapon WeaponPrefab;
    public int WeaponLevel;
    public string DisabledReason;
}

public class ShopController : MonoBehaviour
{
    [SerializeField] private UIDocument shopUI;
    private Label _pointsLabel;
    private Button _optionA;
    private Button _optionB;
    private Button _optionC;
    private Button[] _shopButtons = System.Array.Empty<Button>();
    private VisualElement _boundRoot;
    private VisualElement _shopPanel;
    private VisualElement _closeConfirmation;
    private Button _closeButton;
    private Button _keepShoppingButton;
    private Button _confirmCloseButton;
    private bool _confirmingClose;
    private int _shopOpenedFrame;

    [SerializeField] private BuildManager buildManager;
    [SerializeField] private Player player;

    private ShopItemOption[] shopItemOptions;

    [SerializeField] private ShopCatalog shopCatalog;
    private ShopOfferGenerator _shopOfferGenerator;
    private ShopCatalogSnapshot _snapshot;

    private int _gameLevel = 0;

    void Awake()
    {
        if (shopUI == null)
        {
            Debug.LogError("Shop UI Document is not assigned.");
            return;
        }
        if (buildManager == null)
        {
            Debug.LogError("BuildManager is not assigned.");
            return;
        }

    }

    void Update()
    {
        if (shopUI == null)
        {
            return;
        }

        if (!shopUI.gameObject.activeInHierarchy)
        {
            UnbindButtons();
            return;
        }

        BindButtons();
        // A placement cancel can reopen the shop on the same B press.
        if (Time.frameCount != _shopOpenedFrame && Gamepad.current?.buttonEast.wasPressedThisFrame == true)
        {
            if (_confirmingClose)
                KeepShopping();
            else
                RequestClose();
        }

        UpdateShopButtonAffordability();
        UpdateShopButtonInfo();
        EnsureShopFocus();
    }

    void OnEnable()
    {
        BindButtons();
    }

    void OnDisable()
    {
        UnbindButtons();
    }

    private void BindButtons()
    {
        if (shopUI == null || !shopUI.gameObject.activeInHierarchy)
        {
            return;
        }

        VisualElement root = shopUI.rootVisualElement;
        if (root == null || root == _boundRoot)
        {
            return;
        }

        UnbindButtons();

        _pointsLabel = root.Q<Label>("ShopPoints");
        _optionA = root.Q<Button>("ShopOptionA");
        _optionB = root.Q<Button>("ShopOptionB");
        _optionC = root.Q<Button>("ShopOptionC");
        _shopButtons = new Button[] { _optionA, _optionB, _optionC };
        _shopPanel = root.Q("ShopPanel");
        _closeConfirmation = root.Q("ShopCloseConfirmation");
        _closeButton = root.Q<Button>("ShopClose");
        _keepShoppingButton = root.Q<Button>("ShopKeepShopping");
        _confirmCloseButton = root.Q<Button>("ShopConfirmClose");

        if (_optionA == null || _optionB == null || _optionC == null || _shopPanel == null ||
            _closeConfirmation == null || _closeButton == null || _keepShoppingButton == null ||
            _confirmCloseButton == null)
        {
            Debug.LogWarning("ShopController could not find one or more shop controls.");
            return;
        }

        _optionA.clicked += OnOptionAClicked;
        _optionB.clicked += OnOptionBClicked;
        _optionC.clicked += OnOptionCClicked;
        _closeButton.clicked += RequestClose;
        _keepShoppingButton.clicked += KeepShopping;
        _confirmCloseButton.clicked += ConfirmClose;
        _shopOpenedFrame = Time.frameCount;
        _boundRoot = root;
        UpdateShopButtonAffordability();
        UpdateShopButtonInfo();
        UpdatePointsDisplay();
        Debug.Log("ShopController bound shop option click events.");
    }

    private void UnbindButtons()
    {
        if (_optionA != null) _optionA.clicked -= OnOptionAClicked;
        if (_optionB != null) _optionB.clicked -= OnOptionBClicked;
        if (_optionC != null) _optionC.clicked -= OnOptionCClicked;
        if (_closeButton != null) _closeButton.clicked -= RequestClose;
        if (_keepShoppingButton != null) _keepShoppingButton.clicked -= KeepShopping;
        if (_confirmCloseButton != null) _confirmCloseButton.clicked -= ConfirmClose;
        if (_confirmingClose)
        {
            _closeConfirmation.style.display = DisplayStyle.None;
            _shopPanel.SetEnabled(true);
            _confirmingClose = false;
        }

        _shopPanel = null;
        _closeConfirmation = null;
        _closeButton = null;
        _keepShoppingButton = null;
        _confirmCloseButton = null;
        _pointsLabel = null;
        _optionA = null;
        _optionB = null;
        _optionC = null;
        _shopButtons = System.Array.Empty<Button>();
        _boundRoot = null;
    }

    private void RequestClose()
    {
        if (_boundRoot == null || _confirmingClose ||
            GameStageManager.Instance?.CurrentGameStage != GameStage.Build)
            return;

        _confirmingClose = true;
        _shopPanel.SetEnabled(false);
        _closeConfirmation.style.display = DisplayStyle.Flex;
        _keepShoppingButton.Focus();
    }

    private void KeepShopping()
    {
        _confirmingClose = false;
        _closeConfirmation.style.display = DisplayStyle.None;
        _shopPanel.SetEnabled(true);
        _closeButton.Focus();
    }

    private void ConfirmClose()
    {
        var stageManager = GameStageManager.Instance;
        if (_confirmingClose && stageManager != null && stageManager.CurrentGameStage == GameStage.Build)
            stageManager.SetGameStage(GameStage.Battle);
    }

    void OnOptionAClicked()
    {
        OnShopButtonClicked(0);
    }

    void OnOptionBClicked()
    {
        OnShopButtonClicked(1);
    }

    void OnOptionCClicked()
    {
        OnShopButtonClicked(2);
    }

    void OnShopButtonClicked(int buttonIndex)
    {
        if (_confirmingClose || shopItemOptions == null || buttonIndex < 0 || buttonIndex >= shopItemOptions.Length ||
            player == null || !shopItemOptions[buttonIndex].IsPurchasable) return;
        float shopOptionCost = shopItemOptions[buttonIndex].Cost;
        if (!player.CanAfford(shopOptionCost))
        {
            Debug.Log("Not enough points to purchase the item.");
            return;
        }
        buildManager.PurchaseShopItem(shopItemOptions[buttonIndex]);
        UpdateShopButtonAffordability();
        UpdateShopButtonInfo();
        UpdatePointsDisplay();
    }

    public void MakeShopUIVisible(bool visible)
    {
        if (shopUI != null)
        {
            shopUI.gameObject.SetActive(visible);
        }
        if (!visible)
        {
            UnbindButtons();
            return;
        }

        BindButtons();
        UpdateShopButtonAffordability();
        UpdateShopButtonInfo();
        UpdatePointsDisplay();
        EnsureShopFocus();
    }

    private void EnsureShopFocus()
    {
        var focusController = _boundRoot?.focusController;
        if (focusController == null)
            return;

        var focusedElement = focusController.focusedElement;
        if (_confirmingClose)
        {
            if (focusedElement != _keepShoppingButton && focusedElement != _confirmCloseButton)
                _keepShoppingButton.Focus();
            return;
        }

        if (focusedElement == _closeButton)
            return;

        Button firstAvailable = null;
        foreach (Button button in _shopButtons)
        {
            if (!button.enabledInHierarchy)
                continue;

            if (focusController.focusedElement == button)
                return;

            firstAvailable ??= button;
        }

        (firstAvailable ?? _closeButton).Focus();
    }

    private void UpdateShopButtonAffordability()
    {
        if (player == null || shopItemOptions == null || _shopButtons == null)
        {
            return;
        }

        for (int i = 0; i < shopItemOptions.Length; i++)
        {
            float itemCost = shopItemOptions[i].Cost;
            bool canAfford = player.CanAfford(itemCost);
            if (i < _shopButtons.Length && _shopButtons[i] != null)
            {
                _shopButtons[i].SetEnabled(shopItemOptions[i].IsPurchasable && canAfford);
            }
        }
    }

    private void UpdateShopButtonInfo()
    {
        if (shopItemOptions == null || _shopButtons == null)
        {
            return;
        }

        for (int i = 0; i < shopItemOptions.Length; i++)
        {
            if (i < _shopButtons.Length && _shopButtons[i] != null)
            {
                var offer = shopItemOptions[i];
                var label = _shopButtons[i].Q<Label>();
                if (label == null)
                    continue;

                if (offer.ItemType == ShopItemType.Weapon && !offer.IsPurchasable && !offer.CatalogId.HasValue)
                {
                    label.text = offer.DisabledReason;
                    continue;
                }

                string level = offer.ItemType == ShopItemType.Weapon ? $" Lv {offer.WeaponLevel}" : "";
                string reason = offer.IsPurchasable ? "" : $" - {offer.DisabledReason}";
                label.text = $"{offer.DisplayName}{level} - {offer.Cost} pts{reason}";
            }
        }
    }

    private void UpdatePointsDisplay()
    {
        if (_pointsLabel == null)
        {
            return;
        }

        float points = player != null && player.PlayerStatsData != null
            ? player.PlayerStatsData.CurrentPoints
            : 0;
        _pointsLabel.text = $"Points: {points}";
    }

    private void GenerateShopOffers()
    {
        if (_shopOfferGenerator == null)
        {
            if (shopCatalog == null) Debug.LogWarning("ShopCatalog is not assigned; using fallback configuration.", this);
            _snapshot = shopCatalog != null ? shopCatalog.CreateSnapshot() : ShopCatalogSnapshot.CreateFallback();
            _shopOfferGenerator = new ShopOfferGenerator(_snapshot);
        }
        int freeMountPoints = buildManager.GetFreeWeaponMountCount();
        shopItemOptions = _shopOfferGenerator.GenerateOffers(_gameLevel, _snapshot.Seed, freeMountPoints);
    }

    public void OnBuildStageEntered(int gameLevel)
    {
        _gameLevel = gameLevel;
        GenerateShopOffers();
        UpdateShopButtonAffordability();
        UpdateShopButtonInfo();
        UpdatePointsDisplay();
    }
}
