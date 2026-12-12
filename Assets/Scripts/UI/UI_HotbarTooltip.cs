using TMPro;
using UnityEngine;

public class UI_HotbarTooltip : MonoBehaviour
{
    public static UI_HotbarTooltip Instance { get; private set; }
    [SerializeField] private TextMeshProUGUI textMesh;

    private void Awake()
    {
        Instance = this;
    }

    public void SetTooltip(string text)
    {
        while (text.Contains("LMB"))
        {
            int stringIndex = text.IndexOf("LMB");
            text = text.Remove(stringIndex, 3);
            text = text.Insert(stringIndex, "<sprite name=\"LeftMouse\">");
        }
        while (text.Contains("RMB"))
        {
            int stringIndex = text.IndexOf("RMB");
            text = text.Remove(stringIndex, 3);
            text = text.Insert(stringIndex, "<sprite name=\"RightMouse\">");
        }
        while (text.Contains("MMB"))
        {
            int stringIndex = text.IndexOf("MMB");
            text = text.Remove(stringIndex, 3);
            text = text.Insert(stringIndex, "<sprite name=\"MiddleMouse\">");
        }

        textMesh.text = text;
    }
}