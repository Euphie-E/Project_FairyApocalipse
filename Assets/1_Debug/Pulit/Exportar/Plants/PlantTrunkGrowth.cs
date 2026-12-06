
using UnityEngine;

public class PlantTrunkGrowth : MonoBehaviour
{
    [Header("Tronco")]
    [SerializeField] private MeshRenderer troncoRenderer;

    [Header("Crescimento")]
    [Min(0.1f)]
    public float duracao = 5f;

    public AnimationCurve curvaCrescimento =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    public bool iniciarAutomaticamente = true;

    [Header("Rotacao")]
    public Transform rotacaoPivot;



    [Tooltip("Rotacao adicional no inicio do crescimento")]
    public Vector3 rotacaoInicial =
        new Vector3(0f, 60f, 10f);

    public AnimationCurve curvaRotacao =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Minimapa")]
    [SerializeField] private GameObject arvoreMinimap;

    private Quaternion rotacaoFinal;

    private MaterialPropertyBlock propriedades;

    private static readonly int GrowthHeight =
        Shader.PropertyToID("_GrowthHeight");

    private static readonly int GrowthAxis =
        Shader.PropertyToID("_GrowthAxis");

    private static readonly int EnableGrowth =
        Shader.PropertyToID("_EnableGrowth");

    private Vector3 eixoCrescimento = Vector3.up;

    public float ProgressoCrescimento { get; private set; }

    private float alturaMinima;
    private float alturaMaxima;
    private float tempo;

    private bool crescendo;

  

    private void Awake()
    {
        if (troncoRenderer == null)
            troncoRenderer =
                GetComponentInChildren<MeshRenderer>();

        if (troncoRenderer == null)
        {
            Debug.LogError("Tronco nao encontrado!", this);
            enabled = false;
            return;
        }

        MeshFilter filtro =
            troncoRenderer.GetComponent<MeshFilter>();

        if (filtro == null || filtro.sharedMesh == null)
        {
            Debug.LogError("Mesh do tronco nao encontrada!", this);
            enabled = false;
            return;
        }

        if (arvoreMinimap != null)
        {
            arvoreMinimap.SetActive(false);
        }

        Bounds bounds = filtro.sharedMesh.bounds;

        // Le o eixo diretamente do material,
        // respeitando direcoes positivas e negativas.
        Material material = troncoRenderer.sharedMaterial;

        if (material != null && material.HasProperty(GrowthAxis))
        {
            Vector4 eixo = material.GetVector(GrowthAxis);

            Vector3 direcao = new Vector3(
                eixo.x,
                eixo.y,
                eixo.z
            );

            if (direcao.sqrMagnitude > 0.000001f)
                eixoCrescimento = direcao.normalized;
            else
                eixoCrescimento = Vector3.up;
        }

        // Calcula os limites corretamente,
        // inclusive em eixos negativos e diagonais.
        Vector3 extensoes = bounds.extents;

        float centroProjetado = Vector3.Dot(
            bounds.center,
            eixoCrescimento
        );

        float raioProjetado =
            Mathf.Abs(eixoCrescimento.x) * extensoes.x +
            Mathf.Abs(eixoCrescimento.y) * extensoes.y +
            Mathf.Abs(eixoCrescimento.z) * extensoes.z;

        alturaMinima = centroProjetado - raioProjetado - 0.01f;
        alturaMaxima = centroProjetado + raioProjetado + 0.01f;

        propriedades = new MaterialPropertyBlock();

        if (rotacaoPivot != null)
            rotacaoFinal = rotacaoPivot.localRotation;

        float progressoInicial =
            iniciarAutomaticamente ? 0f : 1f;

        DefinirCrescimento(progressoInicial);
        AplicarRotacao(progressoInicial);
    }

    private void OnEnable()
    {
        if (iniciarAutomaticamente)
            IniciarCrescimento();
    }

    private void Update()
    {
        if (!crescendo)
            return;

        tempo += Time.deltaTime;

        float progresso = Mathf.Clamp01(
            tempo / Mathf.Max(0.1f, duracao)
        );

        float crescimento = Mathf.Clamp01(
            curvaCrescimento.Evaluate(progresso)
        );

        DefinirCrescimento(crescimento);
        AplicarRotacao(progresso);

        if (progresso >= 1f)
        {
            crescendo = false;

            DefinirCrescimento(1f);
            AplicarRotacao(1f);

            if (arvoreMinimap != null)
            {
                arvoreMinimap.SetActive(true);
            }
        }

        
    }

    [ContextMenu("Reiniciar Crescimento")]
    public void IniciarCrescimento()
    {
        if (!Application.isPlaying ||
            propriedades == null ||
            troncoRenderer == null)
            return;

        tempo = 0f;
        crescendo = true;

        DefinirCrescimento(0f);
        AplicarRotacao(0f);

        GCamarada.AudioManager.I?.PlayClip("Folha");
    }

    public void DefinirCrescimento(float valor)
    {
        if (troncoRenderer == null ||
            propriedades == null)
            return;

        valor = Mathf.Clamp01(valor);
        ProgressoCrescimento = valor;

        float altura = Mathf.Lerp(
            alturaMinima,
            alturaMaxima,
            valor
        );

        // Preserva outras propriedades do Renderer.
        troncoRenderer.GetPropertyBlock(propriedades);

        propriedades.SetFloat(
            GrowthHeight,
            altura
        );

        propriedades.SetFloat(
            EnableGrowth,
            1f
        );

        propriedades.SetVector(
            GrowthAxis,
            eixoCrescimento
        );

        troncoRenderer.SetPropertyBlock(propriedades);
    }

    private void AplicarRotacao(float progresso)
    {
        if (rotacaoPivot == null)
            return;

        float valor = Mathf.Clamp01(
            curvaRotacao.Evaluate(progresso)
        );

        Vector3 rotacaoRestante =
            rotacaoInicial * (1f - valor);

        rotacaoPivot.localRotation =
            rotacaoFinal *
            Quaternion.Euler(rotacaoRestante);
    }
}
