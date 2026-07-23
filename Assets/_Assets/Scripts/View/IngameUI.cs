using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IngameUI : MonoBehaviour
{
    [SerializeField] private GameObject AllyItemGroup;
    [SerializeField] private GameObject EnemyItemGroup;
    [SerializeField] private GameObject ItemPrefab; // 이미지만 갖고있는 오브젝트
    
    [SerializeField] private GameObject[] AllyAniamls =  new GameObject[4];
    [SerializeField] private GameObject EnemyAniaml;
    [SerializeField] private TextMeshProUGUI currentTurnText;
    [SerializeField] private TextMeshProUGUI questLine1;
    [SerializeField] private TextMeshProUGUI questLine2;
    // ScriptableObject는 new로 만들면 빈 인스턴스(스프라이트 전부 null)가 된다. 반드시 에셋을 인스펙터로 참조.
    [SerializeField] SpriteDatabase data;
    
    private List<GameObject> AllyItemInfos = new List<GameObject>();
    private List<GameObject> EnemyItemInfos = new List<GameObject>();

    private void Awake()
    {
    }

    
    // ========== 동물 활성화 ==========
    public void ShowAllyAniamls(Animal animal)
    {
        switch (animal.type)
        {
            case AnimalType.Donkey:  AllyAniamls[0].SetActive(true);
                break;
            case AnimalType.Dog:     AllyAniamls[1].SetActive(true);
                break;
            case AnimalType.Cat:     AllyAniamls[2].SetActive(true);
                break;
            case AnimalType.Rooster: AllyAniamls[3].SetActive(true);
                break;
        }
    }
    public void HideAllAllyAniamls()
    {
        foreach (var animal in AllyAniamls)
            animal.SetActive(false);
    }

    public void ShowEnemyAnimal(TileView enemyView)
    {
        EnemyAniaml.SetActive(true);

        // Image와 TMP는 같은 GameObject에 공존 불가(둘 다 Graphic) — 자식까지 탐색
        var img = EnemyAniaml.GetComponentInChildren<Image>(true);
        var tmp = EnemyAniaml.GetComponentInChildren<TextMeshProUGUI>(true);
        if (img != null) img.sprite = enemyView.body.sprite;
        if (tmp != null) tmp.text = enemyView.label.text;
    }
    public void HideEnemyAnimal() => EnemyAniaml.SetActive(false);

    // ========== 턴 표시 ==========
    public void SetTurnCount(int turn)
    {
        if (currentTurnText != null) currentTurnText.text = turn.ToString();
    }

    // ========== 퀘스트 텍스트 ==========
    // line2는 없을 수 있어(생략 시 빈 문자열) 해당 줄 자체를 숨긴다.
    public void SetQuestText(string line1, string line2 = "")
    {
        if (questLine1 != null) questLine1.text = line1;
        if (questLine2 != null)
        {
            questLine2.text = line2;
            questLine2.gameObject.SetActive(!string.IsNullOrEmpty(line2));
        }
    }

    // ========== 아이템 활성화 ==========
    
    public void DestroyAllItemInfos()
    {
        foreach (var item in AllyItemInfos)
            Destroy(item);
        foreach (var item in EnemyItemInfos)
            Destroy(item);
    }

    public void CreateItemInfos(Item item,bool isAlly = true)
    {
        // 아이템프리팹 생성 & 아이템 종류에 따라 스프라이트 배정.
        var obj = isAlly? 
                Instantiate(ItemPrefab,AllyItemGroup.transform) :
                Instantiate(ItemPrefab,EnemyItemGroup.transform);
        if (isAlly)
            AllyItemInfos.Add(obj);
        else
            EnemyItemInfos.Add(obj);
        
        
        
        Sprite sp = null;
        
        switch (item.type)
        {
            case ItemType.food:
                sp = data.cuachangSprite;
                break;
            case ItemType.Instrument:
                sp = data.instrumentSprite;
                break;
        }

        obj.GetComponent<Image>().sprite = sp;
    }
}
