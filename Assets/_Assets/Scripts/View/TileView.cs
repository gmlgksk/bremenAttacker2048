using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

// 브레멘타격대 - 타일 한 칸의 시각 표현.
// 모델의 Tile을 받아 무게/진영/벽/충돌을 화면에 반영한다.
// 매 턴 재생성되므로 상태를 들고 있지 않는다(순간 바인딩).

public class TileView : MonoBehaviour
{
    [SerializeField] public TextMeshPro label;     // 무게 표시(선택), 월드 스페이스라 UGUI가 아닌 TextMeshPro 사용
    [SerializeField] public SpriteRenderer body;   // 맨 아래(가장 무거운) 동물 / 벽 / 아이템
    [SerializeField] public TileSO content;   // Animal/Item/Wall SO 중 하나 (다형 참조)
    [SerializeField] float stackYOffset = 0.25f;   // 위로 쌓이는 한 칸 높이
    [SerializeField] float stackRiseDuration = 0.12f; // 올라오는 연출 시간
    [SerializeField] AnimationCurve stackRiseEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // 상승 곡선(그래프로 조절)
    [SerializeField] float defeatDuration = 0.2f;  // 퇴장(패배) 연출 시간
    [SerializeField] public Tile tile;
    // 추가 동물(animalStack[1..]) 스프라이트. 아래→위 = 무거움→가벼움 순.
    readonly List<SpriteRenderer> _stack = new List<SpriteRenderer>();

    public Tile CreateTileToModel() => content != null ? content.CreateTile() : null;

    // designOverride: 레벨 디자인 시 해당 인스턴스에 지정한 스프라이트(벽 전용).
    // 지정돼 있으면 SpriteDatabase보다 우선한다 — 씬에서 고른 모양을 그대로 반영하기 위함.
    public void SpriteBind(Tile tile, SpriteDatabase data, Sprite designOverride = null)
    {
        if (tile == null) return;
        this.tile = tile;
        // 동물 타일: 기세. 파괴 가능 벽: 내구도. 그 외(아이템/파괴불가 벽)엔 표시 안 함.
        if (label != null)
        {
            if (tile.HasAnimal) label.text = tile.Confidence.ToString();
            else if (tile.IsBreakableWall) label.text = tile.originWeight.ToString();
            else label.text = "";
        }

        if (body == null) return;

        // 벽: 디자인 시 지정한 스프라이트 우선, 없으면 DB 기본값.
        if (tile.isWall)
        {
            body.sprite = designOverride != null ? designOverride : data.rockSprite;
            ClearStack();
            return;
        }
        // 아이템 전용 (동물 없음): body = 맨 아래, itemStack[1..]는 위로 스택
        if (tile.IsItemOnly)
        {
            body.sprite = ItemSpriteFor(tile.itemStack[0].type, data);
            RebuildStack(tile.itemStack.Count - 1,
                         i => ItemSpriteFor(tile.itemStack[i + 1].type, data));
            return;
        }
        // 동물 없음
        if (!tile.HasAnimal)
        {
            body.sprite = null;
            ClearStack();
            return;
        }
        // 동물: body = 맨 아래(가장 무거움), animalStack[1..]는 위로 스택
        body.sprite = SpriteFor(tile.animalStack[0].type, data);
        RebuildStack(tile.animalStack.Count - 1,
                     i => SpriteFor(tile.animalStack[i + 1].type, data));
    }

    // 동물 타입 → 스프라이트 (body와 스택이 공유)
    Sprite SpriteFor(AnimalType type, SpriteDatabase data)
    {
        switch (type)
        {
            case AnimalType.Donkey:  return data.dongkySprite;
            case AnimalType.Dog:     return data.dogSprite;
            case AnimalType.Cat:     return data.catSprite;
            case AnimalType.Rooster: return data.roosterSprite;
            case AnimalType.Wolf:    return data.wolfSprite;
            case AnimalType.Bear:    return data.bearSprite;
            case AnimalType.Thief:   return data.thiefSprite;
            default:                 return null;
        }
    }

    // 아이템 타입 → 스프라이트
    Sprite ItemSpriteFor(ItemType type, SpriteDatabase data)
    {
        switch (type)
        {
            case ItemType.food:       return data.cuachangSprite;
            case ItemType.Instrument: return data.instrumentSprite;
            default:                  return null;
        }
    }

    // 본체(0번) 위로 extraCount개를 자식 스프라이트로 reconcile.
    // 각 슬롯 스프라이트는 spriteAt(i). 증가→올라오는 연출, 감소→위에서 제거.
    void RebuildStack(int extraCount, System.Func<int, Sprite> spriteAt)
    {
        int extra = Mathf.Max(0, extraCount);
        int oldCount = _stack.Count;

        // 줄이기: 위(리스트 끝)부터 제거 (전투로 스택이 줄 때)
        while (_stack.Count > extra)
        {
            int top = _stack.Count - 1;
            var sr = _stack[top];
            _stack.RemoveAt(top);
            if (sr != null) Destroy(sr.gameObject);   // TODO: PlayPop 연출 후 제거
        }
        // 늘리기
        while (_stack.Count < extra)
            _stack.Add(CreateStackElement());

        // 스프라이트 / 정렬(위가 앞) / 위치
        int baseOrder = body.sortingOrder;
        for (int i = 0; i < _stack.Count; i++)
        {
            var sr = _stack[i];
            sr.sprite = spriteAt(i);
            sr.sortingOrder = baseOrder + (i + 1);          // 위일수록 앞

            Vector3 target = new Vector3(0f, (i + 1) * stackYOffset, 0f);
            if (i >= oldCount)
                RiseIn(sr.transform, target);                 // 새로 쌓인 것: 올라오는 연출
            else
                sr.transform.localPosition = target;          // 기존: 즉시 자리
        }
    }

    SpriteRenderer CreateStackElement()
    {
        var go = new GameObject("StackAnimal");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        return go.AddComponent<SpriteRenderer>();
    }

    void ClearStack()
    {
        for (int i = _stack.Count - 1; i >= 0; i--)
            if (_stack[i] != null) Destroy(_stack[i].gameObject);
        _stack.Clear();
    }

    // 본체 위치에서 목적 슬롯으로 올라오는 DOTween 연출. stackRiseEase로 곡선 조절.
    void RiseIn(Transform t, Vector3 target)
    {
        t.localPosition = Vector3.zero;
        t.DOKill();
        t.DOLocalMove(target, stackRiseDuration).SetEase(stackRiseEase);
    }

    // ── 애니메이션 자리(골격). 상세 연출은 추후 ──

    // 목적지로 DOTween 이동. ease(AnimationCurve)로 이동 방식을 그래프로 조절.
    public IEnumerator MoveTo(Vector3 target, float duration, AnimationCurve ease)
    {
        if (duration <= 0f)
        {
            transform.localPosition = target;
            yield break;
        }

        transform.DOKill();   // 이전 이동 트윈이 남아있으면 정리
        yield return transform.DOLocalMove(target, duration)
                               .SetEase(ease)
                               .WaitForCompletion();
        
        yield return null;
    }

    public void PlaySettle()    { /* TODO: 이동 완료 공통 연출 */ }
    public void PlayCollision() { /* TODO: 충돌 연출 */ }

    // 패배 퇴장 연출. 끝나면 호출측이 Destroy.
    public IEnumerator PlayDefeat()
    {
        transform.DOKill();
        yield return transform.DOScale(Vector3.zero, defeatDuration)
                               .SetEase(Ease.InBack)
                               .WaitForCompletion();
    }

    
}
