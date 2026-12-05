using System.Linq;
using UnityEngine;

public class ArchiveEntries : MonoBehaviour
{
    public GameObject[] archiveEntries;
    public int entriesFilled = 1;
    public int id;
    void Start()
    {
        bool[]a; 
        if(id == 1)
            a = DataManager.GetI()?.meca;
        else
            a = DataManager.GetI()?.diario;
        if (a==null || a.Length < archiveEntries.Length)
        {
            a=new bool[archiveEntries.Length];
            if (DataManager.GetI() != null)
            {  
                if(id == 1)
                    DataManager.GetI().meca = a;
                else
                    DataManager.GetI().diario = a;
            }
        }
        for (int i = 0; i < a.Length; i++)
        {
            if(a[i])
                archiveEntries[i].SetActive(true);
        }
    }

    void Awake()
    {
        for (int i = entriesFilled; i < archiveEntries.Length; i++)
        {
            archiveEntries[i].SetActive(false);
        }
    }

    void Update()
    {
        
    }

    public void FillArchiveEntry(int i)
    {
        if(DataManager.GetI() != null)
        {
            DataManager.GetI().diario[i] = true;
        }
        archiveEntries[i].SetActive(true);
    }

    public void FillMechanicEntry(int i)
    {
        Debug.Log("GAY");
        if(DataManager.GetI() != null)
        {
            DataManager.GetI().meca[i] = true;
        }
        archiveEntries[i].SetActive(true);
    }
}
