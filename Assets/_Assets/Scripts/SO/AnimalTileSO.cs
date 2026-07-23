using UnityEngine;

// 동물 타일 컨텐츠. 한 칸에 동물 1마리(+진영)를 시작 배치.

[CreateAssetMenu(fileName = "AnimalTile", menuName = "Tile/Animal")]
public class AnimalTileSO : TileSO
{
    public AnimalType animalType = AnimalType.Donkey;
    public int weight = 1;
    public FactionType faction = FactionType.Ally;

    public override Tile CreateTile() =>
        new Tile(new Animal(animalType, weight), faction);
}
