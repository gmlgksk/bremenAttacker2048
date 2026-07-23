using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 브레멘타격대 - 인게임 정보 추적 + 스테이지 규칙(랜덤 아이템 스폰).
// 스테이지 구성 = 씬 타일 배치(levelRoot) + 이 매니저의 설정(등장 아이템 풀/스폰 주기).
// BoardView가 턴이 끝날 때 OnTurnEnd를 호출한다.

public class StageManager : MonoBehaviour
{
    [Header("랜덤 아이템 스폰")]
    [SerializeField] List<ItemTileSO> stageItems = new List<ItemTileSO>(); 
    [SerializeField] int itemSpawnInterval = 3;  

    [Header("추적 정보(모니터링 · 매 턴 자동 갱신)")]
    [SerializeField] int turnCount;   // 실제 변화가 있었던 턴 누적
    [SerializeField] int _allyCount;   // 아군 동물 수
    [SerializeField] int _enemyCount;  // 적군 동물 수
    [SerializeField] List<TileView> stageTiles = new List<TileView>();
    
    [SerializeField] private UI ui;

    [Header("스테이지 결과")]
    [SerializeField] StageResultUI stageResultUI;
    bool _stageEnded;   // 결과 UI 중복 호출 방지
    bool _questTextSet; // 퀘스트 텍스트는 최초 배치 기준으로 한 번만 생성

    // 목표 지점(도착 승리) 관련 — BoardView가 로드 시 주입.
    private BoardModel _model;
    private List<GoalMarker> _goals = new List<GoalMarker>();

    public void SetModel(BoardModel model) => _model = model;
    public void SetGoals(List<GoalMarker> goals) => _goals = goals;

    static readonly System.Random rng = new System.Random();

    // 턴 종료 시 호출. 추적 정보를 갱신하고, 주기가 되면 랜덤 아이템을 스폰해 (타일, 셀)을 반환. 스폰이 없으면 null. 뷰 생성은 호출측(BoardView) 책임.
    public (Tile tile, (int r, int c) cell)? OnTurnEnd(BoardModel model)
    {
        turnCount++;
        if (itemSpawnInterval <= 0 || stageItems.Count == 0) return null;
        if (turnCount % itemSpawnInterval != 0) return null;

        return SpawnRandomItem(model);
    }
    // 타일 목록 갱신 + 인게임 정보 패널 재구성까지 한 번에 (호출 누락 방지)
    public void SetTiles(List<TileView> tiles)
    {
        stageTiles = tiles;
        if (!_questTextSet)
        {
            _questTextSet = true;   // 벽 파괴/전투로 구성이 바뀌기 전, 최초 배치 기준으로 한 번만 계산
            SetQuestText();
        }
        SetAnimalsInfo();
    }
    

    // stageItems에서 하나 뽑아 빈 칸에 배치. 빈 칸이 없으면 null.
    (Tile, (int r, int c))? SpawnRandomItem(BoardModel model)
    {
        var empty = new List<(int r, int c)>();
        for (int r = 0; r < model.row; r++)
            for (int c = 0; c < model.col; c++)
                if (model.grid[r, c] == null) empty.Add((r, c));

        if (empty.Count == 0) return null;

        var cell = empty[rng.Next(empty.Count)];
        var tile = stageItems[rng.Next(stageItems.Count)].CreateTile();
        model.grid[cell.r, cell.c] = tile;
        return (tile, cell);
    }



    public void SetAnimalsInfo()
    {
        // 참조 가드: 미할당/계층 문제를 NRE 대신 진단 가능한 경고로
        if (ui == null)
        {
            Debug.LogWarning("[StageManager] ui 미할당 — 인스펙터에서 UI 오브젝트를 연결하세요.");
            return;
        }
        var ingame = ui.GetIngameUI;
        if (ingame == null)
        {
            Debug.LogWarning("[StageManager] IngameUI를 찾지 못함 — UI 오브젝트의 자식에 IngameUI가 있는지 확인하세요.");
            return;
        }

        ingame.HideAllAllyAniamls();
        ingame.HideEnemyAnimal();   // 매 갱신 시 우선 숨기고, 아래 루프에서 적이 있을 때만 다시 켠다.
        ingame.DestroyAllItemInfos();
        ingame.SetTurnCount(turnCount);
        int allyCount = 0;
        int enemyCount = 0;
        // 동물 + 아이템 표시
        foreach (var tile in stageTiles)
        {
            // 벽 무시. 동물 없는 타일(미흡수 아이템)도 무시 —
            // 아이템 타일의 factionType은 기본값(Ally)일 뿐 소유가 아니다.
            if (tile == null || tile.tile == null) continue;
            if (tile.tile.isWall || !tile.tile.HasAnimal) continue;

            // 아군일때
            if (tile.tile.factionType == FactionType.Ally)
            {
                allyCount++;
                foreach (var animal in tile.tile.animalStack)
                    ingame.ShowAllyAniamls(animal);

                foreach (var item in tile.tile.itemStack)
                    ingame.CreateItemInfos(item);
            }

            // 적군일때
            if (tile.tile.factionType == FactionType.Enemy)
            {
                enemyCount++;
                ingame.ShowEnemyAnimal(tile);   // 슬롯이 하나라 스택당 1회면 충분

                foreach (var item in tile.tile.itemStack)
                    ingame.CreateItemInfos(item, false);
            }

        }
        _allyCount = allyCount;
        _enemyCount = enemyCount;

        if (_enemyCount == 0) RevealGoals();   // 적이 없으면 목표 표시

        CheckStageEnd();
    }

