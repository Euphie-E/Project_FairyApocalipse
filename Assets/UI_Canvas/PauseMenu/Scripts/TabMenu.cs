using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class TabMenu : MonoBehaviour
{
    [Header("Current Index")]
    [SerializeField] private int pageIndex = 0;

    [Header("Components")]
    [SerializeField] private ToggleGroup toggleGroup;
    [SerializeField] private List<Toggle> tabs = new List<Toggle>();
    [SerializeField] private List<CanvasGroup> pages = new List<CanvasGroup>();

    [Header("Event to call")]
    public UnityEvent<int> OnPageIndexChanged;

    private void Initialize()
    {
        toggleGroup = GetComponentInChildren<ToggleGroup>();

        //tabs.Clear();
        //pages.Clear();

        //tabs.AddRange(GetComponentsInChildren<Toggle>());
        //pages.AddRange(GetComponentsInChildren<CanvasGroup>());
    }

    private void Reset()
    {
        Initialize();
    }

    private void OnValidate()
    {
        Initialize();
        OpenPage(pageIndex);
        if (tabs.Count > 0 && pageIndex < tabs.Count)
            tabs[pageIndex].SetIsOnWithoutNotify(true);
    }

   private void Awake()
    {
        if (toggleGroup == null)
            toggleGroup = GetComponentInChildren<ToggleGroup>();

        if (tabs.Count == 0 || pages.Count == 0)
        {
            Debug.LogWarning("TabMenu: listas 'tabs' e/ou 'pages' vazias.", this);
            return;
        }

        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i] == null) continue;
            tabs[i].onValueChanged.AddListener(CheckForTab);
            tabs[i].group = toggleGroup;
        }

        if (tabs.Count == 0 || pages.Count == 0) return;

        pageIndex = 0;
        if (tabs[0] != null)
            tabs[0].SetIsOnWithoutNotify(true);
        OpenPage(0);
    }

    private void OnDestroy()
    {
        foreach (var toggle in tabs)
        {
            toggle.onValueChanged.RemoveListener(CheckForTab);
        }
    }

    private void CheckForTab(bool value)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            if (!tabs[i].isOn) continue;
            pageIndex = i;
        }

        OpenPage(pageIndex);
    }

    private void OpenPage(int index)
    {
        EnsureIndexIsInRange(index);

        for (int i = 0; i < pages.Count; i++)
        {
            bool isActivePage = (i == pageIndex);

            if (pages[i] == null) continue;

            // Em vez de alpha/interactable/blocksRaycasts, ativa/desativa o GameObject.
            if (pages[i].gameObject.activeSelf != isActivePage)
                pages[i].gameObject.SetActive(isActivePage);
        }

        if (Application.isPlaying)
            OnPageIndexChanged?.Invoke(pageIndex);
    }

    private void EnsureIndexIsInRange(int index)
    {
        if (tabs.Count == 0 || pages.Count == 0)
        {
            Debug.Log("Esqueceu das Paginas né?");
            return;
        }

        pageIndex = Mathf.Clamp(index, 0, pages.Count - 1);
    }

    public void JumpToPage(int page)
    {
        EnsureIndexIsInRange(page);

        tabs[pageIndex].isOn = true;
    }
}