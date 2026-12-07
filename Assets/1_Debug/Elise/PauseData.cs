using UnityEngine;
using UnityEngine.UI;

public class PauseData : MonoBehaviour
{
    public Slider[] sliders; 
    public float[] floats;
    void Start()
    {
        float[] a = DataManager.GetI()?.floats;
        if(a != null && a.Length == sliders.Length)
            for (int c = 0; c < a.Length; c++)
            {
                sliders[c].maxValue = 100;
                sliders[c].minValue = 0;
                sliders[c].SetValueWithoutNotify(a[c]);
            }
        floats = new float[sliders.Length];
        for (int c = 0; c < a.Length; c++)
        {
            floats[c] = sliders[c].value;
        }
        sliders[0].onValueChanged.AddListener(delegate {ValueChangeCheck (0,sliders[0]);});
        sliders[1].onValueChanged.AddListener(delegate {ValueChangeCheck (1,sliders[1]);});
        sliders[2].onValueChanged.AddListener(delegate {ValueChangeCheck (2,sliders[2]);});
        sliders[3].onValueChanged.AddListener(delegate {ValueChangeCheck (3,sliders[3]);});
        sliders[4].onValueChanged.AddListener(delegate {ValueChangeCheck (4,sliders[4]);});
    }
    void ValueChangeCheck(int i,Slider s)
    {
        floats[i] = s.value;
        if(DataManager.GetI())
            DataManager.GetI().floats = floats;
    }
}
