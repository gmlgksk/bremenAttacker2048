using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// 브레멘타격대 - 보드 시각화 + 모델 보유.
// 4x4 규모라 매 턴 전체를 파괴 후 재생성한다(단순함이 이득).
// InputRouter가 HandleMove를 호출하는 진입점.

public class BoardView : MonoBehaviour
{
    [SerializeField] private int turnCount = 0;
    [SerializeField] TileView tilePrefab;
    [SerializeField] Transform tileRoot;     // 렌더 전용. 매 턴 전체 파괴 후 재생성됨 — 여기 넣은 건 다음 턴 시작과 함께 사라진다.
    [SerializeField] Transform levelRoot;    // 디자인용 타일 배치처. 씬 배치를 읽어 시작.
    [SerializeField] Transform goalRoot;     // 목표 마커 전용 부모(선택). 비우면 tileRoot 형제로 자동 생성 — tileRoot 파괴 루프를 피하기 위함.
    [SerializeField] float cellSize = 1.1f;
    [SerializeField] SpriteDatabase data;

    [SerializeField] Vector2 boardSize;
    [SerializeField] float moveDuration = 0.15f;   // 타일 이동 시간(초)
    [SerializeField] float stackShowDuration = .2f;  // 합체 후 전투 UI 전까지 스택 연출을 보여주는 시간(초)
    [SerializeField] float resultHoldDuration = 1f;  // 모든 전투 UI 후 패자 퇴장 전 대기(초)
    [SerializeField] AnimationCurve moveEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // 이동 곡선(그래프로 조절)

    private UI ui;
    // [SerializeField] CombatUI combatUI;            // 전투 연출 UI(선택)
    [SerializeField] StageManager stageManager;    // 인게임 추적 + 랜덤 아이템 스폰(선택)

    [SerializeField] private List<TileView> CurrentTiles = new List<TileView>();

    // 실제 셀 간격 = 프리팹 스케일 × cellSize. 그리드 변환의 단일 기준.
    private float _tileSize;

    private BoardModel model;
    private bool _animating;            // 연출 중엔 입력 잠금
    private TileView[,] _present;       // 현재 화면에 떠 있는 타일 뷰 (Present 배열)

    // 벽 Tile → 레벨 디자인 시 해당 인스턴스에 지정된 스프라이트. 벽은 슬라이드로 이동·합체하지
    // 않아 Tile 객체 정체성이 유지되므로, 이 대응표로 "씬에서 고른 모양"을 런타임까지 그대로 전달한다.
    private readonly Dictionary<Tile, Sprite> _designSprite = new Dictionary<Tile, Sprite>();

    void Awake()
    {
        ui = FindAnyObjectByType<UI>(FindObjectsInactive.Include);   // UI 루트가 비활성이어도 찾도록
        if (ui == null) Debug.LogWarning("[BoardView] UI를 찾지 못함 — 씬에 UI 오브젝트가 있는지 확인하세요.");
        _tileSize = tilePrefab.transform.localScale.x * cellSize;
        model = new BoardModel(boardSize);
        model.autoSpawn = false;              // 레벨 모드: 이동해도 동물 자동 스폰 안 함
        if (stageManager != null) stageManager.SetModel(model);   // 목표 판정용 그리드 참조 주입
        LoadLevel();                          // 항상 씬 배치를 읽어 시작
        BuildPresent();                       // 현재 grid로 Present 뷰 생성

    }

