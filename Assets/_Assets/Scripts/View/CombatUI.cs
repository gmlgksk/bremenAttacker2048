using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using DG.Tweening;

// 브레멘타격대 - 전투 연출 UI(스크린 스페이스 UGUI).
// 충돌한 두 타일 정보를 받아 패널을 켜고 결과를 보여준 뒤, 잠시 후 닫는다.
// BoardView가 전투 1건마다 Play()를 호출하고 완료를 기다린다.

public class CombatUI : MonoBehaviour
{
    [SerializeField] GameObject panel;            // 켜고 끌 루트(없으면 이 오브젝트)
    [SerializeField] TextMeshProUGUI allyText;    // 아군 정보
    [SerializeField] TextMeshProUGUI enemyText;   // 적군 정보
    [SerializeField] TextMeshProUGUI resultText;  // 전투 결과
    [SerializeField] float showDuration = 1.0f;   // 결과 표시 시간(초)
    [Space]
    [SerializeField] SpriteDatabase data;
    [Header("Food")]
    [SerializeField] RectTransform foodStartPos;
    [SerializeField] RectTransform foodEndPos;
    [SerializeField] RectTransform foodEndPos_enemy;
    // y에 더해질 포물선 높이 곡선(0→1→0 권장)
    [SerializeField] AnimationCurve eatEase = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
    [SerializeField] float foodJumpPower = 150f;     // 음식 포물선 높이
    [SerializeField] float foodScale = 3f;
    [SerializeField] float foodDuration = .2f;
    [Header("Inst")]
    [SerializeField] RectTransform instStartPos;
    [SerializeField] RectTransform instEndPos;
    // start(0)→end(1)→start(0) 위치 보간 곡선
    [SerializeField] AnimationCurve instEase = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
    [SerializeField] float instScale = 6f;
    [SerializeField] float InstDuration = 0.5f;  // 아이템 비행 시간(초)




    GameObject Root => panel != null ? panel : gameObject;

    // 1. 배경아트의 줄다리기
    /// <summary>
    /// 2. 아이템 개별 등장 연출
    ///     음식: 중앙 하단에서 보유진영으로 던져짐. 도착했을 시 먹는 효과음과 함께 소멸
    ///     악기: 왼쪽 하단에서 중앙 상단 방향으로 등장 후 퇴장. +효과음
    /// </summary>
    float interver = 0.1f;

    public IEnumerator ShowItems(Tile tile)
    {
        List<Item> items = tile.itemStack;
        // 항상 음식 먼저
        foreach (Item item in items)
        {
            if (item.type == ItemType.food)
                if(tile.factionType == FactionType.Enemy)
                    EatFood(item,true); 
                else
                    EatFood(item);
            yield return new WaitForSeconds(interver);
        }

        foreach (Item item in items)
        {
            if (item.type == ItemType.Instrument &&
                tile.factionType == FactionType.Ally)
                PlayInstrument(item);
            yield return new WaitForSeconds(interver);
        }

    }
    // 음식: start→end 직선 이동 + eatEase 값을 y에 더해 포물선. 도착 시 소멸.
    public void EatFood(Item food,bool isEnemy = false)
    {
        if (data == null || foodStartPos == null || foodEndPos == null) return;

        var icon = CreateIcon(data.foodSprite, foodStartPos);
        icon.transform.localScale *= foodScale;

        var rt = icon.rectTransform;
        Vector3 start = foodStartPos.position;   // 월드(스크린) 좌표: 부모·앵커 달라도 OK
        Vector3 end = isEnemy == true ? foodEndPos_enemy.position : foodEndPos.position;

        DOTween.To(() => 0f, t =>
        {
            Vector3 pos = Vector3.Lerp(start, end, t);     // 기본 직선 이동(목적지까지)
            pos.y += eatEase.Evaluate(t) * foodJumpPower;  // 커브값을 y에 더해 포물선
            rt.position = pos;
        }, 1f, foodDuration)
        .SetEase(Ease.Linear)
        .OnComplete(() =>
        {
            // TODO: 먹는 효과음
            Destroy(icon.gameObject);
        });
    }

