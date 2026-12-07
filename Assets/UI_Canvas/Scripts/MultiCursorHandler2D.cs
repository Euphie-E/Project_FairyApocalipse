using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CursorAnimation2D
{
    public string name;
    public Texture2D[] cursorFrames;
    public float frameRate = 0.1f;
    [Tooltip("Tags dos objetos de UI que ativam este cursor.")]
    public string[] objectTags;
}

public class MultiCursorHandler2D : MonoBehaviour
{
    public static MultiCursorHandler2D Instance { get; private set; }

    [Header("Cursor Padrão")]
    [Tooltip("Textura do cursor padrão (estático). Deixe vazio para usar o cursor do sistema.")]
    public Texture2D defaultCursor;

    [Header("Cursores customizados por tag")]
    public CursorAnimation2D[] animations;

    private int currentFrame;
    private float timer;
    private CursorAnimation2D currentAnimation;

    private readonly List<string> hoverStack = new List<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        SetDefaultCursor();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
    }

    public void OnHoverEnter(string tag)
    {
        hoverStack.Add(tag);
        AtualizarCursor();
    }

    public void OnHoverExit(string tag)
    {
        int idx = hoverStack.LastIndexOf(tag);
        if (idx >= 0) hoverStack.RemoveAt(idx);
        AtualizarCursor();
    }

    private void AtualizarCursor()
    {
        // Nada hoverado -> cursor padrão estático.
        if (hoverStack.Count == 0)
        {
            SetDefaultCursor();
            return;
        }

        string tagAtual = hoverStack[hoverStack.Count - 1];
        CursorAnimation2D novaAnim = GetAnimationForTag(tagAtual);

        // Tag sem animação configurada -> volta ao padrão.
        if (novaAnim == null ||
            novaAnim.cursorFrames == null ||
            novaAnim.cursorFrames.Length == 0)
        {
            SetDefaultCursor();
            return;
        }

        // Só reseta frame/timer se mudou de animação.
        if (novaAnim != currentAnimation)
        {
            currentAnimation = novaAnim;
            currentFrame = 0;
            timer = 0f;
            Cursor.SetCursor(currentAnimation.cursorFrames[0], Vector2.zero, CursorMode.Auto);
        }
    }

    private void SetDefaultCursor()
    {
        currentAnimation = null;
        currentFrame = 0;
        timer = 0f;
        Cursor.SetCursor(defaultCursor, Vector2.zero, CursorMode.Auto);
    }

    private void Update()
    {
        // Só anima cursores de hover. O padrão é estático.
        if (currentAnimation == null) return;
        if (currentAnimation.cursorFrames == null || currentAnimation.cursorFrames.Length == 0) return;
        if (currentAnimation.frameRate <= 0f) return;

        timer += Time.unscaledDeltaTime;
        if (timer >= currentAnimation.frameRate)
        {
            timer -= currentAnimation.frameRate;
            currentFrame = (currentFrame + 1) % currentAnimation.cursorFrames.Length;
            Cursor.SetCursor(currentAnimation.cursorFrames[currentFrame], Vector2.zero, CursorMode.Auto);
        }
    }

    private CursorAnimation2D GetAnimationForTag(string tag)
    {
        if (animations == null) return null;

        for (int i = 0; i < animations.Length; i++)
        {
            var anim = animations[i];
            if (anim == null || anim.objectTags == null) continue;

            for (int j = 0; j < anim.objectTags.Length; j++)
            {
                if (anim.objectTags[j] == tag)
                    return anim;
            }
        }
        return null;
    }
}