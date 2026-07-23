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
                    at = coords[cb.at], allyWon = cb.allyWon,
                    allyItems = cb.allyItems, enemyItems = cb.enemyItems,
                    allyPower = cb.allyPower, enemyPower = cb.enemyPower,
                    allyConfidence = cb.allyConfidence, enemyConfidence = cb.enemyConfidence,
                    allyAnimals = cb.allyAnimals, enemyAnimals = cb.enemyAnimals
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
    //
    // 2단계 처리:
    //   1단계(압축): 벽 처리·아이템 흡수·같은 진영 합체만 수행하고, 진영이 다른 동물을
    //                만나면 전투를 미룬 채 경계에서 정지시킨다. → 뒤따르는 아군이 전투 전에
    //                합류하므로 "UI 스택 ≠ 판정 스택" 근본 버그가 사라지고, 합체를 전투보다 먼저 보여준다.
    //   2단계(전투): 벽으로 나뉜 각 구간에서 인접 경계 전투를 벽쪽부터 제자리 판정한다.
    //                패자는 그 자리에서 소멸, 승자는 이동하지 않는다(전투 후 이동 없음).
    //
    // 전투 후 이동이 없으므로 각 소스의 최종 위치 = 1단계 블록 위치.
    public LineSlide SlideMerge(Tile[] line)
    {
        int len = line.Length;     // 보드 차원이 아니라 입력 줄 길이를 기준
        var ls = new LineSlide { tiles = new Tile[len] };
        var res = ls.tiles;

        var viaOf = new int[len];  // 소스 i가 1단계에서 안착한 블록 위치(= 최종 위치)
        for (int i = 0; i < len; i++) viaOf[i] = -1;

        // ── 1단계: 합체/흡수만. 전투는 미룬다. ──
        int pos = 0;
        for (int i = 0; i < len; i++)
        {
            var cur = line[i];
            if (cur == null) continue;

            // 벽: 제자리 고정. 파괴 불가 벽은 건너뛰고, 파괴 가능 벽은 충돌 대상으로 남긴다.
            if (cur.isWall)
            {
                res[i] = cur;
                viaOf[i] = i;
                pos = cur.IsBreakableWall ? i : i + 1;
                continue;
            }

            // 빈 칸: 안착
            if (res[pos] == null)
            {
                res[pos] = cur;
                viaOf[i] = pos;
                continue;
            }

            var dst = res[pos];

            // 파괴 가능 벽: 아군 동물만 무게 비교로 파괴 시도. 그 외는 벽 앞에서 막힘.
            if (dst.isWall)
            {
                bool broken = cur.HasAnimal && cur.Confidence > dst.Confidence;
                if (broken)
                {
                    ls.removed.Add((dst, pos));   // 벽 파괴·퇴장
                    res[pos] = null;              // 벽 자리는 비워둔다(승자는 진입 안 함)
                }
                pos++;
                res[pos] = cur;                   // 파괴 여부와 무관하게 벽 앞 칸에 정지
                viaOf[i] = pos;
                continue;
            }

            // 아이템 흡수: 한쪽이라도 아이템 전용이면 진영 무관 흡수. pos는 유지.
            if (cur.IsItemOnly || dst.IsItemOnly)
            {
                if (dst.IsItemOnly && cur.HasAnimal)
                {
                    // 동물이 대표로 살아남고 기존 아이템을 흡수
                    cur.itemStack.AddRange(dst.itemStack);
                    res[pos] = cur;
                }
                else
                {
                    dst.Absorb(cur);              // dst 생존, cur 흡수
                }
                viaOf[i] = pos;
                continue;
            }

            // 둘 다 동물: 같은 진영 → 합체, 다른 진영 → 경계에서 정지(전투는 2단계)
            if (dst.factionType == cur.factionType)
            {
                dst.Absorb(cur);
                viaOf[i] = pos;
            }
            else
            {
                pos++;                            // 경계: 다음 칸에 대표로 배치(전투 보류)
                res[pos] = cur;
                viaOf[i] = pos;
            }
        }

        // ── 2단계: 벽으로 나뉜 구간마다 인접 경계 전투(벽쪽부터, 제자리). ──
        for (int p = 0; p < len; )
        {
            if (res[p] == null || res[p].isWall) { p++; continue; }
            int sp = p, ep = p;
            while (ep + 1 < len && res[ep + 1] != null && !res[ep + 1].isWall) ep++;
            ResolveCombats(ls, res, sp, ep);
            p = ep + 1;
        }

        // 이동 기록: 전투 후 이동이 없으므로 최종 위치 = 1단계 블록 위치.
        for (int i = 0; i < len; i++)
            if (line[i] != null) ls.moves.Add((i, viaOf[i]));

        // 위치 변화 감지
        ls.changed = false;
        for (int i = 0; i < len; i++)
            if (!ReferenceEquals(line[i], res[i])) { ls.changed = true; break; }

        return ls;
    }

    // 한 구간[sp..ep]의 인접 경계 전투를 벽쪽부터 제자리 판정한다.
    // 패자는 그 자리에서 소멸(res=null), 승자는 이동하지 않는다. 자동 패배 규칙 없음(순수 전투력 비교).
    void ResolveCombats(LineSlide ls, Tile[] res, int sp, int ep)
    {
        int leftPos = -1;   // 벽쪽에서 가장 가까운 생존 블록
        for (int q = sp; q <= ep; q++)
        {
            if (res[q] == null) continue;
            if (leftPos < 0) { leftPos = q; continue; }

            Tile left = res[leftPos];
            Tile right = res[q];

            // 같은 진영/비동물은 전투 없음(오른쪽이 새 left).
            // 1단계에서 인접 같은 진영은 이미 합체됐고, 여기 같은 진영은 전투로 생긴 빈칸 너머끼리라
            // 이동이 없으므로 합체하지 않고 각자 생존한다.
            if (!left.HasAnimal || !right.HasAnimal || left.factionType == right.factionType)
            {
                leftPos = q;
                continue;
            }

            // 전투 판정
            Tile ally  = left.factionType == FactionType.Ally ? left : right;
            Tile enemy = left.factionType == FactionType.Ally ? right : left;

            // 판정 전 스냅샷(아이템 소모·기세 변화가 사후 반영되므로 UI 표시용으로 보존)
            var allyItems  = new List<Item>(ally.itemStack);
            var enemyItems = new List<Item>(enemy.itemStack);
            float allyPower  = ally.CombatPower;
            float enemyPower = enemy.CombatPower;
            int allyConfidence  = ally.Confidence;
            int enemyConfidence = enemy.Confidence;
            var allyAnimals  = new List<Animal>(ally.animalStack);
            var enemyAnimals = new List<Animal>(enemy.animalStack);

            var outcome = CombatResolver.Resolve(ally, enemy);

            // 모든 전투는 전투 UI로 표시(단일 vs 단일 포함).
            ls.combats.Add(new CombatLine
            {
                ally = ally, enemy = enemy, at = leftPos,
                allyWon = ReferenceEquals(outcome.winner, ally),
                allyItems = allyItems, enemyItems = enemyItems,
                allyPower = allyPower, enemyPower = enemyPower,
                allyConfidence = allyConfidence, enemyConfidence = enemyConfidence,
                allyAnimals = allyAnimals, enemyAnimals = enemyAnimals
            });

            if (ReferenceEquals(outcome.loser, res[leftPos]))
            {
                ls.removed.Add((outcome.loser, leftPos));   // 패자를 removed에 등록(뷰가 합체로 오인하지 않도록)
                res[leftPos] = null;   // left 패배 → 제자리 소멸
                leftPos = q;           // right가 새 left
            }
            else
            {
                ls.removed.Add((outcome.loser, q));         // 패자를 removed에 등록
                res[q] = null;         // right 패배 → 제자리 소멸, left 유지
            }
        }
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
