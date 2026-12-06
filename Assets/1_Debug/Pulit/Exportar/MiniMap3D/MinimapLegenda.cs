using UnityEngine;
using TMPro;

// Depois do controlador (1000) e antes dos objetivos (1100).
// Deve ficar em um objeto que permanece ativo quando o mapa e ocultado.
[DefaultExecutionOrder(1050)]
[DisallowMultipleComponent]
public sealed class MinimapLegenda : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MinimapController controller;
    [SerializeField] private GameObject painelMinimapa;
    [SerializeField] private TMP_Text textoEpoca;

    [Header("Textos")]
    [SerializeField] private string textoPassado = "PASSADO";
    [SerializeField] private string textoFuturo = "FUTURO";

    private bool configurado;
    private MinimapController controllerInscrito;

    private void OnEnable()
    {
        if (controller == null)
            controller = GetComponentInParent<MinimapController>(true);

        configurado = ValidarReferencias();
        if (!configurado)
        {
            Debug.LogWarning("MinimapLegenda: associe o controller, o painel e o texto. " +
                "O painel nao pode conter o controller, a camera ou este componente.", this);
            return;
        }

        controllerInscrito = controller;
        controllerInscrito.EpocaMapaAlterada += AtualizarEpoca;
        AtualizarEpoca(controller.MapaNoPassado);
        AtualizarVisibilidade();
    }

    private void Start()
    {
        // Sincroniza o estado inicial, inclusive se o desbloqueio ocorreu no Awake.
        if (!configurado || controller == null) return;
        AtualizarEpoca(controller.MapaNoPassado);
        AtualizarVisibilidade();
    }

    private void LateUpdate()
    {
        if (!configurado) return;
        AtualizarVisibilidade();

        // Tambem cobre a alteracao inicial do estado pelo Inspector.
        if (controller != null)
            AtualizarEpoca(controller.MapaNoPassado);
    }

    private bool ValidarReferencias()
    {
        if (controller == null || painelMinimapa == null || textoEpoca == null)
            return false;

        Transform painel = painelMinimapa.transform;
        if (transform == painel || transform.IsChildOf(painel) ||
            controller.transform == painel || controller.transform.IsChildOf(painel))
            return false;

        Camera cameraMapa = controller.CameraMinimapa;
        if (cameraMapa != null && (cameraMapa.transform == painel ||
            cameraMapa.transform.IsChildOf(painel)))
            return false;

        // O painel deve conter a imagem original, mas nao ser a propria imagem.
        RectTransform imagem = controller.InterfaceMinimapa;
        if (imagem == null || imagem == painel || !imagem.IsChildOf(painel))
            return false;

        return textoEpoca.transform.IsChildOf(painel);
    }

    private void AtualizarEpoca(bool noPassado)
    {
        if (textoEpoca == null) return;
        string novoTexto = noPassado ? textoPassado : textoFuturo;
        if (textoEpoca.text != novoTexto)
            textoEpoca.text = novoTexto;
    }

    private void AtualizarVisibilidade()
    {
        if (painelMinimapa == null) return;
        bool visivel = controller != null && controller.isActiveAndEnabled &&
            controller.MapaVisivel;
        if (painelMinimapa.activeSelf != visivel)
            painelMinimapa.SetActive(visivel);
    }

    private void OnDisable()
    {
        if (controllerInscrito != null)
            controllerInscrito.EpocaMapaAlterada -= AtualizarEpoca;
        controllerInscrito = null;

        if (configurado && painelMinimapa != null && painelMinimapa.activeSelf)
            painelMinimapa.SetActive(false);
        configurado = false;
    }
}
