using System.Collections.Generic;

// 브레멘타격대 - 한 번의 Move가 만든 전이(transition) 기록.
// View가 이걸 보고 이동/병합/소멸/전투를 순서대로 연출한다.
// 상세 필드는 연출을 구현하며 채운다(지금은 골격).

public class MoveResult
{
    public bool changed;
    public List<TileMove> moves = new List<TileMove>();        // 이동/병합 (from→to)
    public List<TileRemoved> removed = new List<TileRemoved>();  // 소멸(퇴출)
    public List<CombatEvent> combats = new List<CombatEvent>();  // 전투 발생
    public Tile spawned;                                        // 이번 턴 스폰 타일(있으면)
}

// 한 타일의 이동. merged=true면 도착지에서 다른 타일에 합쳐짐(이동 후 소멸).
// to = 1단계 합체/압축으로 안착한 최종 셀. 전투는 제자리 판정이라 이후 이동이 없다.
public struct TileMove
{
    public Tile tile;
    public (int r, int c) from;
    public (int r, int c) to;
    public bool merged;
}

// 퇴출되어 사라지는 타일.
public struct TileRemoved
{
    public Tile tile;
    public (int r, int c) at;
}

// 적/아군 전투 발생 기록.
// allyItems/enemyItems = 판정 직전 보유 아이템 스냅샷(전투 UI 표시용).
public struct CombatEvent
{
    public Tile ally;
    public Tile enemy;
    public (int r, int c) at;
    public bool allyWon;
    public List<Item> allyItems;
    public List<Item> enemyItems;
    public float allyPower;    // 판정 직전 전투력(아이템 포함) — UI 검증/표시용
    public float enemyPower;
    public int allyConfidence;  // 판정 직전 기세(아이템 미포함). UI가 라이브 타일 대신 이걸 표시한다.
    public int enemyConfidence;
    public List<Animal> allyAnimals;   // 판정 직전 동물 구성. 전투 "후" 같은 턴 병합으로
    public List<Animal> enemyAnimals;  // 라이브 스택이 불어날 수 있어 UI는 이 스냅샷을 쓴다.
}
