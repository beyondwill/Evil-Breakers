public class DeckCardInteraction : IDeckCardInteraction
{
    private DeckManager deckManager;
    private bool isPlayer;


    public DeckCardInteraction(
        DeckManager deckManager,
        bool isPlayer)
    {
        this.deckManager = deckManager;
        this.isPlayer = isPlayer;
    }


    // =========================================================
    // 좌클릭
    // =========================================================

    public void LeftClick(CardInteraction card)
    {
        if (card == null)
            return;


        deckManager.MoveCard(
            card.DeckCard,
            isPlayer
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