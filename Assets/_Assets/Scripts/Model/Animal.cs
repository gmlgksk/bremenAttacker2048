// 브레멘타격대 - 동물 한 마리.
// 스택의 최소 단위. weight는 가산식(브레멘 적층) 기준값.

public class Animal
{
    public AnimalType type;
    public int weight;

    public Animal(AnimalType t, int w = 1)
    {
        type = t;
        weight = w;
    }
}
