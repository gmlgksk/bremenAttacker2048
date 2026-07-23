using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
// UI에 달 스크립트.
// 대본을 재생하는 총괄인데 노드마다 시퀀스를 어떻게 달리 할까.
/// map.cs 에서 현재 노드를 확인할 수 있으니 map에서 currentIndex를 인자로 컨트롤러의 함수를 호출.
public class DialogueController : MonoBehaviour
{
    public DialogueSequenceSO[] dialogueSequences;  // 시퀀스들 배치.
    public int curSeqIndex;
    public Map map;

    private List<DialogueLine> dialogueLines;
    private int curLineIndex = 0;
    private int nextLineIndex = 0;
    public string curText{ get; private set; }
    public AnimalType curSpeaker{ get; private set; }
    public List<AnimalType> curSeqActors;

    [Space]
    [Header("위치 정보")]
    public GameObject dialogueUI;
    public TextMeshProUGUI DialogueText;
    public RectTransform dialogueBox;
    public RectTransform dialogueBoxTail;

    public RectTransform donkeyPosition;
    public RectTransform catPosition;
    public RectTransform dogPosition;
    public RectTransform roosterPosition;

    private Dictionary<AnimalType, Transform> portraitPosBy;

    private Coroutine TextCoroutine;
    private bool isTyping;   // 현재 한 글자씩 타이핑 중인지

    private void Awake()
    {
        SetDictionary();
        SetDialogueInfo();
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            RunDialogue(curSeqIndex);
    }
    private void SetDictionary()
    {
        portraitPosBy = new Dictionary<AnimalType, Transform>
        {
            { AnimalType.Donkey, donkeyPosition },
            { AnimalType.Cat, catPosition },
            { AnimalType.Dog, dogPosition },
            { AnimalType.Rooster, roosterPosition }
        };
    }
    private void SetDialogueInfo()
    {
        curLineIndex = 0;
        nextLineIndex = 0;
        DialogueText.text = "";
        dialogueBoxTail.gameObject.SetActive(false);
        dialogueUI.SetActive(false);

        donkeyPosition.gameObject.SetActive(false);
        catPosition.gameObject.SetActive(false);
        dogPosition.gameObject.SetActive(false);
        roosterPosition.gameObject.SetActive(false);

    }
    /// <summary>
    /// 현재 시퀀스에서 대사목록, 현재대사, 현재발화자, 전체 배우들 가져오기
    /// </summary>
    

    private void SetCurSequence()
    {

        dialogueLines = dialogueSequences[curSeqIndex].dialogueLines;
        foreach (DialogueLine line in dialogueLines)
        {
            if (!curSeqActors.Contains(line.speaker))
                curSeqActors.Add(line.speaker);
        }

        foreach (AnimalType actor in curSeqActors)
        {
           if( portraitPosBy.ContainsKey(actor))
            {
                portraitPosBy[actor].gameObject.SetActive(true);
            }
        }

        dialogueBoxTail.gameObject.SetActive(true);
        dialogueUI.SetActive(true);
    }

    /// <summary>
    /// 외부호출용 함수
    /// </summary>
    public void RunDialogue(int seqNum)
    {
        // 타이핑 중이면 이번 입력은 '현재 줄 즉시 완성'으로 처리(다음 줄로 넘기지 않음)
        if (isTyping)
        {
            if (TextCoroutine != null) StopCoroutine(TextCoroutine);
            TextCoroutine = null;
            DialogueText.text = curText;
            isTyping = false;
            return;
        }

        // 타이핑이 끝난 상태에서 눌렀을 때만 시작/다음 줄로 진행
        if (nextLineIndex == 0)
            StartSequence(seqNum);
        else
            NextLine();
    }

    [ContextMenu("대화 테스트")]
    public void DialogueTest() => RunDialogue(0);




    public void StartSequence(int seqNum)
    {
        PlayerProgress.MarkDialoguePlayed(seqNum);   // 플래그라 중복 호출돼도 안전(멱등)

        curSeqIndex = seqNum;
        SetCurSequence();

        if (dialogueLines == null) return;

        nextLineIndex = 1;
        curLineIndex = 0;

        UpdateCurDialogue();
        PlayDialogue();
    }

    public void NextLine()
    {
        if (dialogueLines == null) return;

        curLineIndex++;
        nextLineIndex++;
        if (curLineIndex < dialogueLines.Count)
        {
            portraitPosBy[curSpeaker].DOKill(); // 이전 발화자 애니메이션 종료
            UpdateCurDialogue();
        }
        else
        {
            // 대화 시퀀스 종료
            curText = "";
            curSpeaker = AnimalType.None;
            curLineIndex = 0;
            nextLineIndex = 0;
            dialogueBoxTail.gameObject.SetActive(false);
            // 대사 재생 기록은 StartSequence(도착 시점)에서 PlayerProgress.MarkDialoguePlayed로 이미 남겼다.
            map.OnDialogueEnd(); // 맵에 대화 끝 전달.
            dialogueUI.SetActive(false);
            return;
        }

        PlayDialogue();
    }
    private void PlayDialogue()
    {
        DialogueText.text = "";
        Transform speaker = portraitPosBy[curSpeaker];
        // 말풍선 꼬리 길이랑 회전 조정
        float tailLength = (speaker.position - dialogueBox.position).magnitude * 0.8f;
        Vector3 tailRot = speaker.position - dialogueBox.position;
        // 발화자 애니메이션
        portraitPosBy[curSpeaker].DOShakePosition(duration: 100f, strength: 5f, vibrato: 5);

        dialogueBoxTail.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tailLength);
        dialogueBoxTail.up = tailRot;

        // 말풍선 텍스트(타자기) 시작. 핸들을 저장해 두면 정지 지점이 명확해짐.
        TextCoroutine = StartCoroutine(PrecedualText());
    }

    private IEnumerator PrecedualText()
    {
        isTyping = true;
        char[] words = curText.ToCharArray();
        for (int i = 0; i < words.Length; i++)
        {
            DialogueText.text += words[i];
            yield return new WaitForSeconds(0.05f);
        }
        isTyping = false;
        TextCoroutine = null;   // 자연 완료 시 핸들 정리
    }
    public void UpdateCurDialogue()
    {
        curText = dialogueLines[curLineIndex].dialogueText;
        curSpeaker = dialogueLines[curLineIndex].speaker;
        foreach (var acter in curSeqActors)
        {
            if (curSpeaker != acter)
                portraitPosBy[acter].GetComponent<Image>().color = Color.gray;
            else
                portraitPosBy[acter].GetComponent<Image>().color = Color.white;
        }
    }
}
