
using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class GnomeHUD : MonoBehaviour
{
    [Serializable]
    public class GnomeSlot
    {
        [Range(1, 14)]
        public int gnomeId = 1;

        public Image image;
        public Sprite collectedSprite;
    }

    [Header("Silhueta padrao")]
    [SerializeField]
    private Sprite silhouetteSprite;

    [Header("Lista de gnomios")]
    [SerializeField]
    private List<GnomeSlot> slots = new();
    bool[] gm;
    public static GnomeHUD Self;

    private void OnEnable()
    {
        //GnomeProgress.OnProgressChanged += RefreshHUD;

        RefreshHUD();
    }

    private void Start()
    {
        Debug.Log(name);
        Self = this;
        gm = DataManager.GetI()?.gnomes;
        if(gm == null || gm.Length != slots.Count) gm = new bool[slots.Count];
        RefreshHUD();
    }

    private void OnDisable()
    {
        //GnomeProgress.OnProgressChanged -= RefreshHUD;
    }

    [ContextMenu("Atualizar HUD")]
    public void RefreshHUD()
    {
        if(gm == null) return; 
        int c = 0;
        foreach (GnomeSlot slot in slots)
        {
            if (slot.image == null)
            {
                Debug.LogWarning(
                    $"[GNOME HUD] Image nao configurada no ID {slot.gnomeId}!",
                    this
                );
                continue;
            }

            bool collected = gm[c];

            Sprite selectedSprite = collected
                ? slot.collectedSprite
                : silhouetteSprite;
            c++;
            if (selectedSprite == null)
            {
                Debug.LogWarning(
                    $"[GNOME HUD] Sprite ausente no ID {slot.gnomeId}!",
                    this
                );
                continue;
            }

            slot.image.sprite = selectedSprite;
            slot.image.color = Color.white;

            // Atualiza o componente visual.
            slot.image.SetAllDirty();


            Debug.Log(
                $"[GNOME HUD] ID: {slot.gnomeId} | " +
                $"Coletado: {collected} | " +
                $"Objeto: {slot.image.gameObject.name} | " +
                $"Sprite aplicado: {slot.image.sprite.name} | " +
                $"Ativo: {slot.image.gameObject.activeInHierarchy}",
                slot.image.gameObject
            );

        }

    }

    [ContextMenu("Verificar Referencias dos Gnomos")]
    public void VerifySlots()
    {
        Dictionary<Image, int> usedImages = new();

        foreach (GnomeSlot slot in slots)
        {
            if (slot.image == null)
            {
                Debug.LogError(
                    $"[GNOME HUD] ID {slot.gnomeId} sem Image!"
                );
                continue;
            }

            if (usedImages.TryGetValue(
                slot.image, out int previousId))
            {
                Debug.LogError(
                    $"[GNOME HUD] ERRO! IDs {previousId} e " +
                    $"{slot.gnomeId} usam a MESMA Image: " +
                    $"{slot.image.gameObject.name}",
                    slot.image.gameObject
                );
            }
            else
            {
                usedImages.Add(slot.image, slot.gnomeId);
            }
        }

        Debug.Log("[GNOME HUD] Verificacao concluida.");
    }

}
