using UnityEngine;

// 벽 타일 컨텐츠. 진영/스택 없는 고정 장애물.
// durability 0 = 파괴 불가. 1 이상 = 파괴 가능(아군 동물 Weight와 비교).

[CreateAssetMenu(fileName = "WallTile", menuName = "Tile/Wall")]
public class WallTileSO : TileSO
{
    public int durability = 0;

    public override Tile CreateTile() => Tile.Wall(durability);
}
