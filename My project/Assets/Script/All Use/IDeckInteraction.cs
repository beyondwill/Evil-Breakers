public interface IDeckCardInteraction
{
    void LeftClick(CardInteraction card);

    void RightClick(CardAndLevel card);

    void BeginDrag(CardAndLevel card);

    void Drag(CardAndLevel card);

    void EndDrag(CardAndLevel card);
}