    // levelRoot 자식의 TileView(content SO)를 읽어 grid를 채운다.
    void LoadLevel()
    {
        if (levelRoot == null) return;

        foreach (var view in levelRoot.GetComponentsInChildren<TileView>())
        {
            // levelRoot 기준 위치로 변환(중첩·오프셋 안전). localPosition은 직속 부모 기준이라 취약.
            var (r, c) = LocalToCell(levelRoot.InverseTransformPoint(view.transform.position));
            if (model.grid[r, c] != null)
                Debug.LogWarning($"[LoadLevel] 셀({r},{c}) 중복 배치 — '{view.name}'가 기존 타일을 덮어씀. 위치를 격자에 스냅하세요.", view);
            var tile = view.CreateTileToModel();
            model.grid[r, c] = tile;
            // 벽은 디자인 인스턴스의 body 스프라이트를 그대로 기억해 뒀다가 런타임 뷰에 전달한다.
            if (tile != null && tile.isWall && view.body != null)
                _designSprite[tile] = view.body.sprite;
        }

        // 목표 마커: 셀 좌표 계산 + 전용 부모로 옮겨(원본 비활성화에도 표시 유지) 등록.
        // tileRoot는 매 턴 자식이 전부 파괴되므로(BuildPresent) 반드시 별도 부모를 써야 한다.
        if (stageManager != null)
        {
            if (goalRoot == null)
            {
                var go = new GameObject("GoalRoot");
                goalRoot = go.transform;
                goalRoot.SetParent(tileRoot.parent, false);
            }

            var goals = new List<GoalMarker>();
            foreach (var gm in levelRoot.GetComponentsInChildren<GoalMarker>())
            {
                var (r, c) = LocalToCell(levelRoot.InverseTransformPoint(gm.transform.position));
                gm.r = r; gm.c = c;
                gm.transform.SetParent(goalRoot, false);
                gm.transform.localPosition = CellToLocal(r, c);
                goals.Add(gm);
            }
            stageManager.SetGoals(goals);
        }

        levelRoot.gameObject.SetActive(false); // 디자인 원본은 숨김(렌더는 tileRoot 담당)
    }

    // InputRouter → 여기로
    public void HandleMove(Direction dir)
    {
        if (_animating) return;              // 연출 중 입력 잠금
        // 행렬에서 계산수행.
        var result = model.Move(dir);
        if (result.changed)
            StartCoroutine(PlayTurn(result));
    }

    // 한 턴 연출 시퀀스(단계별 메서드로 분리). 전투는 제자리 판정이라 전투 중/후 타일 이동이 없다.
    IEnumerator PlayTurn(MoveResult result)
    {
        _animating = true;
        try   // 연출 중 예외가 나도 입력 잠금은 반드시 해제 (finally)
        {
            var ctx = new TurnContext(result, (int)boardSize.y, (int)boardSize.x);

            yield return AnimateMoves(result, ctx);      // 1) 블록 위치로 이동 + 완료 대기
            RemoveAbsorbed(ctx);                          // 2) 합체 뷰 소멸(합체를 전투보다 먼저 보여줌)
            RebindSurvivors(ctx);                         // 3) 스택 쌓이는 연출(RiseIn)
            ShowPreCombatConfidence(result, ctx);         // 4) 승자 기세를 판정 직전 값으로 표시
            yield return RemoveWallBreaks(result, ctx);   // 5) 전투 UI 없이 퇴장(벽 파괴 등)
            yield return PlayCombats(result);             // 6) 전투 UI 재생
            RebindSurvivors(ctx);                         // 7) 전투 후 최종 상태로 재갱신
            yield return RemoveCombatLosers(ctx);         // 8) 패자 퇴장
            _present = ctx.next;                          // 9) 커밋
            SpawnAndTrack();                              // 10) 스테이지 매니저 스폰/추적
        }
        finally { _animating = false; }
    }

    // 1) moves대로 Present 타일을 블록 위치로 일제 이동하고 완료를 기다린다.
    //    생존 뷰는 next에, 합체로 사라질 뷰는 absorbed에 분류(전투 패자는 removedSet이라 제외 → 8에서 퇴장).
    IEnumerator AnimateMoves(MoveResult result, TurnContext ctx)
    {
        var running = new List<Coroutine>();
        foreach (var m in result.moves)
        {
            var view = _present[m.from.r, m.from.c];
            if (view == null) continue;
            ctx.viewOf[m.tile] = view;

            if (!m.merged)
                ctx.next[m.to.r, m.to.c] = view;                 // 생존
            else if (!ctx.removedSet.Contains(m.tile))
                ctx.absorbed.Add(view);                          // 합체: 이동 후 조용히 제거

            running.Add(StartCoroutine(view.MoveTo(CellToLocal(m.to.r, m.to.c), moveDuration, moveEase)));
        }
        foreach (var co in running) yield return co;
    }

    // 2) 합체(같은 진영 병합)로 사라지는 뷰 제거.
    void RemoveAbsorbed(TurnContext ctx)
    {
        foreach (var v in ctx.absorbed) DestroyTileView(v);
    }

