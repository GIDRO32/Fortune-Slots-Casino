using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Shopping : MonoBehaviour
{
    #region SingleTon:Shopping
    public static Shopping Instance;
    public AudioSource Sounds;
    public AudioClip Buy;
    public AudioClip CantBuy;
    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    const int FxOrder = 3; // above the shop canvas

    [System.Serializable]
    public class ShopItem
    {
        public Sprite Image;
        public int price;
        public bool isAvailable = false;
    }
    public List<ShopItem> ShopItemList;
    [SerializeField] GameObject ItemTemplate;
    [SerializeField] Transform ShopScrolling;
    [SerializeField] GameObject ShopPanel;
    [SerializeField] Text Balance;
    public GameObject NotEnough_MSG;
    public Sprite Blank;

    private readonly List<Transform> items = new List<Transform>();
    private RollingNumber shownCoins;
    private Text collectionLabel;
    private Coroutine messageRoutine;

    void Start()
    {
        NotEnough_MSG.SetActive(false);
        shownCoins = new RollingNumber(PlayerPrefs.GetInt("Total", 0));
        for (int i = 0; i < ShopItemList.Count; i++)
        {
            ShopItemList[i].isAvailable = GameEconomy.IsCardOwned(i);
            Transform item = Instantiate(ItemTemplate, ShopScrolling).transform;
            item.GetChild(1).GetComponent<Text>().text = ShopItemList[i].price.ToString();
            Button button = BuyButton(item);
            button.AddEventListener(i, OnBuyBtnClicked);
            button.gameObject.AddComponent<ButtonJuice>();
            items.Add(item);
            ShowItem(i);
        }

        // "Cards 12/53" under the shop panel, made from a copy of the balance label.
        collectionLabel = Instantiate(Balance, Balance.transform.parent);
        collectionLabel.name = "Collection";
        collectionLabel.alignment = TextAnchor.MiddleCenter;
        collectionLabel.fontSize = 44;
        collectionLabel.verticalOverflow = VerticalWrapMode.Overflow;
        collectionLabel.rectTransform.anchoredPosition = new Vector2(0f, -640f);
        ShowCollection();
    }

    static Button BuyButton(Transform item)
    {
        return item.GetChild(2).GetComponent<Button>();
    }

    void ShowItem(int index)
    {
        bool owned = ShopItemList[index].isAvailable;
        items[index].GetChild(0).GetComponent<Image>().sprite = owned ? ShopItemList[index].Image : Blank;
        Button button = BuyButton(items[index]);
        button.interactable = !owned;
        button.transform.GetChild(0).GetComponent<Text>().text = owned ? "Owned" : "Get";
    }

    void ShowCollection()
    {
        collectionLabel.text = "Cards " + GameEconomy.CardsOwned + "/" + ShopItemList.Count +
                               "\nCoin prizes x" + GameEconomy.CoinMultiplier.ToString("0.00", CultureInfo.InvariantCulture);
    }

    void OnBuyBtnClicked(int itemIndex)
    {
        ShopItem item = ShopItemList[itemIndex];
        if (item.isAvailable) return;
        if (!Product.Instance.HasEnoughCoins(item.price))
        {
            Sounds.PlayOneShot(CantBuy);
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageHang());
            return;
        }

        Product.Instance.UseCoins(item.price);
        item.isAvailable = true;
        PlayerPrefs.SetInt("ItemAvailable_" + itemIndex, 1); // Save purchase
        PlayerPrefs.Save();
        Sounds.PlayOneShot(Buy);

        // The card turns over in a shower of sparkles.
        Transform card = items[itemIndex].GetChild(0);
        BuyButton(items[itemIndex]).interactable = false;
        Juice.Flip(card, 0.4f, 0f, () => ShowItem(itemIndex));
        GameFX.Sparkles(card.position, 22, new Color(1f, 0.85f, 0.35f), FxOrder, 0.6f);
        GameFX.Ring(card.position, new Color(1f, 0.85f, 0.35f), FxOrder, 2f);
        ShowCollection();
        Juice.Punch(collectionLabel.transform, 0.1f);
        if (GameEconomy.CardsOwned == ShopItemList.Count)
        {
            GameFX.Confetti(new Vector3(-1.8f, -3f, 0f), 90, FxOrder);
            GameFX.Confetti(new Vector3(1.8f, -3f, 0f), 90, FxOrder);
        }
    }

    IEnumerator MessageHang()
    {
        NotEnough_MSG.SetActive(true);
        Juice.PopIn(NotEnough_MSG.transform, 0.25f);
        yield return new WaitForSeconds(2f);
        NotEnough_MSG.SetActive(false);
    }

    public void ResetPurchases()
    {
        for (int i = 0; i < ShopItemList.Count; i++)
        {
            ShopItemList[i].isAvailable = false;
            PlayerPrefs.SetInt("ItemAvailable_" + i, 0);
            if (i < items.Count) ShowItem(i); // the items exist only after the shop has been opened
        }
        if (collectionLabel != null) ShowCollection();
        PlayerPrefs.Save();
    }

    void Update()
    {
        Balance.text = shownCoins.Update(Product.Instance.Coins, Time.deltaTime).ToString();
    }

    public void OpenShop()
    {
        ShopPanel.SetActive(true);
    }

    public void CloseShop()
    {
        ShopPanel.SetActive(false);
    }
}
