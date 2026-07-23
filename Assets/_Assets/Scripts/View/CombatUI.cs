using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 브레멘타격대 - 전투 연출 UI(스크린 스페이스 UGUI).
// 충돌한 두 타일 정보를 받아 패널을 켜고 결과를 보여준 뒤, 잠시 후 닫는다.
// BoardView가 전투 1건마다 Play()를 호출하고 완료를 기다린다.

public class CombatUI : MonoBehaviour
{
    [Header("General")]
    [SerializeField] GameObject panel;            // 켜고 끌 루트(없으면 이 오브젝트)
    [SerializeField] SpriteDatabase data;
    [SerializeField] float ResultShowInterver = 1.0f;   // 결과 표시 시간(초)
    [SerializeField] List<GameObject> UIElements; // 전투 시작 시 한 번에 끌 UI 요소들
    [SerializeField] float itemAppearTime = 1f;
    [Header("Food")]
    [SerializeField] RectTransform foodStartPos;
    [SerializeField] RectTransform foodEndPos;
    [SerializeField] RectTransform foodEndPos_enemy;
    // y에 더해질 포물선 높이 곡선(0→1→0 권장)
    [SerializeField] AnimationCurve eatEase = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
    [SerializeField] float foodJumpPower = 150f;     // 음식 포물선 높이
    [SerializeField] float foodScale = 3f;
    [SerializeField] float foodDuration = .2f;
    [SerializeField] float interver = 0.2f;                               // 아이템 등장 간격

    [Header("Inst")]
    [SerializeField] RectTransform instStartPos;
    [SerializeField] RectTransform instEndPos;
    // start(0)→end(1)→start(0) 위치 보간 곡선
    [SerializeField] AnimationCurve instEase = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
    [SerializeField] float instScale = 6f;
    [SerializeField] float InstDuration = 0.5f;  // 아이템 비행 시간(초)

    [Header("Background")]
    [SerializeField] RectTransform left_Img;
    [SerializeField] RectTransform right_Img;
    [SerializeField] RectTransform vsIcon;
    [SerializeField] float conflictTime;               // 좌우 배경이 중앙으로 모이는 시간
    [SerializeField] Vector3 vsIconRotation;
    [SerializeField] float vsScaleTime = 0.3f;         // VS 팝 후 1.0으로 축소되는 시간
    [SerializeField] float bgRestTime = 0.4f;          // 배경 연출 후 휴식(동물 등장 전)

    [Header("Ally Animals")]
    [SerializeField] GameObject allyGroup;
    [SerializeField] RectTransform dongkey;
    [SerializeField] RectTransform dog;
    [SerializeField] RectTransform cat;
    [SerializeField] RectTransform rooster;
    [SerializeField] float readyX;
    [SerializeField] float stagger = .2f;           // 한 마리 등장 후 다음 마리 등장까지 간격
    [SerializeField] float animalAppearTime = 0.4f; // 동물/적 1마리 슬라이드 등장 시간

    [Header("Enemy")]
    [SerializeField] Image enemy_Img;

    [Header("Result")]
    [SerializeField] RectTransform result_Img;

    [SerializeField] float resultAppearTime = 1.5f;   // 결과 등장 대기 시간
    [SerializeField] float resultShakeTime = 5f;      // 결과 이미지 흔들림 시간
    [SerializeField] float resultShakeStrength = 10f; // 결과 흔들림 강도(px)
    [Header("Score")]
    [SerializeField] RectTransform allyScoreRect;
    [SerializeField] RectTransform enemyScoreRect;
    [SerializeField] float scoreTickAngle = 12f;   // 까딱 기울기(도, z축)
    [SerializeField] float scoreTickTime  = 0.25f; // 까딱 전체 시간(초)
    float allyScore  = 0f;   // 전투 1건 동안의 표시용 누계(런타임 상태 — 직렬화 불필요)
    float enemyScore = 0f;
    private TextMeshProUGUI _allyScoreTmp;
    private TextMeshProUGUI _enemyScoreTmp;
    
    


