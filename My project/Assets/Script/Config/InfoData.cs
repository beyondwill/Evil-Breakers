using System;
using UnityEngine;

// 정보 분류
[CreateAssetMenu(menuName = "Config/Info/InfoData")]
public class InfoData : ScriptableObject
{
    public CharacterBuffType type;
    public string buffName;
    public Sprite buffIcon;
    public bool isDebuff;
    [TextArea]
    public string buffDescription;
}