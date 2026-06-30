using System.Collections.Generic;
using UnityEngine;
// 책임: 슬라이드/병합, 벽 처리, 충돌 감지, 스폰.
// 뷰 레이어가 new BoardModel()로 보유하며, Move() 후 grid를 읽어 렌더한다.

public class BoardModel
{
    public int row = 4;
    public int col = 4;
    public Tile[,] grid;
    static readonly System.Random rng = new System.Random();

    // 이동 후 자동 스폰 여부. 레벨 모드에선 꺼둔다(나중에 아이템 스폰으로 부활 예정).
    public bool autoSpawn = true;

    public BoardModel(Vector2 boardSize)
    {
        col = (int) boardSize.x;   // x = 열(가로 칸 수)
        row = (int) boardSize.y;   // y = 행(세로 칸 수)
        grid = new Tile[row, col];
    }

    // 한 번의 입력 처리. 전이 기록(MoveResult)을 반환한다.
    public MoveResult Move(Direction dir)
    {
        var result = new MoveResult();
        ResetCollisions();

        foreach (var coords in Lines(dir))
        {
            int len = coords.Length;           // 줄 길이는 방향이 정함(가로=col, 세로=row)
            var line = new Tile[len];
            for (int i = 0; i < len; i++)
                line[i] = grid[coords[i].r, coords[i].c];

            var ls = SlideMerge(line);         // 한 줄의 모든 산출
            if (ls.changed) result.changed = true;

            for (int i = 0; i < len; i++)
                grid[coords[i].r, coords[i].c] = ls.tiles[i];

            // 라인 인덱스 → 셀 좌표로 변환해 MoveResult에 적재
            foreach (var (from, to) in ls.moves)
            {
                var tile = line[from];
                result.moves.Add(new TileMove
                {
                    tile = tile,
                    from = coords[from],
                    to = coords[to],
                    merged = !ReferenceEquals(ls.tiles[to], tile)  // 도착지 생존자가 내가 아니면 흡수/제거됨
                });
            }
            foreach (var (tile, at) in ls.removed)
                result.removed.Add(new TileRemoved { tile = tile, at = coords[at] });
            foreach (var cb in ls.combats)
                result.combats.Add(new CombatEvent
                {
                    ally = cb.ally, enemy = cb.enemy,
                    at = coords[cb.at], allyWon = cb.allyWon
                });
        }

        if (result.changed && autoSpawn)
            result.spawned = Spawn();

        return result;
    }

    // 매 턴 시작 시 충돌 플래그 초기화. 안 하면 누적된다.
    void ResetCollisions()
    {
        for (int r = 0; r < row; r++)
            for (int c = 0; c < col; c++)
                if (grid[r, c] != null) grid[r, c].isCollision = false;
    }

