using UnityEngine;

// 브레멘타격대 - 목표 지점 표식(월드 스페이스). 슬라이드 대상 아님.
// levelRoot 밑에 타일처럼 배치하면 BoardView가 로드 시 셀 좌표(r,c)를 채우고
// tileRoot로 옮겨 StageManager에 등록한다(그리드는 점유하지 않음).
// 적이 모두 사라지면 StageManager가 Reveal()로 목표를 표시한다.
public class GoalMarker : MonoBehaviour
{
    public int r, c;                                          // BoardView가 채움
    [SerializeField] SpriteRenderer marker;                  // 표시용(프리팹에 지정)
    [SerializeField] Color revealColor = new Color(1f, 0.9f, 0.2f, 1f);
    bool _revealed;

    void Awake()
    {
        if (marker != null) marker.enabled = false;          // 적이 있는 동안은 숨김
    }

    // ── 목표 셀에 '변화'를 주는 진입점. 지금은 색 변경(임시 표시)만. ──
    // TODO: 이후 실제 기능(반짝임/파티클/도착 유도 등)으로 대체.
    public void Reveal()
    {
        if (_revealed) return;
        _revealed = true;
        if (marker != null)
        {
            marker.enabled = true;
            marker.color = revealColor;                      // 임시: 위치를 색으로 표시
        }
        // TODO: 실제 목표 기능 추가 지점
    }
}
