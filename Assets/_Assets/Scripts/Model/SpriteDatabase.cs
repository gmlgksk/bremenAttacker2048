using UnityEngine;
[CreateAssetMenu(fileName ="Sprite Database", menuName = "database")]
public class SpriteDatabase : ScriptableObject
{
    [Header("InGame Sprites")]
    public Sprite rockSprite;
    public Sprite dongkySprite;
    public Sprite dogSprite;
    public Sprite catSprite;
    public Sprite roosterSprite;

    public Sprite thiefSprite;
    public Sprite bearSprite;
    public Sprite wolfSprite;

    [Header("CombatUI")]
    public Sprite thiefUISprite;
    public Sprite bearUISprite;
    public Sprite wolfUISprite;

    [Header("Portrait Sprites")]
    public Sprite dongkyPortrait;
    public Sprite dogPortrait;
    public Sprite catPortrait;
    public Sprite roosterPortrait;


    [Header("Items")]
    public Sprite cuachangSprite;
    public Sprite instrumentSprite;

    [Header("Result")]
    public Sprite winSprite;
    public Sprite loseSprite;

}
