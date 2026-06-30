using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// 브레멘타격대 - 보드 시각화 + 모델 보유.
// 4x4 규모라 매 턴 전체를 파괴 후 재생성한다(단순함이 이득).
// InputRouter가 HandleMove를 호출하는 진입점.

public class BoardView : MonoBehaviour
{
    [SerializeField] TileView tilePrefab;
    [SerializeField] Transform tileRoot;     // 렌더 전용. 매 턴 재생성됨.
    [SerializeField] Transform levelRoot;    // 디자인용 타일 배치처. 씬 배치를 읽어 시작.
    [SerializeField] float cellSize = 1.1f;
    [SerializeField] SpriteDatabase data;

    [SerializeField] Vector2 boardSize;
    [SerializeField] float moveDuration = 0.15f;   // 타일 이동 시간(초)
    [SerializeField] AnimationCurve moveEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // 이동 곡선(그래프로 조절)

    // 실제 셀 간격 = 프리팹 스케일 × cellSize. 그리드 변환의 단일 기준.
    private float _tileSize;

    private BoardModel model;
    private bool _animating;            // 연출 중엔 입력 잠금
    private TileView[,] _present;       // 현재 화면에 떠 있는 타일 뷰 (Present 배열)

    void Awake()
    {
        _tileSize = tilePrefab.transform.localScale.x * cellSize;
        model = new BoardModel(boardSize);
        model.autoSpawn = false;              // 레벨 모드: 이동해도 동물 자동 스폰 안 함
        LoadLevel();                          // 항상 씬 배치를 읽어 시작
        BuildPresent();                       // 현재 grid로 Present 뷰 생성
    }

    // levelRoot 자식의 TileView(content SO)를 읽어 grid를 채운다.
    void LoadLevel()
    {
        if (levelRoot == null) return;

        foreach (var view in levelRoot.GetComponentsInChildren<TileView>())
        {
            var (r, c) = LocalToCell(view.transform.localPosition);
            model.grid[r, c] = view.ToModel();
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

    // 한 턴 연출 시퀀스: Present 타일을 목적지로 일제 이동 → 커밋.
    IEnumerator PlayTurn(MoveResult result)
    {
        _animating = true;

        int rows = (int)boardSize.y, cols = (int)boardSize.x;
        var next = new TileView[rows, cols];
        var toDestroy = new List<TileView>();
        var running = new List<Coroutine>();

        // 1) moves 대로 Present 타일을 목적지로 일제 이동
        foreach (var m in result.moves)
        {
            var view = _present[m.from.r, m.from.c];
            if (view == null) continue;
            running.Add(StartCoroutine(view.MoveTo(CellToLocal(m.to.r, m.to.c), moveDuration, moveEase)));
            if (m.merged) toDestroy.Add(view);      // 흡수된 타일: 이동 후 제거
            else next[m.to.r, m.to.c] = view;       // 생존 타일: Next 배열에 배치
        }

        // 2) 모든 이동 완료 대기
        foreach (var co in running) yield return co;

        // 3) 흡수된 뷰 제거 + 생존 뷰 내용 갱신
        foreach (var v in toDestroy) Destroy(v.gameObject);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (next[r, c] != null) next[r, c].SpriteBind(model.grid[r, c], data);

        // TODO: result.spawned(스폰 셀 필요) / result.removed(전투 퇴출 연출) 처리

        // 4) Next를 Present로 커밋
        _present = next;
        _animating = false;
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
                var view = Instantiate(tilePrefab, tileRoot);
                view.transform.localPosition = CellToLocal(r, c);
                view.SpriteBind(tile, data);
                _present[r, c] = view;
            }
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
}
