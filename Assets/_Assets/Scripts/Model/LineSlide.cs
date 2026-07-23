using System.Collections.Generic;

// 브레멘타격대 - 한 줄 슬라이드의 모든 산출(라인 인덱스 기준).
// SlideMerge가 반환하고, Move가 셀 좌표로 변환해 MoveResult에 적재한다.
// 새 산출이 생기면 매개변수 대신 여기 필드만 추가하면 된다.

public class LineSlide
{
    public Tile[] tiles;       // 압축된 줄(기존 res)
    public bool changed;
    // 이동/병합 (from→to). 전투는 제자리 판정이라 to = 1단계 블록 위치.
    public readonly List<(int from, int to)> moves = new List<(int from, int to)>();
    public readonly List<(Tile tile, int at)> removed = new List<(Tile tile, int at)>(); // 퇴장
    public readonly List<CombatLine> combats = new List<CombatLine>();                  // 전투
}

// 전투 한 건. at = 충돌이 일어난 칸(라인 인덱스).
// allyItems/enemyItems = 판정 직전 보유 아이템 스냅샷(판정이 패자 아이템을 소모하므로 UI 표시용으로 보존).
public struct CombatLine
{
    public Tile ally;
    public Tile enemy;
    public int at;
    public bool allyWon;
    public List<Item> allyItems;
    public List<Item> enemyItems;
    public float allyPower;    // 판정 직전 전투력(아이템 포함). 판정 후 라이브 타일은 소모로 값이 달라진다.
    public float enemyPower;
    public int allyConfidence;  // 판정 직전 기세(아이템 미포함). UI가 라이브 타일 대신 이걸 표시한다.
    public int enemyConfidence;
    public List<Animal> allyAnimals;   // 판정 직전 동물 구성. 전투 "후" 같은 턴 병합으로
    public List<Animal> enemyAnimals;  // 라이브 스택이 불어날 수 있어 UI는 이 스냅샷을 쓴다.
}
