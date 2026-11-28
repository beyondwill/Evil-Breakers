using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI infoTitleText;
    [SerializeField] private Image infoIconImage;
    [SerializeField] private TextMeshProUGUI infoDescriptionText;

    public void ShowInfo(InfoData info)
    {
        if (info == null)
            return;

        infoTitleText.text = info.buffName;

        infoIconImage.sprite = info.buffIcon;
        infoIconImage.enabled = info.buffIcon != null;

        infoDescriptionText.text = info.buffDescription;

        gameObject.SetActive(true);

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            transform as RectTransform
        );
    }
}