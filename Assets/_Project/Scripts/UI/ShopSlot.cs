using Honeywick;
using TMPro;
using UnityEngine;

public class ShopSlot : MonoBehaviour
{
    public GameObject currentItem;
    [Min(0)] public int itemPrice;
    public TMP_Text priceText;
    public bool isShopSlot = true;
    public InventoryController inventory;
    void Awake()
    {
        if (priceText == null) priceText = transform.Find("priceText")?.GetComponent<TMP_Text>();
        if (inventory == null) inventory = FindAnyObjectByType<InventoryController>();
        updatePriceDisplay();
        var button = GetComponent<UnityEngine.UI.Button>();
        if (button != null) button.onClick.AddListener(Buy);
    }
    public void updatePriceDisplay()
    {
        itemPrice = MarketCounter.SugarPrice;
        if (priceText) priceText.text = OffersSugar ? itemPrice.ToString() : "";
    }
    bool OffersSugar => isShopSlot && currentItem && currentItem.TryGetComponent<Item>(out var item)
                        && item.itemID == MarketCounter.Sugar;
    public void Buy()
    {
        if (OffersSugar && inventory && !GameplayState.WorldInputBlocked) MarketCounter.BuySugar(inventory);
    }
}