    [Header("Apply Text")]
    [SerializeField] float textMoveDistance = 50f; // 위로 이동할 거리
    [SerializeField] float textDuration = 1.0f;    // 연출에 걸리는 시간 (초)

    // ── 내부 캐시(비직렬화) ──
    Dictionary<AnimalType, RectTransform> _animalOf;    // 종류 → 그림
    float[] _backgroundHomeX = new float[2];             // 0:left, 1:right  배경요소의 원래 x값

    GameObject Root => panel != null ? panel : gameObject;




    void Awake()
    {
        Root.SetActive(false);
        EnsureInit();
    }

    // 내부 캐시 초기화. 이 오브젝트가 씬에서 비활성이면 Awake가 안 불리므로
    // CombatUIPlay 진입 시에도 한 번 더 보장한다(이미 됐으면 즉시 반환).
    void EnsureInit()
    {
        if (_animalOf != null) return;

        // 종류와 그림을 한 줄에 못박아 정의 → 순서 동기화 불필요
        _animalOf = new Dictionary<AnimalType, RectTransform>
        {
            { AnimalType.Donkey,  dongkey },
            { AnimalType.Dog,     dog },
            { AnimalType.Cat,     cat },
            { AnimalType.Rooster, rooster },
        };
        _backgroundHomeX[0] = left_Img.anchoredPosition.x;
        _backgroundHomeX[1] = right_Img.anchoredPosition.x;

        // 스코어 텍스트 캐싱 (GetComponentInChildren: TMP가 자식에 있어도 안전)
        if (allyScoreRect  != null) _allyScoreTmp  = allyScoreRect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (enemyScoreRect != null) _enemyScoreTmp = enemyScoreRect.GetComponentInChildren<TextMeshProUGUI>(true);
    }




    // 1. 배경아트의 줄다리기
    /// <summary>
    /// 2. 아이템 개별 등장 연출
    ///     음식: 중앙 하단에서 보유진영으로 던져짐. 도착했을 시 먹는 효과음과 함께 소멸
    ///     악기: 왼쪽 하단에서 중앙 상단 방향으로 등장 후 퇴장. +효과음
    /// </summary>


    //// 전투 표시 → 대기 → 닫기. BoardView가 yield로 완료를 기다린다.
    //// 아이템은 판정 시점 스냅샷(cb.allyItems/enemyItems)을 표시 — 모델은 이미 소모를 끝낸 상태다.
    public IEnumerator CombatUIPlay(CombatEvent cb)
    {
        EnsureInit();   // 이 오브젝트가 비활성으로 시작해 Awake가 안 불렸을 수 있다
        Root.SetActive(true);

        // 0) 화면 세팅- 비활성화 & 스프라이트 매칭
        SetUI(cb);

        allyGroup.SetActive(false);
        // 1) 배경 줄다리기 + VS 등장
        yield return BackgroundAppearPlay().WaitForCompletion();

        // 2) 동물 등장
        yield return AinmalsAppearPlay(cb).WaitForCompletion();
        yield return new WaitForSeconds(itemAppearTime);
        // 3) 아이템 등장: 적군 먼저, 그다음 아군
        //    (StartCoroutine 대신 중첩 yield — 호출측(BoardView) 코루틴에서 실행되므로
        //     이 오브젝트의 활성 상태와 무관하게 동작한다)
        yield return ShowItems(cb.enemyItems, isEnemy: true);
        yield return ShowItems(cb.allyItems, isEnemy: false);
        yield return new WaitForSeconds(resultAppearTime);
        // 결과 표시.
        
        // 검증은 판정 직전 스냅샷(cb.allyPower)과 float 비교.
        // cb.ally.CombatPower(라이브)는 패배 시 아이템이 이미 소모돼 값이 달라져 있다.
        // Approximately: 같은 계산이라도 곱셈 순서가 다르면 마지막 비트가 어긋날 수 있어 == 대신 사용.
        if (Mathf.Approximately(allyScore, cb.allyPower))
            yield return ResultImageShake().WaitForCompletion();
        else
            Debug.LogWarning($"[CombatUI] 점수 불일치: UI누계 {allyScore} vs 판정 전투력 {cb.allyPower}");
        
        // 5) 닫기
        Root.SetActive(false);
    }



