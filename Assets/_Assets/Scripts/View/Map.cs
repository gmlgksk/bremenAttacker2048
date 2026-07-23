using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 선택 맵.
// 조랑말 마커(mypos)를 현재 노드에 세우고, 맵 이미지(content)를 세로로 스크롤해
// 마커가 '항상 화면 중앙 높이'에 보이도록 유지한다(원하면 markerOffsetY로 위/아래 미세조정).
public class Map : MonoBehaviour
{
    [SerializeField] private MapNode[] nodes;
    [SerializeField] private RectTransform mypos;        // 조랑말 마커
    [SerializeField] private float markerOffsetY = 0f;   // 슬롯 미세조정(+위 / -아래)
    public int scrollSpeed = 500;
    public int currentNodeIndex = 0;
    public int nextNodeIndex = 0;

    [Header("대화 UI")]
    [SerializeField] private DialogueController dialogueController;

    private bool _busy;   // 이동/씬전환 연출 중 중복 클릭 차단

    private RectTransform _content;    // 맵 이미지 자신(스크롤 대상)
    private RectTransform _viewport;   // 마스크 뷰포트(마커의 화면 높이 기준)
    private ScrollRect _scroll;        // 있으면 관성 정리에 사용
    private float _slotViewportY;      // 마커가 늘 보여야 할 뷰포트 로컬 y
    private bool _slotReady;

    [ContextMenu("Delete Save")]
    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey("CurrentNodeIndex");
        PlayerProgress.ResetAll(nodes.Length);   // 스테이지 클리어·대사 재생 플래그 전부 초기화
    }

    private void Awake()
    {
        _content  = (RectTransform)transform;
        _scroll   = GetComponentInParent<ScrollRect>();
        _viewport = _scroll != null ? _scroll.viewport : (RectTransform)_content.parent;

        if (!PlayerPrefs.HasKey("CurrentNodeIndex"))
            PlayerPrefs.SetInt("CurrentNodeIndex", 0);   // 마커 위치는 클리어 여부로 못 구하는 진짜 상태값이라 별도 저장

        // Awake 시점엔 UI 레이아웃/캔버스가 아직 배치 전이라 화면 위치가 잘못 읽힌다.
        // 첫 레이아웃이 끝난 뒤 계산해야 슬롯과 정렬이 정확해진다.
        StartCoroutine(SetupAfterLayout());
    }

    private void Start()
    {
        // SetMap()이 다음 프레임 코루틴이라 currentNodeIndex 필드는 미동기화 상태일 수 있어 PlayerPrefs를 직접 읽는다.
        int node = PlayerPrefs.GetInt("CurrentNodeIndex");
        if (!PlayerProgress.IsDialoguePlayed(node))
            dialogueController.RunDialogue(node);
    }

    private IEnumerator SetupAfterLayout()
    {
        yield return null;              // 다음 프레임: 초기 레이아웃 완료 후
        Canvas.ForceUpdateCanvases();   // 대기 중인 캔버스/레이아웃 갱신을 즉시 반영

        // 마커를 뷰포트 정중앙 높이에 고정한다(원하면 markerOffsetY로 위/아래 미세조정).
        _slotViewportY = _viewport.rect.center.y + markerOffsetY;
        _slotReady = true;

        SetMap();
    }

    [ContextMenu("노드들 업데이트")]
    public void SetMap()
    {
        nextNodeIndex = PlayerProgress.ClearedCount(nodes.Length);
        currentNodeIndex = PlayerPrefs.GetInt("CurrentNodeIndex");

        SnapToNode(currentNodeIndex);   // 마커를 현재 노드로 즉시 스냅 + 맵 정렬
        SetNodesState();
    }

    // 마커를 노드에 즉시 세우고 맵을 정렬(애니메이션 없음).
    private void SnapToNode(int targetNodeIndex)
    {
        mypos.localPosition = nodes[targetNodeIndex].transform.localPosition;
        AlignMapToMarker();
    }

    // 맵(content)을 세로로 밀어 마커를 슬롯 높이에 맞춘다.
    // 마커의 '뷰포트 기준' 실제 화면 위치를 재서 계산하므로 앵커/피벗/캔버스 스케일에 무관하다.
    private void AlignMapToMarker()
    {
        if (!_slotReady) return;

        float markerY = _viewport.InverseTransformPoint(mypos.position).y;
        float deltaY  = _slotViewportY - markerY;
        _content.anchoredPosition += new Vector2(0f, deltaY);

        if (_scroll != null) _scroll.velocity = Vector2.zero;   // ScrollRect 관성이 정렬을 되돌리지 않도록
    }

    private void SetNodesState()
    {
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i].isOpen  = i <= nextNodeIndex;
            nodes[i].isClear = i <  nextNodeIndex;
            nodes[i].updateNode();   // 색 변경
        }
    }

    // ========================================== 콜백함수 2개 ==========================================

    // 1. MapNode가 클릭을 알린다.
    public void OnNodeClicked(MapNode node)
    {
        if (_busy) return;                        // 연출 중 재클릭 무시
        if (node.index == currentNodeIndex)
            nodes[currentNodeIndex].GoToStage();
        else
            StartCoroutine(MoveThenLoad(node));
    }

    // 2. DialogueController가 대화의 끝을 알린다.
    public void OnDialogueEnd()
    {
        if (_busy) return;
        nodes[currentNodeIndex].GoToStage();
    }

    // ========================================== 노드랑 기물 위치 ==========================================

    private IEnumerator MoveThenLoad(MapNode node)
    {
        _busy = true;

        yield return MoveContentToNode(node.index);   // 이동 애니메이션 대기

        currentNodeIndex = node.index;
        PlayerPrefs.SetInt("CurrentNodeIndex", currentNodeIndex);
        // 도착하면 대화 시작
        if (!PlayerProgress.IsDialoguePlayed(currentNodeIndex))
        {
            dialogueController.RunDialogue(currentNodeIndex);
            _busy = false;
        }
    }

    // 마커가 노드로 서서히 걸어가고, 그에 맞춰 맵도 함께 스크롤되어 마커가 슬롯 높이에 머문다.
    private IEnumerator MoveContentToNode(int targetNodeIndex)
    {
        // 마커·노드는 같은 부모(맵)의 형제라 로컬 좌표로 다루면 맵 스크롤과 독립적으로 계산된다.
        Vector3 target = nodes[targetNodeIndex].transform.localPosition;

        while (Vector3.Distance(mypos.localPosition, target) > 0.01f)
        {
            mypos.localPosition = Vector3.MoveTowards(mypos.localPosition, target, scrollSpeed * Time.deltaTime);
            AlignMapToMarker();
            yield return null;
        }
        mypos.localPosition = target;   // 정확한 위치로 보정
        AlignMapToMarker();
    }
}