    // 3·7) 생존 뷰 내용을 model.grid로 갱신. 3)에선 스택 RiseIn 연출, 7)에선 전투 후 최종값(기세 감소) 반영.
    void RebindSurvivors(TurnContext ctx)
    {
        for (int r = 0; r < ctx.rows; r++)
            for (int c = 0; c < ctx.cols; c++)
                if (ctx.next[r, c] != null)
                    ctx.next[r, c].SpriteBind(model.grid[r, c], data, DesignSpriteFor(model.grid[r, c]));
    }

    // 벽 Tile에 대해 디자인 시 지정된 스프라이트를 찾는다. 없으면 null(SpriteBind가 DB로 폴백).
    Sprite DesignSpriteFor(Tile t) => t != null && _designSprite.TryGetValue(t, out var s) ? s : null;

    // 4) 전투 승자 기세 라벨을 판정 직전 스냅샷 값으로 표시. model.grid는 이미 판정 후(감소) 값이므로
    //    전투 UI 전에는 되돌려 보여주고, 7)에서 최종값으로 재갱신한다.
    void ShowPreCombatConfidence(MoveResult result, TurnContext ctx)
    {
        var patched = new HashSet<Tile>();
        foreach (var cb in result.combats)
        {
            var winner = cb.allyWon ? cb.ally : cb.enemy;
            if (!patched.Add(winner)) continue;   // 연쇄 전투 시 첫(완전 판정 전) 값 유지
            int preConf = cb.allyWon ? cb.allyConfidence : cb.enemyConfidence;
            if (ctx.viewOf.TryGetValue(winner, out var wv) && wv != null && wv.label != null)
                wv.label.text = preConf.ToString();
        }
    }

    // 5) 전투 UI 없이 퇴장하는 대상(벽 파괴 등) 정리. 동물 전투 패자는 8)에서 처리하므로 제외.
    IEnumerator RemoveWallBreaks(MoveResult result, TurnContext ctx)
    {
        foreach (var rm in result.removed)
        {
            if (ctx.combatLosers.Contains(rm.tile)) continue;
            if (ctx.viewOf.TryGetValue(rm.tile, out var view) && view != null)
            {
                yield return view.PlayDefeat();
                DestroyTileView(view);
            }
        }
    }

    // 6) 전투 UI 재생. 스택 쌓이는 연출을 잠깐 보여준 뒤 전투마다 순차 재생한다.
    IEnumerator PlayCombats(MoveResult result)
    {
        if (result.combats.Count == 0) yield break;

        yield return new WaitForSeconds(stackShowDuration);
        ui.OpenCombatUI();

        foreach (var cb in result.combats)
            yield return ui.GetCombatUI.CombatUIPlay(cb);

        yield return new WaitForSeconds(resultHoldDuration);
    }

    // 8) 전투 패자 퇴장. 전투 UI가 모두 끝난 뒤 결과에 따라 삭제한다(전투 중엔 보드에 남아 있음).
    IEnumerator RemoveCombatLosers(TurnContext ctx)
    {
        foreach (var loser in ctx.combatLosers)
        {
            if (ctx.viewOf.TryGetValue(loser, out var view) && view != null)
            {
                yield return view.PlayDefeat();
                DestroyTileView(view);
            }
        }
    }

    // 10) 스테이지 매니저: 주기 도달 시 랜덤 아이템 스폰 → 그 결과까지 포함해 추적/패널 갱신.
    void SpawnAndTrack()
    {
        if (stageManager == null) return;

        var spawn = stageManager.OnTurnEnd(model);
        if (spawn.HasValue)
        {
            var (tile, cell) = spawn.Value;
            var view = CreateView(tile, cell.r, cell.c);
            _present[cell.r, cell.c] = view;
            CurrentTiles.Add(view);   // 스폰 뷰도 추적 목록에 등록
        }
        stageManager.SetTiles(CurrentTiles);   // 내부에서 SetAnimalsInfo까지 수행
    }

    // 한 턴 연출 동안 공유되는 뷰 상태 묶음.
    class TurnContext
    {
        public readonly int rows, cols;
        public readonly TileView[,] next;                                     // 생존 뷰의 다음 배치
        public readonly Dictionary<Tile, TileView> viewOf = new Dictionary<Tile, TileView>();  // 이번 턴 이동 타일 → 뷰
        public readonly HashSet<Tile> removedSet = new HashSet<Tile>();       // 제거 대상(전투 패자 + 벽 파괴)
        public readonly HashSet<Tile> combatLosers = new HashSet<Tile>();     // 전투 UI 뒤 퇴장할 패자
        public readonly List<TileView> absorbed = new List<TileView>();       // 합체로 소멸할 뷰

