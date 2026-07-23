using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "DialogueSequence", menuName = "Dialogue/Dialogue Sequence")]
public class DialogueSequenceSO : ScriptableObject
{
    [SerializeField] public List<DialogueLine> dialogueLines;
}
