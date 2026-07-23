using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 브레멘타격대 - 스테이지 결과 UI.
// StageManager가 승패 확정(아군 또는 적 count 0) 시 OpenUI(isWin)로 호출한다.
// 자식 참조는 인스펙터에서 수동 할당.
// 버튼: Restart = 현재 씬 리로드 / Next = 클리어 기록 후 맵 씬 / Title = 타이틀 씬.

public class StageResultUI : MonoBehaviour
{
    [Header("Buttons (인스펙터 수동 할당)")]
    [SerializeField] GameObject nextBTN;     // 승리 시 활성. (아직 씬에 없으면 비워둬도 동작)
    [SerializeField] GameObject restartBTN;  // 패배 시 활성. Next와 같은 자리를 교체.
    [SerializeField] GameObject titleBTN;    // 항상 활성

    [Header("Scene / Stage")]
    [SerializeField] string mapSceneName = "Map";
    [SerializeField] string titleSceneName = "Title";
    [SerializeField] int stageId = 0;   // 이 전투 씬이 대응하는 맵 노드 번호(씬마다 설정)

    [Header("Portraits (인스펙터 수동 할당)")]
    [SerializeField] List<GameObject> animalPortraits = new List<GameObject>();
    // TODO: 생존 동물에 맞춰 초상화 표시 (스테이지 결산 내용 확정 후)

    bool _opened;   // 씬 시작 숨김과 OpenUI 활성화가 겹치지 않게 하는 플래그

    void Awake()
    {
        WireButtons();
        // 씬에 켜진 채 두어도 시작 시 숨김. (OpenUI로 처음 활성화된 경우엔 건너뜀 —
        //  비활성 시작 오브젝트는 첫 SetActive(true) 순간에 Awake가 불리기 때문)
        if (!_opened) gameObject.SetActive(false);
    }

    // 버튼 클릭을 코드에서 연결 — 인스펙터 OnClick 수동 연결 불필요.
    void WireButtons()
    {
        AddClick(nextBTN, OnNextButton);
        AddClick(restartBTN, OnRestartButton);
        AddClick(titleBTN, OnTitleButton);
    }

    static void AddClick(GameObject go, UnityEngine.Events.UnityAction action)
    {
        if (go == null) return;
        var btn = go.GetComponent<Button>();
        if (btn != null) btn.onClick.AddListener(action);
    }

    // 결과 표시. isWin: 적 전멸 = true / 아군 전멸 = false. StageManager가 호출.
    public void OpenUI(bool isWin)
    {
        _opened = true;
        gameObject.SetActive(true);
        SetButtons(isWin);
    }

    // 승리: Next / 패배: Restart. 둘은 같은 자리라 활성/비활성으로 교체한다.
    void SetButtons(bool isWin)
    {
        if (nextBTN    != null) nextBTN.SetActive(isWin);
        if (restartBTN != null) restartBTN.SetActive(!isWin);
        if (titleBTN   != null) titleBTN.SetActive(true);
    }

    // ── 버튼 동작 ──

    public void OnRestartButton() =>
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void OnNextButton()
    {
        // 클리어 기록 저장 — 맵 씬의 노드가 PlayerProgress.IsStageCleared로 읽는다.
        PlayerProgress.SetStageCleared(stageId);
        SceneManager.LoadScene(mapSceneName);
    }

    public void OnTitleButton() =>
        SceneManager.LoadScene(titleSceneName);
}