        public TurnContext(MoveResult result, int rows, int cols)
        {
            this.rows = rows;
            this.cols = cols;
            next = new TileView[rows, cols];
            foreach (var rm in result.removed) removedSet.Add(rm.tile);
            foreach (var cb in result.combats)
                combatLosers.Add(cb.allyWon ? cb.enemy : cb.ally);
        }
    }


    private void DestroyTileView(TileView view)
    {
        CurrentTiles.Remove(view);
        Destroy(view.gameObject);
    }



    // 현재 grid 상태로 Present 뷰 배열을 생성.
    void BuildPresent()
    {
        for (int i = tileRoot.childCount - 1; i >= 0; i--)
            Destroy(tileRoot.GetChild(i).gameObject);

        int rows = (int)boardSize.y, cols = (int)boardSize.x;
        _present = new TileView[rows, cols];

        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var tile = model.grid[r, c];
                if (tile == null) continue;
                _present[r, c] = CreateView(tile, r, c);
                CurrentTiles.Add(_present[r, c]);
            }
        if (stageManager != null) stageManager.SetTiles(CurrentTiles);
        if (ui != null)
        {
            ui.gameObject.SetActive(true);   // UI 루트가 비활성이면 인게임 UI가 안 보이므로 보장
            ui.OpenIngameUI();
        }
    }

    // 타일 뷰 하나 생성·바인딩. (초기 배치와 턴 중 스폰이 공유)
    TileView CreateView(Tile tile, int r, int c)
    {
        var view = Instantiate(tilePrefab, tileRoot);
        view.transform.localPosition = CellToLocal(r, c);
        view.SpriteBind(tile, data, DesignSpriteFor(tile));
        return view;
    }

    // (r,c) 격자 → 로컬 좌표. (0,0)이 좌상단이 되도록 y 반전.
    Vector3 CellToLocal(int r, int c)
    {
        float xOffset = (boardSize.x - 1) * 0.5f;
        float yOffset = (boardSize.y - 1) * 0.5f;

        return new Vector3((c - xOffset) * _tileSize, (yOffset - r) * _tileSize, 0f);
    }

    // 로컬 좌표 → 가장 가까운 (r,c). 약간 어긋나게 배치해도 반올림으로 보정.
    (int r, int c) LocalToCell(Vector3 p)
    {
        float xOffset = (boardSize.x - 1) * 0.5f;
        float yOffset = (boardSize.y - 1) * 0.5f;

        int c = Mathf.RoundToInt(p.x / _tileSize + xOffset);
        int r = Mathf.RoundToInt(yOffset - p.y / _tileSize);
        int rows = (int)boardSize.y;   // 행 수
        int cols = (int)boardSize.x;   // 열 수
        return (Mathf.Clamp(r, 0, rows - 1), Mathf.Clamp(c, 0, cols - 1));
    }

#if UNITY_EDITOR
    // levelRoot 자식 타일/목표 마커를 각자 '가장 가까운 셀'로 스냅한다(에디터 전용).
    // 주의: 겹쳐 있는 타일을 서로 다른 칸으로 분배하지는 않는다 — 대충 배치한 뒤 격자에 맞추는 용도.
    [ContextMenu("levelRoot 타일 격자 정렬")]
    void SnapLevelRootToGrid()
    {
        if (levelRoot == null || tilePrefab == null)
        {
            Debug.LogWarning("[BoardView] levelRoot/tilePrefab 미할당 — 정렬 취소.", this);
            return;
        }
        _tileSize = tilePrefab.transform.localScale.x * cellSize;   // 에디터엔 Awake가 없으니 여기서 계산

        void Snap(Transform t)
        {
            var (r, c) = LocalToCell(levelRoot.InverseTransformPoint(t.position));
            UnityEditor.Undo.RecordObject(t, "Snap Tile To Grid");
            t.position = levelRoot.TransformPoint(CellToLocal(r, c));
            UnityEditor.EditorUtility.SetDirty(t);
        }

        foreach (var v in levelRoot.GetComponentsInChildren<TileView>()) Snap(v.transform);
        foreach (var gm in levelRoot.GetComponentsInChildren<GoalMarker>()) Snap(gm.transform);
        Debug.Log("[BoardView] levelRoot 타일 격자 정렬 완료.", this);
    }
#endif
}
