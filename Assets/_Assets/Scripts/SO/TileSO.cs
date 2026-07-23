using UnityEngine;

// 브레멘타격대 - 타일 컨텐츠 SO의 공통 계약(추상 베이스).
// 셀 하나의 "시작 내용"을 모델 Tile로 만든다.
// 서브클래스: AnimalTileSO / ItemTileSO / WallTileSO.
// TileView의 content 필드(베이스 타입)에 어떤 서브클래스 에셋이든 드래그 가능.

public abstract class TileSO : ScriptableObject
{
    public abstract Tile CreateTile();
}
    