using UnityEngine;

[CreateAssetMenu(fileName = "CreditsData", menuName = "Scriptable Objects/CreditsData")]
public class CreditsData : ScriptableObject
{
    public Sprite image, logo;
    [TextArea (3,10)] public string texto;
    public string name;
}