    // 적이 없으면 목표 표시(진입점 호출만 — 실제 변화는 GoalMarker가 담당).
    void RevealGoals()
    {
        foreach (var g in _goals) if (g != null) g.Reveal();
    }

    // 최초 배치를 보고 스테이지별로 다른 간단한 목표 문구를 만든다.
    // 우선순위: 적이 있으면 "적을 쓰러뜨리세요"가 주 목표, 파괴 가능한 벽이 있으면 보조로 안내.
    // 적이 없으면 벽(또는 그냥 도착)이 주 목표가 된다.
    void SetQuestText()
    {
        if (ui == null) return;
        var ingame = ui.GetIngameUI;
        if (ingame == null) return;

        AnimalType? enemyType = null;
        bool hasBreakableWall = false;
        int strongestWallDurability = 0;
        int maxAllyPower = 0;

        foreach (var tv in stageTiles)
        {
            if (tv == null || tv.tile == null) continue;
            var t = tv.tile;

            if (t.isWall)
            {
                if (t.IsBreakableWall)
                {
                    hasBreakableWall = true;
                    if (t.originWeight > strongestWallDurability) strongestWallDurability = t.originWeight;
                }
                continue;
            }
            if (!t.HasAnimal) continue;

            if (t.factionType == FactionType.Enemy)
                enemyType ??= t.animalStack[0].type;
            else if (t.factionType == FactionType.Ally && t.Confidence > maxAllyPower)
                maxAllyPower = t.Confidence;
        }

        // 가장 강한 벽이 아군 최강 단일 유닛보다 세면(같아도) 혼자서는 못 부순다 — 합체가 필요.
        bool needsMerge = hasBreakableWall && strongestWallDurability >= maxAllyPower;

        string line1, line2 = "";
        if (enemyType.HasValue)
        {
            line1 = $"-{EnemyName(enemyType.Value)}를 쓰러뜨리세요!";
            if (hasBreakableWall)
                line2 = needsMerge ? "-합체해서 적을 쓰러뜨리세요!" : "-나무를 부수고 적에게 다가가세요!";
        }
        else if (hasBreakableWall)
        {
            line1 = needsMerge ? "-합체해서 나무를 부수세요!" : "-나무를 부수세요!";
        }
        else
        {
            line1 = "-목표 지점에 도착하세요!";
        }

        ingame.SetQuestText(line1, line2);
    }

    static string EnemyName(AnimalType type) => type switch
    {
        AnimalType.Wolf  => "늑대",
        AnimalType.Bear  => "곰",
        AnimalType.Thief => "도둑",
        _ => "적"
    };

    // 승패 확정 시 맵으로 이동. 패배 = 아군 전멸. 승리 = 모든 적 제거 AND 목표 도달.
    // 목표 미설정 스테이지는 적 전멸만으로 승리(기존 동작 호환).
    void CheckStageEnd()
    {
        if (_stageEnded) return;

        bool lose = _allyCount == 0;
        bool win  = !lose && _enemyCount == 0 && GoalSatisfied();
        if (!win && !lose) return;   // 미확정 — 다음 턴 대기

        _stageEnded = true;          // 중복 진입(씬 이중 로드) 방지
        if (win)
            PlayerProgress.SetStageCleared(PlayerPrefs.GetInt("CurrentNodeIndex"));   // 플래그라 중복 호출돼도 안전(멱등)

        SceneManager.LoadScene("Map");
    }

    // 목표 셀 중 하나라도 아군 동물이 점유하면 true. 목표 미설정이면 true.
    bool GoalSatisfied()
    {
        if (_goals == null || _goals.Count == 0) return true;
        if (_model == null) return false;
        foreach (var g in _goals)
        {
            if (g == null) continue;
            var t = _model.grid[g.r, g.c];
            if (t != null && !t.isWall && t.HasAnimal && t.factionType == FactionType.Ally)
                return true;
        }
        return false;
    }

    void OpenResult(bool isWin)
    {
        _stageEnded = true;
        if (ui != null) ui.CloseAllUI();   // 인게임 UI 정리 후 결과 표시
        stageResultUI.OpenUI(isWin);
    }
}
