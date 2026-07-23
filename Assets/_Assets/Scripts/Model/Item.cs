// 브레멘타격대 - 아이템 한 개.
// 스택의 최소 단위. 순수 데이터 클래스(Unity 비의존, Animal과 대칭).

public class Item
{
    public ItemType type;
    public bool isFood = true;
    public string name;
    // 음식종류
    public int weightBonus;
    // 악기종류
    public float weightBonusMultiplier;

    public Item(ItemType t, int w = 1, float m = 1)
    {
        type = t;
        weightBonus = w;
        weightBonusMultiplier = m;
    }
}
