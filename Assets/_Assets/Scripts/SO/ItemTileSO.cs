using UnityEngine;

// 아이템 타일 컨텐츠. 한 칸에 아이템 1개를 시작 배치.

[CreateAssetMenu(fileName = "ItemTile", menuName = "Tile/Item")]
public class ItemTileSO : TileSO
{
    public ItemType itemType = ItemType.food;
    public int weightBonus = 0;
    public float weightBonusMultiplier = 1;

    public override Tile CreateTile() =>
        new Tile(new Item(itemType, weightBonus, weightBonusMultiplier));
}
