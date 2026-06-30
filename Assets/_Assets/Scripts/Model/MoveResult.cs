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
public struct CombatEvent
{
    public Tile ally;
    public Tile enemy;
    public (int r, int c) at;
    public bool allyWon;
}
