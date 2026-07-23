using System;
using UnityEngine;

// 대사 한 줄. 순수 직렬화 클래스 — MonoBehaviour를 상속하면 "참조 슬롯"으로 직렬화되어
// SO 인스펙터에서 내용을 인라인 편집할 수 없다. (에셋은 씬 컴포넌트를 참조하지도 못함)
[Serializable]
public class DialogueLine
{
    public AnimalType speaker;
    [TextArea(3, 10)]
    public string dialogueText;
}
