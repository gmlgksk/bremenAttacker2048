using System;
using System.Collections.Generic;
using UnityEngine;

public class UI : MonoBehaviour
{
    [SerializeField] List<RectTransform> UI_Group = new List<RectTransform>();
    IngameUI ingameUI;
    CombatUI combatUI;
    


    private void Awake() => EnsureInit();

    // 오브젝트 간 Awake 순서는 보장되지 않는다(BoardView.Awake가 먼저 여기 접근 가능).
    // 접근 시점마다 보장하는 지연 초기화 — 이미 찾았으면 즉시 반환.
    void EnsureInit()
    {
        if (ingameUI == null) ingameUI = GetComponentInChildren<IngameUI>(true);
        if (combatUI == null) combatUI = GetComponentInChildren<CombatUI>(true);
    }

    public IngameUI GetIngameUI { get { EnsureInit(); return ingameUI; } }
    public CombatUI GetCombatUI { get { EnsureInit(); return combatUI; } }

    public void CloseAllUI()
    {
        foreach (RectTransform t in UI_Group)
            t.gameObject.SetActive(false);
    }

    public void OpenIngameUI()
    {
        CloseAllUI();
        GetIngameUI.gameObject.SetActive(true);
    }

    public void OpenCombatUI()
    {
        CloseAllUI();
        GetCombatUI.gameObject.SetActive(true);
    }
    
}
