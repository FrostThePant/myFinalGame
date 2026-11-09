using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Dialog : MonoBehaviour
{
    [System.Serializable]
    public class DialogLine
    {
        public string text;
        public int speaker; 
    }

    public string[] Name;
    public GameObject char1;
    public GameObject char2;
    public TextMeshProUGUI nameBox;

    public TextMeshProUGUI textComponent;
    public DialogLine[] lines;
    public float textSpeed = 0.03f;
    public float delaySpeed = 1.5f;
    public bool autoAdvance = false;

    private int index;
    private bool isTyping;
    private Coroutine typingRoutine;

    private void Start()
    {
        textComponent.text = string.Empty;
        StartDialog();
    }

    private void Update()
    {
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool press = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!clicked && !press) return;

        if (isTyping)
        {
            StopTyping();                          
            textComponent.text = lines[index].text;
            isTyping = false;

            if (autoAdvance) typingRoutine = StartCoroutine(AutoNext());
        }
        else
        {
            NextLine();
        }
    }

    void StartDialog()
    {
        if (lines == null || lines.Length == 0 || lines[0].speaker == -1)
        {
            EndDialog();
            return;
        }
        index = 0;
        ShowLine();
    }

    void ShowLine()
    {
        StopTyping();                              
        UpdateAvatar(lines[index].speaker);
        textComponent.text = string.Empty;
        typingRoutine = StartCoroutine(TypeLine());
    }

    void NextLine()
    {
        StopTyping();                             
        if (index < lines.Length - 1)
        {
            index++;
            if (lines[index].speaker == -1)
            {
                EndDialog();
                return;
            }
            ShowLine();
        }
        else
        {
            EndDialog();
        }
    }

    void EndDialog()
    {
        StopTyping();
        gameObject.SetActive(false);
    }

    void StopTyping()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
    }

    IEnumerator TypeLine()
    {
        isTyping = true;
        foreach (char c in lines[index].text)
        {
            textComponent.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
        isTyping = false;

        if (autoAdvance)
        {
            yield return new WaitForSeconds(delaySpeed);
            NextLine();
        }
    }

    IEnumerator AutoNext()
    {
        yield return new WaitForSeconds(delaySpeed);
        NextLine();
    }

    void UpdateAvatar(int speaker)
    {
        if (char1 != null) char1.SetActive(speaker == 0);
        if (char2 != null) char2.SetActive(speaker == 1);
        if (nameBox == null) return;

        bool valid = Name != null && speaker >= 0 && speaker < Name.Length;
        nameBox.text = valid ? Name[speaker] : string.Empty;

        if (speaker == 0) nameBox.color = Color.green;
        else if (speaker == 1) nameBox.color = Color.yellow;
    }
}