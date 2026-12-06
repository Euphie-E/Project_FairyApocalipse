using UnityEngine;

// Adaptador do Ecos da Natureza. Nao altera TimeTravel nem o prefab da fada.
[DefaultExecutionOrder(900)]
[DisallowMultipleComponent]
[RequireComponent(typeof(MinimapController))]
public sealed class MinimapFairyUnlock : MonoBehaviour
{
    [SerializeField] private TimeTravel timeTravel;
    private MinimapController controller;

    private void Awake()
    {
        controller = GetComponent<MinimapController>();
        if (timeTravel == null && controller.Jogador != null)
            timeTravel = controller.Jogador.GetComponentInChildren<TimeTravel>(true);

        if (timeTravel == null)
            Debug.LogWarning("MinimapFairyUnlock: associe o TimeTravel do jogador.", this);

        Sincronizar();
    }

    private void Update()
    {
        // Acompanha coleta, carregamento de save e reset do estado da fada.
        Sincronizar();
    }

    private void Sincronizar()
    {
        if (controller == null) return;
        bool desbloqueado = timeTravel != null && timeTravel.hasFairy;
        if (controller.MapaDesbloqueado != desbloqueado)
            controller.DefinirDesbloqueado(desbloqueado);
    }
}
