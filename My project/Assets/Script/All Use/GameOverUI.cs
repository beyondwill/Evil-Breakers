using UnityEngine;
using DG.Tweening;

public class GameOverUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Animation")]
    [SerializeField] private float fadeDuration = 3f;

    private bool isGameOver;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
    }

    public void GameOverInit()
    {
        if (isGameOver)
            return;

        isGameOver = true;

        // 게임 오버 UI만 페이드
        canvasGroup.DOKill();

        canvasGroup
            .DOFade(1f, fadeDuration)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                // 시간 정지
                Time.timeScale = 0f;
            });
    }

    private void OnDestroy()
    {
        canvasGroup?.DOKill();
    }
}