    // 스냅샷(cb.*Animals) 기반 세팅 — 라이브 타일 스택은 전투 후 같은 턴 병합으로 변해있을 수 있다.
    public void SetUI(CombatEvent cb)
    {
        // 배경 이미지 위치 세팅 (anchoredPosition은 값 타입이라 통째로 대입해야 반영됨)
        left_Img.anchoredPosition  = new Vector2(_backgroundHomeX[0], left_Img.anchoredPosition.y);
        right_Img.anchoredPosition = new Vector2(_backgroundHomeX[1], right_Img.anchoredPosition.y);

        // enemy 그림 세팅 (판정 직전 스냅샷의 대표 동물 기준)
        if (cb.enemyAnimals != null && cb.enemyAnimals.Count > 0)
        {
            var type = cb.enemyAnimals[0].type;
            if (type == AnimalType.Wolf)
                enemy_Img.sprite = data.wolfUISprite;
            else if (type == AnimalType.Thief)
                enemy_Img.sprite = data.thiefUISprite;
            else if (type == AnimalType.Bear)
                enemy_Img.sprite = data.bearUISprite;
        }

        // 전투 결과 UI 세팅
        var img = result_Img.GetComponent<Image>();
        if (img != null) img.sprite = cb.allyWon ? data.winSprite : data.loseSprite;
        if (_allyScoreTmp  != null) _allyScoreTmp.text  = "";
        if (_enemyScoreTmp != null) _enemyScoreTmp.text = "";

        // ui요소 비활성화 (항상 실행)
        foreach (var element in UIElements)
            element.SetActive(false);
    }





    public Sequence BackgroundAppearPlay()
    {
        // VS 아이콘 흔들기
        vsIcon.DOShakePosition(100f, 20).SetLoops(-1);

        left_Img.gameObject.SetActive(true);
        right_Img.gameObject.SetActive(true);

        Sequence bgSeq = DOTween.Sequence();
        // 동시에 양쪽에서 중앙(앵커 기준 x=0)으로 이동
        bgSeq.Append(left_Img.DOAnchorPosX(0f, conflictTime));
        bgSeq.Join(right_Img.DOAnchorPosX(0f, conflictTime));

        // 시퀀스의 "그 순서 지점"에서 실행
        bgSeq.AppendCallback(() => vsIcon.gameObject.SetActive(true));

        bgSeq.Append(vsIcon.DOScale(1.5f, 0.0f));
        bgSeq.Join(vsIcon.DOScale(1.0f, vsScaleTime));
        bgSeq.AppendInterval(bgRestTime);   // 동물 등장 전 휴식
        return bgSeq;
    }




