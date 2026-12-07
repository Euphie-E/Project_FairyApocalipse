using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class EartquakeController : MonoBehaviour
{
    private DebrisSpawner[] spawners;
    private Transform player;

    [SerializeField] private int debrisQuantity = 3;
    [SerializeField] private bool autoEarthquake = false;

    [SerializeField] private float earthquakeInterval = 5;
    [SerializeField] private bool randomize = false;

    private float earthquakeTimer;

    [Header("Spawn Position")]
    [SerializeField] private float height = 25;
    [SerializeField] private float range = 5;

    [Header("Debris Properties")]
    [SerializeField] private float size = 2;
    [SerializeField] private float sizeRange = 1;
    [SerializeField] private float speed = 2;
    [SerializeField] private float speedRange = 1;

    // NOVO — AUDIO
    [Header("Frog Audio")]
    [SerializeField] private FrogAudioController frogAudio;

    [Header("Attack Preparation")]
    [Min(0f)]
    [SerializeField] private float cryWarningDuration = 0.5f;

    [Min(0f)]
    [SerializeField] private float rainWarningDuration = 1.5f;

    private Coroutine attackRoutine;

    void Start()
    {
        player = PlayerInput.Instance.transform;

        earthquakeTimer = earthquakeInterval;

        spawners = new DebrisSpawner[transform.childCount];

        for (int i = 0; i < transform.childCount; i++)
        {
            spawners[i] = transform.GetChild(i)
                .GetComponent<DebrisSpawner>();
        }

        if (frogAudio == null)
        {
            frogAudio =
                GetComponentInParent<FrogAudioController>();
        }

        PlayerInput.Instance.AddAction(TestEarthquake, 7);
    }

    void Update()
    {
        HandleAutoEarthquake();
    }

    private void HandleAutoEarthquake()
    {
        if (autoEarthquake)
        {
            earthquakeTimer -= Time.deltaTime;

            if (earthquakeTimer <= 0 &&
                attackRoutine == null)
            {
                StartEarthquake(true);
            }
        }
    }

    public void StartAutoEarthquakes()
    {
        autoEarthquake = true;
        earthquakeTimer = earthquakeInterval;
    }

    public void StopEarthquakes()
    {
        autoEarthquake = false;
        earthquakeTimer = earthquakeInterval;
    }

    // INICIO DO ATAQUE

    public void StartEarthquake(bool resetTimer)
    {
        if (!isActiveAndEnabled ||
            spawners == null ||
            player == null ||
            attackRoutine != null)
            return;

        if (resetTimer)
        {
            earthquakeTimer = earthquakeInterval;
        }

        attackRoutine = StartCoroutine(AttackPreparation());
    }

    // PREPARACAO DO ATAQUE

    private IEnumerator AttackPreparation()
    {
        // 1. Choro do sapo
        frogAudio?.PlayCry();

        yield return new WaitForSeconds(cryWarningDuration);

        // 2. Chuva de aviso
        frogAudio?.StartRain();

        yield return new WaitForSeconds(rainWarningDuration);

        // 3. Encerra a chuva
        frogAudio?.StopRain();

        // 4. Dispara as lagrimas
        DropTears();

        attackRoutine = null;
    }

    // LOGICA ORIGINAL DAS LAGRIMAS

    private void DropTears()
    {
        int quantity = Mathf.Min(
            debrisQuantity,
            spawners.Length
        );

        for (int i = 0; i < quantity; i++)
        {
            if (spawners[i] == null)
                continue;

            float x = player.position.x +
                UnityEngine.Random.Range(-range, range);

            float y = player.position.y + height;

            float z = player.position.z +
                UnityEngine.Random.Range(-range, range);

            Vector3 newPosition = new Vector3(x, y, z);

            spawners[i].speed = speed;
            spawners[i].speedRange = speedRange;
            spawners[i].size = size;
            spawners[i].sizeRange = sizeRange;

            spawners[i].transform.position = newPosition;

            spawners[i].Drop(height, randomize);
        }
    }

    public void CancelPendingEarthquake()
    {
        if (attackRoutine == null)
            return;

        StopCoroutine(attackRoutine);
        attackRoutine = null;

        frogAudio?.StopRain();
    }

    private void OnDisable()
    {
        CancelPendingEarthquake();
    }

    public void TestEarthquake(InputAction.CallbackContext ctx)
    {
        StartEarthquake(false);
    }
}