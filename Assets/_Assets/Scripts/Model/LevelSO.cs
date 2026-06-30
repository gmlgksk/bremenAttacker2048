using UnityEngine;
[CreateAssetMenu(fileName = "level - ", menuName = "Level Design")]
public class LevelSO : ScriptableObject
{
    [SerializeField] public const int size = 4;
    [SerializeField] public int[][] coord = new int[size][];
}