    // 악기: instEase(0→1→0)로 start↔end 위치를 보간 → 등장 후 퇴장. 끝나면 소멸.
    public void PlayInstrument(Item inst)
    {
        if (data == null || instStartPos == null || instEndPos == null) return;

        var icon = CreateIcon(data.instrumentSprite, instStartPos);
        icon.transform.localScale *= instScale;
        var rt = icon.rectTransform;
        Vector3 start = instStartPos.position;   // 월드(스크린) 좌표
        Vector3 end = instEndPos.position;

        DOTween.To(() => 0f, t =>
        {
            float c = instEase.Evaluate(t);                 // 0=start, 1=end (0→1→0)
            rt.position = Vector3.Lerp(start, end, c);
        }, 1f, InstDuration)
        .SetEase(Ease.Linear)
        .OnComplete(() =>
        {
            // TODO: 연주 효과음
            Destroy(icon.gameObject);
        });
    }

    // 마커(at)와 같은 레이아웃으로 아이템 아이콘(Image)을 그 자리에 생성.
    Image CreateIcon(Sprite sprite, RectTransform at)
    {
        var go = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(at.parent, false);
        rt.anchorMin = at.anchorMin;
        rt.anchorMax = at.anchorMax;
        rt.pivot = at.pivot;
        rt.sizeDelta = at.sizeDelta;
        rt.anchoredPosition = at.anchoredPosition;

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;   // 클릭 막지 않게
        return img;
    }

    void Awake() => Root.SetActive(false);



    //// 전투 표시 → 대기 → 닫기. BoardView가 yield로 완료를 기다린다.
    public IEnumerator CombatUIPlay(Tile ally, Tile enemy, bool allyWon)
    {
        Root.SetActive(true);
        allyGroup.SetActive(false);
        // 1) 배경 줄다리기 + VS 등장
        yield return BackgroundAppearPlay().WaitForCompletion();

        // 2) 동물 등장
        yield return AinmalsAppearPlay().WaitForCompletion();





        // 3) 아이템 등장: 적군 먼저, 그다음 아군
        yield return ShowItems(enemy);
        yield return ShowItems(ally);

        // 4) 결과 표시 후 잠시 대기
        if (resultText != null) resultText.text = allyWon ? "아군 승리" : "아군 패배";
        yield return new WaitForSeconds(showDuration);

        // 5) 닫기
        Root.SetActive(false);
    }

    [Header("background")]
    [SerializeField] RectTransform left;
    [SerializeField] RectTransform right;
    [SerializeField] Transform vsIcon;
    [SerializeField] float conflictTime;
    [SerializeField] Vector3 vsIconRotation;


    public Sequence BackgroundAppearPlay()
    {
        Sequence bgSeq = DOTween.Sequence();

        // 동시에 양쪽에서 중앙(앵커 기준 x=0)으로 이동
        bgSeq.Append(left.DOAnchorPosX(0f, conflictTime));
        bgSeq.Join(right.DOAnchorPosX(0f, conflictTime));
        bgSeq.AppendInterval(0.3f);
        bgSeq.Append(vsIcon.DOScale(1.5f, 0.5f));
        bgSeq.Join(vsIcon.DORotate(vsIconRotation, 1f));
        bgSeq.Append(vsIcon.DOScale(1.0f, 0.5f));
        bgSeq.AppendInterval(0.7f);   // 동물 등장 전 휴식
        return bgSeq;
    }

    [SerializeField] GameObject allyGroup;
    [SerializeField] RectTransform dongkey;
    [SerializeField] RectTransform dog;
    [SerializeField] RectTransform cat;
    [SerializeField] RectTransform rooster;
    [SerializeField] float readyX;
    public Sequence AinmalsAppearPlay()
    {
        allyGroup.SetActive(true);
        // 각 동물의 제자리(목표) x를 먼저 기억
        var animals = new[] { dongkey, dog, cat, rooster };
        var homeX = new float[animals.Length];
        for (int i = 0; i < animals.Length; i++)
            if (animals[i] != null) homeX[i] = animals[i].anchoredPosition.x;

        // 시작 시 전부 화면 밖(readyX)으로 숨김
        for (int i = 0; i < animals.Length; i++)
            if (animals[i] != null)
                animals[i].anchoredPosition = new Vector2(readyX, animals[i].anchoredPosition.y);
       
        Sequence animalSeq = DOTween.Sequence();

        // 한 마리씩 제자리로 등장
        for (int i = 0; i < animals.Length; i++)
            if (animals[i] != null)
            {
                animalSeq.Append(animals[i].DOAnchorPosX(homeX[i], .4f));
            }


        return animalSeq;
    }



}