    // 라이브 타일 값 대신 판정 직전 스냅샷(cb.*Confidence)을 표시한다.
    // 모델은 입력 즉시 그 턴의 모든 전투(기세 소모 포함)를 끝내 두므로,
    // 라이브 Confidence를 읽으면 "이미 깎인 값"이 전투 시작 화면에 뜬다.
    public Sequence AinmalsAppearPlay(CombatEvent cb)
    {
        allyGroup.SetActive(true);

        Sequence animalSeq = DOTween.Sequence();


        // 적군 등장 시퀀스: From() = 화면 밖(-readyX)에서 출발해 "현재(원래) 자리"로.
        // 원래 위치를 안 건드리므로 저장/복원 캐시가 필요 없다.
        enemy_Img.gameObject.SetActive(true);
        animalSeq.Append(enemy_Img.rectTransform.DOAnchorPosX(-readyX, animalAppearTime).From());

        // 적 점수: 적이 도착한 시점에 갱신 (시퀀스 콜백 — 작성 시점에 실행되지 않게)
        enemyScoreRect.gameObject.SetActive(true);
        enemyScore = cb.enemyConfidence;   // 판정 직전 기세 스냅샷
        animalSeq.AppendCallback(() => RefreshScore(false, enemyScore));

        // 아군 점수: 전투 1건마다 0에서 다시 누계
        allyScore = 0f;
        allyScoreRect.gameObject.SetActive(true);

        // 아군 등장 시퀀스: 판정 직전 동물 스냅샷(무거운 순)을 돌며 종류→그림 매칭.
        // 라이브 animalStack은 전투 "후" 같은 턴 병합으로 불어나 있을 수 있어 쓰지 않는다.
        // (한 종류는 한 마리 전제. 스택에 없는 동물은 SetUI가 이미 전부 꺼둔 상태)
        int order = 0;
        foreach (var animal in cb.allyAnimals)
        {
            if (!_animalOf.TryGetValue(animal.type, out var rt) || rt == null) continue;

            // 화면 밖(readyX)에서 출발해 원래 자리로 등장 (From — 원위치 캐시 불필요)
            rt.gameObject.SetActive(true);
            animalSeq.Insert(order * stagger, rt.DOAnchorPosX(readyX, animalAppearTime).From());

            // 도착하는 순간 점수가 까딱하며 오르도록 시퀀스에 콜백 삽입
            int weight = animal.weight;
            animalSeq.InsertCallback(order * stagger + animalAppearTime, () =>
            {
                allyScore += weight;
                RefreshScore(true, allyScore);
            });

            order++;
        }

        // 동물 weight 합은 기세와 다를 수 있다(아군이 이전 전투에서 영구 소모를 겪은 경우).
        // 마지막에 판정 직전 기세 스냅샷으로 보정 — 평상시엔 값이 같아 아무 일도 없다.
        int allyConfidence = cb.allyConfidence;
        animalSeq.InsertCallback(order * stagger + animalAppearTime, () =>
        {
            if (!Mathf.Approximately(allyScore, allyConfidence))
            {
                allyScore = allyConfidence;
                RefreshScore(true, allyScore);
            }
        });

        return animalSeq;
    }

    public Sequence ResultImageShake()
    {
        result_Img.gameObject.SetActive(true);
        Sequence resultSeq = DOTween.Sequence();
        resultSeq.Append(result_Img.DOShakePosition(resultShakeTime, resultShakeStrength, fadeOut : false));
        return resultSeq;
    }








