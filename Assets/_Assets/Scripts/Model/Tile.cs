using System.Collections.Generic;

// 브레멘타격대 - 보드 한 칸의 점유물.
// 동물 스택(밑→위) + 진영/벽/충돌 상태를 들고 있다.
// 불변식: 한 스택은 단일 진영. (아군 스택에 적이 섞이지 않는다)
//         이 전제가 Weight를 전부 합산하는 것을 정당화한다.

public class Tile
{
    public List<Animal> animalStack = new List<Animal>(); // 밑→위 순서
    public List<Item> itemStack = new List<Item>();

    public FactionType factionType;
    public bool isWall;
    public bool isCollision;   // 이번 턴에 충돌(막힘)이 일어났는지

    // 스택 총 무게 = 전투 데미지 기준. 저장하지 않고 stack에서 파생.
    public int Weight
    {
        get
        {
            int s = 0;
            foreach (var a in animalStack) s += a.weight;
            return s;
        }
    }

    public int Count => animalStack.Count;

    // 타일 종류 판별 (병합 분기용)
    public bool HasAnimal => animalStack.Count > 0;
    public bool IsItemOnly => !isWall && animalStack.Count == 0 && itemStack.Count > 0;

    // 단일 동물(스택 없음). 1v1 전투 판정용.
    public bool IsSingle => !isWall && animalStack.Count == 1 && itemStack.Count == 0;

    // 전투 계수: 동물 무게 + 아이템 효과. 상세 공식은 추후.
    public int CombatPower => Weight;   // TODO: weightBonusMultiplier 등 계수 반영

    // other의 스택을 흡수: 합치고 무게 내림차순 정렬(무거운 동물이 아래=index 0).
    public void Absorb(Tile other)
    {
        animalStack.AddRange(other.animalStack);
        itemStack.AddRange(other.itemStack);
        SortAnimals();
    }

    // 무게 내림차순 정렬. index 0 = 가장 무거움(맨 아래), 마지막 = 가장 가벼움(맨 위).
    public void SortAnimals()
    {
        animalStack.Sort((a, b) => b.weight.CompareTo(a.weight));
    }

    // 맨 위(마지막 인덱스) 동물 제거. 제거한 동물 반환(없으면 null). 전투 등에서 사용.
    public Animal PopTop()
    {
        if (animalStack.Count == 0) return null;
        int top = animalStack.Count - 1;
        var a = animalStack[top];
        animalStack.RemoveAt(top);
        return a;
    }

    // 동물 타일 (기본 아군)
    public Tile(Animal a, FactionType faction = FactionType.Ally)
    {
        animalStack.Add(a);
        factionType = faction;
    }

    // 아이템 타일 (기본 아군)
    public Tile(Item a)
    {
        itemStack.Add(a);
    }

    // 빈 생성자 (벽 팩토리 내부용)
    public Tile() { }

    // 벽 전용 팩토리. 진영/스택 없음.
    public static Tile Wall()
    {
        return new Tile { isWall = true };
    }
}
