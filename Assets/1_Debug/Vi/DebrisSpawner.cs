using System.ComponentModel;
using UnityEngine;

public class DebrisSpawner : MonoBehaviour
{
    private Transform rockDebris;
    private Rigidbody rockDebrisRB;
    [HideInInspector] public float size = 1;
    [Description("sizeRange não pode ser maior que size. Ele varia tanto positivamente quanto negativamente")]
    [HideInInspector] public float sizeRange = 1;
    [HideInInspector] public float speed = 1;
    [Description("speedRange não pode ser maior que speed. Ele varia tanto positivamente quanto negativamente")]
    [HideInInspector] public float speedRange = 1;
    
    private ShadowEffect shadowEffect;
    private ParticleSystem trail;
    [Header("Tear Audio")]
    [SerializeField] private AudioSource fallingAudio;
    void Start()
    {
        
        rockDebris = transform.GetChild(0);
        rockDebrisRB = rockDebris.GetComponent<Rigidbody>();
        if (fallingAudio == null)
        {
            fallingAudio = rockDebris.GetComponent<AudioSource>();
        }
        rockDebris.gameObject.SetActive(false);

        shadowEffect = rockDebris.transform.GetChild(0).GetComponent<ShadowEffect>();
    }

    public void Drop(float startHeight, bool randomize)
    {
        rockDebrisRB.linearVelocity = Vector3.zero;
        rockDebris.gameObject.SetActive(false);
        rockDebris.localPosition = new Vector3(0, 0, 0);
        rockDebris.gameObject.SetActive(true);
        shadowEffect.StartDrop(startHeight);

        if (randomize)
        {
            float randomSize = Random.Range(size - sizeRange, size + sizeRange);
            float randomSpeed = Mathf.Max(Random.Range(speed - speedRange, speed + speedRange) * 100, 100);
            rockDebrisRB.AddForce(Vector3.down * randomSpeed, ForceMode.Acceleration);
            rockDebris.localScale = Vector3.one * randomSize;
        }

        else
        {
            rockDebrisRB.AddForce(Vector3.down * speed, ForceMode.Acceleration);
            rockDebris.localScale = Vector3.one * size;
        }

        rockDebris.gameObject.SetActive(true);
        if (fallingAudio != null)
        {
            fallingAudio.Stop();
            fallingAudio.Play();
        }
    }

}