    // ============================================= 아이템 ===========================================
    /// <summary>
    /// 아이템 애니메이션과 효과 표현. 판정 시점 스냅샷 리스트를 받는다(라이브 itemStack은 이미 소모됐을 수 있음).
    /// </summary>
    public IEnumerator ShowItems(List<Item> items, bool isEnemy)
    {
        if (items == null) yield break;

        // 항상 음식 먼저
        foreach (Item item in items)
        {
            if (item.type == ItemType.food)
            {
                EatFood(item, isEnemy);
                yield return new WaitForSeconds(interver);
            }
        }

        // 악기는 아군 전용(전투력 계산 규칙과 동일)
        foreach (Item item in items)
        {
            if (item.type == ItemType.Instrument && !isEnemy)
            {
                PlayInstrument(item);
                yield return new WaitForSeconds(interver);
            }
        }
        yield return null;

    }
    // 음식: X는 직선 이동, Y는 "시작→도착 보간 + eatEase 포물선"을 한 트윈에서 합성. 도착 시 소멸.
    public void EatFood(Item food, bool isEnemy = false)
    {
        if (data == null || foodStartPos == null || foodEndPos == null) return;

        var icon = CreateIcon(data.cuachangSprite, foodStartPos);
        icon.transform.localScale *= foodScale;

        var rt = icon.rectTransform;

        // 모든 UI 좌표가 같은 부모 아래 있어 anchoredPosition끼리 바로 비교 가능.
        Vector2 endAnchored = isEnemy ? foodEndPos_enemy.anchoredPosition : foodEndPos.anchoredPosition;

        float startY = rt.anchoredPosition.y;

        // X: 직선 이동 (X만 담당, Y는 안 건드림)
        rt.DOAnchorPosX(endAnchored.x, foodDuration).SetEase(Ease.Linear);

        // Y: 시작→도착 보간에 eatEase 포물선을 더해 한 트윈에서 계산
        //    (X 트윈과 별개로 Y를 동시에 건드리는 트윈이 있으면 서로 덮어써 포물선이 깨진다)
        DOTween.To(() => 0f, t =>
        {
            float y = Mathf.Lerp(startY, endAnchored.y, t) + eatEase.Evaluate(t) * foodJumpPower;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        }, 1f, foodDuration)
        .SetEase(Ease.Linear)
        .OnComplete(() =>
        {
            // TODO: 1.먹는 효과음

            // 2. 텍스트 시각 효과
            Debug.Log($"Food eaten! Weight Bonus: {food.weightBonus}");
            ShowEffectText($"+ {food.weightBonus}", isEnemy ? foodEndPos_enemy : foodEndPos);
            if (isEnemy)
            {
                enemyScore += food.weightBonus;
                RefreshScore(false, enemyScore);
            }
            else
            {
                allyScore += food.weightBonus;
                RefreshScore(true, allyScore);
            }
            
            
            
            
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
        // 모든 UI 좌표가 같은 부모 아래 있어 anchoredPosition끼리 바로 비교 가능.
        Vector2 start = instStartPos.anchoredPosition;
        Vector2 end = instEndPos.anchoredPosition;

        DOTween.To(() => 0f, t =>
        {
            float c = instEase.Evaluate(t);                 // 0=start, 1=end (0→1→0)
            rt.anchoredPosition = Vector2.Lerp(start, end, c);
        }, 1f, InstDuration)
        .SetEase(Ease.Linear)
        .OnComplete(() =>
        {
            // TODO: 1. 연주 효과음
            // 2. 텍스트 시각 효과
            Debug.Log($"Instrument played! Weight Bonus Multiplier: {inst.weightBonusMultiplier}");
            allyScore *= inst.weightBonusMultiplier;
            ShowEffectText($"x {inst.weightBonusMultiplier}", foodEndPos);
            RefreshScore(isAlly: true, value: allyScore);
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


    [SerializeField] GameObject textPrefab;
    public void ShowEffectText(string text, RectTransform endPos)
    {
        GameObject obj = Instantiate(this.textPrefab, endPos);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        var rt = obj.GetComponent<RectTransform>();

        tmp.text = text;
        tmp.DOFade(0f, textDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() => Destroy(obj));

        rt.DOAnchorPosY(textMoveDistance, textDuration)
            .SetRelative()
            .SetEase(Ease.OutQuad);

    }
        
    // =========================== 스코어 갱신 ==============================
    
    // 점수 갱신 + 까딱 연출. 연타되어도 안전(이전 트윈 정리 후 원각도에서 다시 시작).
    public void RefreshScore(bool isAlly, float value)
    {
        var tmp  = isAlly ? _allyScoreTmp  : _enemyScoreTmp;
        var rect = isAlly ? allyScoreRect : enemyScoreRect;
        if (rect == null) return;

        if (tmp != null) tmp.text = value.ToString("0.#");   // 14 → "14", 14.5 → "14.5"

        rect.DOKill();                                // 진행 중인 까딱이 있으면 끊고
        rect.localRotation = Quaternion.identity;     // 원래 각도로 복귀한 뒤
        rect.DOPunchRotation(new Vector3(0f, 0f, scoreTickAngle), scoreTickTime,
                             vibrato: 1, elasticity: 0.5f);   // z축으로 한 번 까딱
    }
}
