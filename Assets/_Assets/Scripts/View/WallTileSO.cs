using UnityEngine;

// 벽 타일 컨텐츠. 진영/스택 없는 고정 장애물.

[CreateAssetMenu(fileName = "WallTile", menuName = "Tile/Wall")]
public class WallTileSO : TileSO
{
    public override Tile CreateTile() => Tile.Wall();
}
