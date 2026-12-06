using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1100)]
public class MinimapObjective : MonoBehaviour
{
    public enum LinhaTemporalObjetivo
    {
        AutomaticoPorHierarquia = 0,
        Comum = 1,
        Passado = 2,
        Futuro = 3
    }

    [Header("Referencias")]
    [SerializeField] private MinimapController controller;
    [SerializeField] private Transform jogador;
    [SerializeField] private Camera cameraMinimapa;
    [SerializeField] private RectTransform interfaceMinimapa;

    [Header("Configuracoes do Grupo")]
    [SerializeField] private bool objetivoAtivo = true;

    [SerializeField] private bool usarCorDoMaterial = true;
    [SerializeField] private Color corObjetivo = Color.yellow;

    [SerializeField] private string referenciaCorMaterial = "_CorBase";

    [Min(0.1f)]
    [SerializeField] private float alcanceMaximo = 50f;

    [Header("Linha Temporal")]
    [SerializeField]
    private LinhaTemporalObjetivo linhaTemporal =
        LinhaTemporalObjetivo.AutomaticoPorHierarquia;

    [Header("Indicadores de Borda")]
    [SerializeField] private bool mostrarIndicadorBorda = true;

    [Min(1f)]
    [SerializeField] private float tamanhoIndicador = 12f;

    [Min(0f)]
    [SerializeField] private float margemBorda = 20f;


    private class Objetivo
    {
        public Renderer renderer;
        public Image indicador;
        public LinhaTemporalObjetivo epocaHierarquia;

        public int propriedadeSobrescrita = -1;
    }


    private readonly List<Objetivo> objetivos =
        new List<Objetivo>();

    private MaterialPropertyBlock bloco;

    private Color ultimaCor;
    private bool ultimoUsarCorDoMaterial;
    private string ultimaReferencia;
    private bool corInicializada;

    private static readonly int CorObjetivoID =
        Shader.PropertyToID("_CorObjetivo");

    private static readonly int CorBaseID =
        Shader.PropertyToID("_CorBase");

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorID =
        Shader.PropertyToID("_Color");


    private void Awake()
    {
        bloco = new MaterialPropertyBlock();
        ResolverReferencias();
        RefreshRenderers();
        if (controller == null)
            Debug.LogWarning("MinimapObjective: associe o MinimapController para filtrar objetivos temporais.", this);
    }


    private void ResolverReferencias()
    {
        if (controller == null)
            controller = GetComponentInParent<MinimapController>(true);

        if (controller == null) return;
        if (jogador == null) jogador = controller.Jogador;
        if (cameraMinimapa == null) cameraMinimapa = controller.CameraMinimapa;
        if (interfaceMinimapa == null) interfaceMinimapa = controller.InterfaceMinimapa;
    }

