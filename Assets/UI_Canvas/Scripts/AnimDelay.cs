using System.Collections;
using UnityEngine;

public class AnimDelay : MonoBehaviour
{
    public Animator animator;
    public float tempoDeDelay;

    public bool inChild;

    private float tempoRestante;
    private Coroutine rotina;
    private bool jaTocou;

    // Marca se a página já foi fechada ao menos uma vez.
    // Persiste entre OnEnable/OnDisable porque o componente não é destruído.
    private bool jaFoiFechada;

    private void Awake()
    {
        if (inChild)
            animator = GetComponentInChildren<Animator>();
        else
            animator = GetComponent<Animator>();

        tempoRestante = tempoDeDelay;
    }

    private void OnEnable()
    {
        if (jaTocou) return;

        // Reabertura: já foi fechada antes -> aparece na hora, delay 0.
        if (jaFoiFechada)
        {
            tempoRestante = 0f;
            jaTocou = true;
            animator.SetTrigger("Play");
            return;
        }

        // Primeira abertura: comportamento normal com delay.
        rotina = StartCoroutine(ContagemComDelay());
    }

    private void OnDisable()
    {
        // Se já foi aberta (OnEnable rodou) e está sendo fechada agora,
        // marca que essa página já foi fechada pelo menos uma vez.
        // Como OnDisable roda antes do componente ser desativado,
        // a flag persiste para o próximo OnEnable.
        if (!jaTocou || rotina != null)
            jaFoiFechada = true;

        if (rotina != null)
        {
            StopCoroutine(rotina);
            rotina = null;
        }
    }

    private IEnumerator ContagemComDelay()
    {
        while (tempoRestante > 0f)
        {
            yield return null;
            tempoRestante -= Time.deltaTime;
        }

        tempoRestante = 0f;
        jaTocou = true;
        rotina = null;
        animator.SetTrigger("Play");
    }
}