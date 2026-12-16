using UnityEngine;

[CreateAssetMenu(fileName = "NewTheme", menuName = "Game/Theme", order = 0)]
public class NewSO : ScriptableObject
{
    [Header("Identification")]
    public string themeID; // Unique identifier for the theme

    [Header("Visuals")]
    public GameObject backgroundObject;
    public Sprite gradientSprite;
    public Sprite trackSprite;

    [Header("Materials")]
    public Material solidWallMaterial;
    public Material holeWallMaterial;
    public Material playerMaterial;

    [Header("Audio")]
    public AudioClip themeMusic;

    [Header("UI")]
    public Sprite[] buttonSpritesOn;
    public Sprite[] buttonSpritesOff;
    public Sprite popUpBackgroundSprite;

    [Header("Unlock State")]
    public bool isUnlocked;
}
