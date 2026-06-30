using System.Collections.Generic;

// 브레멘타격대 - 한 줄 슬라이드의 모든 산출(라인 인덱스 기준).
// SlideMerge가 반환하고, Move가 셀 좌표로 변환해 MoveResult에 적재한다.
// 새 산출이 생기면 매개변수 대신 여기 필드만 추가하면 된다.

public class LineSlide
{
    public Tile[] tiles;       // 압축된 줄(기존 res)
    public bool changed;
    public readonly List<(int from, int to)> moves = new List<(int from, int to)>();   // 이동/병합
    public readonly List<(Tile tile, int at)> removed = new List<(Tile tile, int at)>(); // 퇴장
    public readonly List<CombatLine> combats = new List<CombatLine>();                  // 전투
}

// 전투 한 건. at = 충돌이 일어난 칸(라인 인덱스).
public struct CombatLine
{
    public Tile ally;
    public Tile enemy;
    public int at;
    public bool allyWon;
}
