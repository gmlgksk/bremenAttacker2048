// 브레멘타격대 - 적/아군 타일이 맞붙었을 때 승패·아이템 소모를 판정한다(순수 C#).
// SlideMerge의 "다른 진영" 분기에서 호출할 예정. 상세 규칙은 추후 채운다(지금은 골격).

public static class CombatResolver
{
    public struct Result
    {
        public Tile winner;        // 살아남는 타일
        public Tile loser;         // 진 타일
        public bool loserRemoved;  // 패자 소멸(1v1) 여부. false면 제자리 잔류(아이템만 소모)
    }

    public static Result Resolve(Tile ally, Tile enemy)
    {
        // 1v1: 아군 자동 패배·소멸
        if (ally.IsSingle && enemy.IsSingle)
            return new Result { winner = enemy, loser = ally, loserRemoved = true };

        // 중첩전: 계수(무게 + 아이템 효과) 비교.
        bool allyWins = ally.CombatPower > enemy.CombatPower;

        // TODO: 전용 UI 비교, 아이템 소모("지면 돌아오되 아이템 전부 소모") 처리
        return new Result
        {
            winner = allyWins ? ally : enemy,
            loser  = allyWins ? enemy : ally,
            loserRemoved = false
        };
    }
}
