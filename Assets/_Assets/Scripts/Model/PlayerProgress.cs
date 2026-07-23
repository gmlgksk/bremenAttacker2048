using UnityEngine;

// 브레멘타격대 - 진행 상황 저장 (PlayerPrefs 래퍼).
// 저장 데이터는 "스테이지 클리어 여부" 하나로 단일화한다.
// 맵 마커의 현재 위치 같은 파생 정보는 저장하지 않고 클리어 키 스캔으로 유도한다.
// (전투 씬: SetStageCleared / 맵 씬: IsStageCleared·CurrentStage / 타이틀: ResetAll)

public static class PlayerProgress
{
    const string ClearKeyPrefix = "StageClear_";
    const string DialogueKeyPrefix = "DialoguePlayed_";

    static string ClearKey(int stageId) => ClearKeyPrefix + stageId;
    static string DialogueKey(int nodeId) => DialogueKeyPrefix + nodeId;

    // 스테이지 클리어 기록. (Next 버튼에서 호출)
    public static void SetStageCleared(int stageId)
    {
        PlayerPrefs.SetInt(ClearKey(stageId), 1);
        PlayerPrefs.Save();
    }

    // 맵 노드가 자기 클리어 여부를 읽을 때 사용.
    public static bool IsStageCleared(int stageId) =>
        PlayerPrefs.GetInt(ClearKey(stageId), 0) == 1;

    // 현재 진행 위치 = 0번부터 스캔해 처음 나오는 미클리어 스테이지.
    // 맵 마커를 어느 노드에 둘지 이걸로 정한다. 전부 클리어면 마지막 스테이지.
    public static int CurrentStage(int stageCount)
    {
        for (int i = 0; i < stageCount; i++)
            if (!IsStageCleared(i)) return i;
        return stageCount - 1;
    }

    // 클리어한 스테이지 개수(0번부터 연속 클리어라는 전제). 맵 노드의 open/clear 임계값으로 쓴다.
    // CurrentStage()와 달리 전부 클리어했을 때 stageCount까지 정상적으로 도달한다(마지막 노드도 클리어로 표시).
    public static int ClearedCount(int stageCount)
    {
        int count = 0;
        for (int i = 0; i < stageCount; i++)
        {
            if (!IsStageCleared(i)) break;
            count++;
        }
        return count;
    }

    // 노드 도착 대사가 재생됐는지 기록/조회. (대사 시작 시점에 마킹)
    public static void MarkDialoguePlayed(int nodeId)
    {
        PlayerPrefs.SetInt(DialogueKey(nodeId), 1);
        PlayerPrefs.Save();
    }

    public static bool IsDialoguePlayed(int nodeId) =>
        PlayerPrefs.GetInt(DialogueKey(nodeId), 0) == 1;

    // 진행 전체 초기화 (새 게임 시작 등).
    public static void ResetAll(int stageCount)
    {
        for (int i = 0; i < stageCount; i++)
        {
            PlayerPrefs.DeleteKey(ClearKey(i));
            PlayerPrefs.DeleteKey(DialogueKey(i));
        }
        PlayerPrefs.Save();
    }
}