    // A epoca automatica e calculada ao montar o cache, nao a cada frame.
    private LinhaTemporalObjetivo IdentificarEpoca(Transform alvo)
    {
        Transform limite = controller != null ? controller.transform : transform;
        for (Transform t = alvo; t != null; t = t.parent)
        {
            if (t == limite && t != transform) break;
            string nome = t.name;
            if (string.Equals(nome, "Past", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(nome, "Passado", System.StringComparison.OrdinalIgnoreCase))
                return LinhaTemporalObjetivo.Passado;
            if (string.Equals(nome, "Future", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(nome, "Futuro", System.StringComparison.OrdinalIgnoreCase))
                return LinhaTemporalObjetivo.Futuro;
            if (string.Equals(nome, "Common", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(nome, "Comum", System.StringComparison.OrdinalIgnoreCase))
                return LinhaTemporalObjetivo.Comum;
            if (t == limite) break;
        }
        return LinhaTemporalObjetivo.Comum;
    }

    private bool PertenceAoGrupo(Renderer renderer)
    {
        // Um grupo filho com seu proprio script tem controle exclusivo.
        for (Transform t = renderer.transform; t != null && t != transform; t = t.parent)
            if (t.GetComponent<MinimapObjective>() != null) return false;
        return true;
    }

    private bool EpocaVisivel(Objetivo objetivo, bool noPassado)
    {
        LinhaTemporalObjetivo epoca = linhaTemporal == LinhaTemporalObjetivo.AutomaticoPorHierarquia
            ? objetivo.epocaHierarquia : linhaTemporal;
        if (epoca == LinhaTemporalObjetivo.Comum) return true;
        if (controller == null) return false;
        return noPassado ? epoca == LinhaTemporalObjetivo.Passado
                         : epoca == LinhaTemporalObjetivo.Futuro;
    }

    private void LateUpdate()
    {
        if (!corInicializada ||
            ultimaCor != corObjetivo ||
            ultimoUsarCorDoMaterial != usarCorDoMaterial ||
            ultimaReferencia != referenciaCorMaterial)
        {
            AtualizarCor();
        }

        bool grupoVisivel =
            objetivoAtivo &&
            jogador != null &&
            cameraMinimapa != null &&
            cameraMinimapa.isActiveAndEnabled &&
            (controller == null || (controller.isActiveAndEnabled && controller.MapaVisivel));

        bool noPassado = controller != null && controller.MapaNoPassado;
        float alcanceQuadrado =
            alcanceMaximo * alcanceMaximo;

        foreach (Objetivo objetivo in objetivos)
        {
            if (objetivo.renderer == null)
            {
                OcultarIndicador(objetivo);
                continue;
            }

            if (!grupoVisivel ||
                !EpocaVisivel(objetivo, noPassado) ||
                !objetivo.renderer.gameObject.activeInHierarchy ||
                (cameraMinimapa.cullingMask & (1 << objetivo.renderer.gameObject.layer)) == 0)
            {
                objetivo.renderer.enabled = false;

                OcultarIndicador(objetivo);

                continue;
            }

            Vector3 posicao =
                objetivo.renderer.bounds.center;

            float distanciaQuadrada =
                (posicao - jogador.position).sqrMagnitude;

            bool dentroAlcance =
                distanciaQuadrada <= alcanceQuadrado;

            objetivo.renderer.enabled = dentroAlcance;

            if (dentroAlcance)
                AtualizarIndicador(objetivo, posicao);
            else
                OcultarIndicador(objetivo);
        }
    }


    public void RefreshRenderers()
    {
        if (!Application.isPlaying) return;
        ResolverReferencias();
        foreach (Objetivo objetivo in objetivos)
            RestaurarCorMaterial(objetivo);

        LimparIndicadores();

        objetivos.Clear();

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
        {
            if (!PertenceAoGrupo(r)) continue;
            Objetivo objetivo = new Objetivo
            {
                renderer = r,
                epocaHierarquia = IdentificarEpoca(r.transform),
                indicador = CriarIndicador(r.gameObject.name)
            };

            objetivos.Add(objetivo);
        }

        corInicializada = false;
    }


    private Image CriarIndicador(string nome)
    {
        if (interfaceMinimapa == null)
            return null;

        GameObject obj = new GameObject(
            nome + "_Indicador",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        obj.transform.SetParent(
            interfaceMinimapa,
            false
        );

        Image imagem = obj.GetComponent<Image>();

        RectTransform rect = imagem.rectTransform;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta =
            Vector2.one * tamanhoIndicador;

        rect.localRotation =
            Quaternion.Euler(0f, 0f, 45f);

        imagem.color = corObjetivo;
        imagem.raycastTarget = false;
        imagem.enabled = false;

        return imagem;
    }


    private void AtualizarIndicador(
        Objetivo objetivo,
        Vector3 posicao)
    {
        if (objetivo.indicador == null)
            return;

        if (!mostrarIndicadorBorda ||
            interfaceMinimapa == null ||
            !interfaceMinimapa.gameObject.activeInHierarchy)
        {
            OcultarIndicador(objetivo);
            return;
        }

        Vector3 viewport =
            cameraMinimapa.WorldToViewportPoint(posicao);

        bool dentroCamera =
            viewport.x >= 0f &&
            viewport.x <= 1f &&
            viewport.y >= 0f &&
            viewport.y <= 1f &&
            viewport.z >= cameraMinimapa.nearClipPlane &&
            viewport.z <= cameraMinimapa.farClipPlane;

        objetivo.indicador.enabled = !dentroCamera;

        if (dentroCamera)
            return;

        Vector2 tamanho = interfaceMinimapa.rect.size;

        Vector2 direcao = new Vector2(
            (viewport.x - 0.5f) * tamanho.x,
            (viewport.y - 0.5f) * tamanho.y
        );

        if (direcao.sqrMagnitude < 0.0001f)
            direcao = Vector2.up;

        float limiteX = Mathf.Max(
            1f,
            tamanho.x * 0.5f -
            margemBorda -
            tamanhoIndicador
        );

        float limiteY = Mathf.Max(
            1f,
            tamanho.y * 0.5f -
            margemBorda -
            tamanhoIndicador
        );

        float fator = Mathf.Max(
            Mathf.Abs(direcao.x) / limiteX,
            Mathf.Abs(direcao.y) / limiteY
        );

        objetivo.indicador.rectTransform.anchoredPosition =
            direcao / Mathf.Max(0.0001f, fator);

        objetivo.indicador.rectTransform.sizeDelta =
            Vector2.one * tamanhoIndicador;
    }


    private int ObterPropriedadeCor(Material material)
    {
        if (material == null)
            return -1;

        // Prioriza a referencia definida no Inspector.
        if (!string.IsNullOrEmpty(referenciaCorMaterial))
        {
            int propriedadeID =
                Shader.PropertyToID(referenciaCorMaterial);

            if (material.HasProperty(propriedadeID))
                return propriedadeID;
        }

        // Referencias alternativas.
        if (material.HasProperty(CorBaseID))
            return CorBaseID;

        if (material.HasProperty(CorObjetivoID))
            return CorObjetivoID;

        if (material.HasProperty(BaseColorID))
            return BaseColorID;

        if (material.HasProperty(ColorID))
            return ColorID;

        return -1;
    }


    private void AtualizarCor()
    {
        if (bloco == null)
            bloco = new MaterialPropertyBlock();

        foreach (Objetivo objetivo in objetivos)
        {
            Color corFinal = corObjetivo;

            if (objetivo.renderer != null)
            {
                Material material =
                    objetivo.renderer.sharedMaterial;

                int propriedadeID =
                    ObterPropriedadeCor(material);

                if (usarCorDoMaterial)
                {
                    RestaurarCorMaterial(objetivo);

                    // Utiliza a cor configurada no material.
                    if (propriedadeID != -1)
                    {
                        corFinal =
                            material.GetColor(propriedadeID);
                    }
                }
                else if (propriedadeID != -1)
                {
                    // Restaura uma propriedade anterior,
                    // caso a referencia tenha sido alterada.
                    if (objetivo.propriedadeSobrescrita != -1 &&
                        objetivo.propriedadeSobrescrita != propriedadeID)
                    {
                        RestaurarCorMaterial(objetivo);
                    }

                    // Sobrescreve somente quando o modo
                    // de cor manual estiver ativado.
                    objetivo.renderer.GetPropertyBlock(bloco);

                    bloco.SetColor(
                        propriedadeID,
                        corObjetivo
                    );

                    objetivo.renderer.SetPropertyBlock(bloco);

                    objetivo.propriedadeSobrescrita =
                        propriedadeID;
                }
            }

            if (objetivo.indicador != null)
            {
                // Mantem o indicador totalmente visivel.
                corFinal.a = 1f;

                objetivo.indicador.color = corFinal;
            }
        }

        ultimaCor = corObjetivo;

        ultimoUsarCorDoMaterial =
            usarCorDoMaterial;

        ultimaReferencia =
            referenciaCorMaterial;

        corInicializada = true;
    }


    private void RestaurarCorMaterial(Objetivo objetivo)
    {
        if (objetivo.renderer == null ||
            objetivo.propriedadeSobrescrita == -1)
        {
            return;
        }

        Material material =
            objetivo.renderer.sharedMaterial;

        int propriedadeID =
            objetivo.propriedadeSobrescrita;

        if (material != null &&
            material.HasProperty(propriedadeID))
        {
            if (bloco == null)
                bloco = new MaterialPropertyBlock();

            objetivo.renderer.GetPropertyBlock(bloco);

            bloco.SetColor(
                propriedadeID,
                material.GetColor(propriedadeID)
            );

            objetivo.renderer.SetPropertyBlock(bloco);
        }

        objetivo.propriedadeSobrescrita = -1;
    }


    private void OcultarIndicador(Objetivo objetivo)
    {
        if (objetivo.indicador != null)
            objetivo.indicador.enabled = false;
    }


    private void OcultarTudo()
    {
        foreach (Objetivo objetivo in objetivos)
        {
            if (objetivo.renderer != null)
                objetivo.renderer.enabled = false;

            OcultarIndicador(objetivo);
        }
    }


    private void LimparIndicadores()
    {
        foreach (Objetivo objetivo in objetivos)
        {
            if (objetivo.indicador != null)
            {
                objetivo.indicador.enabled = false;

                Destroy(objetivo.indicador.gameObject);
            }
        }
    }


    public void DefinirCor(Color novaCor)
    {
        corObjetivo = novaCor;

        corInicializada = false;
    }


    public void DefinirUsarCorDoMaterial(bool usar)
    {
        usarCorDoMaterial = usar;

        corInicializada = false;
    }


    public void RefreshCores()
    {
        corInicializada = false;
    }


    public void DefinirObjetivoAtivo(bool ativo)
    {
        objetivoAtivo = ativo;

        if (!ativo)
            OcultarTudo();
    }


    public void ConcluirObjetivo()
    {
        DefinirObjetivoAtivo(false);
    }


    private void OnDisable()
    {
        OcultarTudo();
    }


    private void OnDestroy()
    {
        foreach (Objetivo objetivo in objetivos)
            RestaurarCorMaterial(objetivo);

        LimparIndicadores();
    }
}