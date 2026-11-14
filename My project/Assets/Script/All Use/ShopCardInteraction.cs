public class ShopCardInteraction : IDeckCardInteraction
{
    private ShopManager shopManager;
    private bool isShop;


    public ShopCardInteraction(
        ShopManager shopManager,
        bool isShop)
    {
        this.shopManager = shopManager;
        this.isShop = isShop;
    }


    // =========================================================
    // 좌클릭
    // =========================================================

    public void LeftClick(CardInteraction card)
    {
        if (card == null)
            return;


        shopManager.CardClick(
            card.DeckCard,
            isShop
        );
    }


    // =========================================================
    // 우클릭
    // =========================================================

    public void RightClick(CardAndLevel card)
    {

    }


    // =========================================================
    // 드래그
    // =========================================================

    public void BeginDrag(CardAndLevel card)
    {

    }


    public void Drag(CardAndLevel card)
    {

    }


    public void EndDrag(CardAndLevel card)
    {

    }
}