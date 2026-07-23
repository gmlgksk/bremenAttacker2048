using UnityEngine;
using UnityEngine.SceneManagement;

// 브레멘타격대 - 타이틀 화면 UI. 새 게임/이어하기/게임 종료 버튼 3개를 처리한다.
// 각 함수는 Button.OnClick()에 직접 연결한다(인스펙터에서 연결, 여기선 Button 참조를 들지 않음).
public class TitleUI : MonoBehaviour
{
    const string MapScene = "Map";

    // 새 게임: 저장된 진행 상황을 전부 지우고 맵으로 진입.
    // 저장 관련 키만 따로 관리하지 않고 PlayerPrefs 전체를 지운다 —
    // 이 프로젝트에 저장 목적 외의 PlayerPrefs 키(설정값 등)가 아직 없기 때문.
    public void OnClickNewGame()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        SceneManager.LoadScene(MapScene);
    }

    // 이어하기: 저장된 PlayerPrefs를 그대로 두고 맵으로 진입.
    // 최초 실행이라 저장이 없어도 Map.Awake()가 초기값을 세팅하므로 문제 없다.
    public void OnClickLoadGame()
    {
        SceneManager.LoadScene(MapScene);
    }

    // 게임 종료: 에디터에서는 플레이 모드를 멈추고, 빌드에서는 애플리케이션을 종료한다.
    public void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