    // 한 줄을 벽(인덱스 0) 쪽으로 압축. 모든 산출(이동/제거/전투)을 LineSlide로 반환.
    // line[i] 경우의 수: 1)벽 2)아이템 흡수 3)같은 진영 4)다른 진영(전투)
    public LineSlide SlideMerge(Tile[] line)
    {
        int len = line.Length;     // 보드 차원이 아니라 입력 줄 길이를 기준
        var ls = new LineSlide { tiles = new Tile[len] };
        var res = ls.tiles;
        int pos = 0; // 다음 적재 위치

        for (int i = 0; i < len; i++)
        {
            var cur = line[i];

            // 원본이 null이면 스킵
            if (cur == null) continue;

            // 1) 벽: 제자리 고정, 다음 적재는 벽 바로 오른쪽부터 (아이템도 벽엔 막힘)
            if (cur.isWall)
            {
                res[i] = cur;
                ls.moves.Add((i, i));
                pos = i + 1;
                continue;
            }

            // 2) 빈 칸: 안착
            if (res[pos] == null)
            {
                res[pos] = cur;
                ls.moves.Add((i, pos));
                continue;
            }

            var dst = res[pos];

            // 3) 아이템 흡수: 한쪽이라도 아이템 전용이면 진영 무관 흡수. pos는 유지.
            if (cur.IsItemOnly || dst.IsItemOnly)
            {
                if (dst.IsItemOnly && cur.HasAnimal)
                {
                    // 동물이 대표 타일로 살아남고 기존 아이템을 흡수
                    cur.itemStack.AddRange(dst.itemStack);
                    res[pos] = cur;
                }
                else
                {
                    // dst(동물 또는 아이템)가 살아남고 cur의 스택을 흡수(무게순 정렬)
                    dst.Absorb(cur);
                }
                ls.moves.Add((i, pos));
                continue;
            }

            // 4) 둘 다 동물. 같은 진영 → 합체, 다른 진영 → 전투
            if (dst.factionType == cur.factionType)
            {
                dst.Absorb(cur);   // 합체 + 무게 내림차순 정렬
                ls.moves.Add((i, pos));
            }
            else
            {
                // 다른 진영: 전투 판정
                Tile ally  = dst.factionType == FactionType.Ally ? dst : cur;
                Tile enemy = dst.factionType == FactionType.Ally ? cur : dst;
                var outcome = CombatResolver.Resolve(ally, enemy);

                ls.combats.Add(new CombatLine
                {
                    ally = ally, enemy = enemy, at = pos,
                    allyWon = ReferenceEquals(outcome.winner, ally)
                });

                if (outcome.loserRemoved)
                {
                    // 패자 제거, 승자가 충돌 칸(pos) 차지
                    if (ReferenceEquals(outcome.winner, cur))
                    {
                        ls.removed.Add((dst, pos));   // 제자리 dst 패배·퇴장
                        res[pos] = cur;               // 들어온 cur가 칸 차지
                    }
                    else
                    {
                        ls.removed.Add((cur, pos));   // 들어온 cur 패배·퇴장
                    }
                    ls.moves.Add((i, pos));           // cur는 충돌 지점까지 이동
                    // pos 유지: 다음 타일은 새 점유자와 다시 판정
                }
                else
                {
                    // 스택전 막힘: 둘 다 생존, 다음 칸으로 분리
                    dst.isCollision = true;
                    res[++pos] = cur;
                    res[pos].isCollision = true;
                    ls.moves.Add((i, pos));
                }
            }
        }

        // 위치 변화 감지 (전투 충돌은 isCollision으로 별도 추적)
        ls.changed = false;
        for (int i = 0; i < len; i++)
            if (!ReferenceEquals(line[i], res[i])) { ls.changed = true; break; }

        return ls;
    }

    // 방향 → 벽(인덱스 0) 쪽으로 가는 셀 좌표. (추출·되쓰기 일원화)
    // 가로 이동: row개 줄, 각 줄 길이 col. 세로 이동: col개 줄, 각 줄 길이 row.
    List<(int r, int c)[]> Lines(Direction dir)
    {
        var lines = new List<(int r, int c)[]>();
        bool horizontal = dir == Direction.Left || dir == Direction.Right;
        int lineCount = horizontal ? row : col;   // 줄 개수
        int lineLen   = horizontal ? col : row;   // 줄 길이

        for (int k = 0; k < lineCount; k++)
        {
            var coords = new (int r, int c)[lineLen];
            for (int i = 0; i < lineLen; i++)
                coords[i] = dir switch
                {
                    Direction.Left  => (k, i),
                    Direction.Right => (k, col - 1 - i),
                    Direction.Up    => (i, k),
                    Direction.Down  => (row - 1 - i, k),
                    _               => (k, i)
                };
            lines.Add(coords);
        }
        return lines;
    }

    // 빈 칸 하나에 스폰. 스폰된 타일을 반환(없으면 null). 상세 생성은 추후.
    public Tile Spawn()
    {
        var empty = new List<(int, int)>();
        for (int r = 0; r < row; r++)
            for (int c = 0; c < col; c++)
                if (grid[r, c] == null) empty.Add((r, c));

        if (empty.Count == 0) return null;

        var (r0, c0) = empty[rng.Next(empty.Count)];

        // TODO: grid[r0, c0]에 스폰 타일(아이템/동물) 생성·배치 후 반환.
        return null;
    }

    public void SpawnInitial(int n)
    {
        for (int i = 0; i < n; i++) Spawn();
    }
}
