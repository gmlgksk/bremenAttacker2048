// 브레멘타격대 - 적/아군 타일이 맞붙었을 때 승패·소모를 판정한다(순수 C#).
// 규칙:
//   ① 판정: CombatPower(악기 배수 포함) 비교. 동점은 적군 승(아군은 초과해야 승리).
//   ② 아이템은 양측 모두 일회성 소모
//   ③ 음식 보너스는 confidence에 영구 편입, 악기는 이번 판정에서만 일시 배수
//   ④ 승자는 패자의 (편입 후) confidence만큼 영구 소모
//   ⑤ 패자는 진영 무관 소멸
// 같은 턴에 전투가 이어지면(SlideMerge가 순차 호출) 이 변화가 누적된 채 다음 판정에 들어간다.

public static class CombatResolver
{
    public struct Result
    {
        public Tile winner;        // 살아남는 타일
        public Tile loser;         // 진 타일
        public bool loserRemoved;  // 현 규칙에선 항상 true(패자 소멸)
    }

    public static Result Resolve(Tile ally, Tile enemy)
    {
        // 1) 판정: 계수(음식+악기 반영) 비교. 자동 패배 규칙 없음.
        //    판정은 아이템 소모 전 상태(itemStack 기반 CombatPower)로 한다.
        bool allyWins = ally.CombatPower > enemy.CombatPower;

        var winner = allyWins ? ally : enemy;
        var loser  = allyWins ? enemy : ally;

        // 2) 음식 보너스 영구 편입 + 아이템 전량 소모 (양측 공통, 승패 무관)
        ConsumeItems(ally);
        ConsumeItems(enemy);

        // 3) 승자는 패자의 (음식 편입 후) confidence만큼 영구 소모
        winner.confidenceDelta -= loser.Confidence;

        return new Result { winner = winner, loser = loser, loserRemoved = true };
    }

    // 음식은 confidenceDelta에 영구 반영하고, 악기는 판정에서 이미 쓰였으므로 그대로 소멸.
    static void ConsumeItems(Tile t)
    {
        foreach (var it in t.itemStack)
            if (it.type == ItemType.food)
                t.confidenceDelta += it.weightBonus;
        t.itemStack.Clear();
    }
}
