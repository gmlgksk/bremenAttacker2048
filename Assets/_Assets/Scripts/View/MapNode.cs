using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MapNode : MonoBehaviour, IPointerClickHandler
{
    public bool isOpen = false;
    public bool isClear = false;

    public string targetSceneName;
    public int index;          // Map.SetMap이 nodes 배열 순서로 채워줌

    private Image sr;
    private Map map;           // 부모 Map 참조

    private void Awake()
    {
        sr  = GetComponent<Image>();
        map = GetComponentInParent<Map>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (!isOpen || isClear) return;

        // 씬을 여기서 직접 로드하지 않는다. Map이 "이동 애니 → 씬 로드" 순서를 총괄.
        map.OnNodeClicked(this);
    }

    public void GoToStage() => SceneManager.LoadScene(targetSceneName);

    public void updateNode()
    {
        if (isOpen)
            sr.color = isClear ? Color.white : Color.greenYellow;
        else
            sr.color = Color.gray3;
    }
}
