using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.InputSystem;

public class MouseHoverBehavior : MonoBehaviour
{
    public static MouseHoverBehavior Instance { get; private set; }
    [SerializeField] TextMeshProUGUI hoverText;
    [SerializeField] TextMeshProUGUI heldItemText;
    [SerializeField] TextMeshProUGUI selectedObjText;
    PlayerMain player;
    [SerializeField] GameManager gameManager;

    // Start is called before the first frame update
    void Start()
    {
        GameManager.Instance.OnLocalPlayerSpawned += OnPlayerSpawned;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnPlayerSpawned(object sender, System.EventArgs e)
    {
        player = gameManager.localPlayer.GetComponent<PlayerMain>();
    }

    private void Update()//pls just change this. we need a separate line of text for objs, then for ui
    {
        if (player == null)
        {
            return;
        }

        DoHoverText();
    }

    private void LateUpdate()
    {
        PlaceSelectedObjectText();
    }

    private void DoHoverText()
    {
        if (gameManager.pauseMenu.activeSelf)
        {
            RemoveText();
            return;
        }
        else if (!CheckIfHoveringOverUI())
        {
            if (player.StateMachine.currentPlayerState == player.deployState)
            {
                ChangeText($"LMB: Deploy {player.deployState.deployItem.itemSO.deployObject.objName}");
                return;
            }
            else if (player.StateMachine.currentPlayerState == player.tillingState)
            {
                ChangeText($"LMB: Till Ground");
                return;
            }
        }
        else
        {
            return;
        }
        RemoveText();
    }

    private void PlaceSelectedObjectText()
    {
        if (gameManager.pauseMenu.activeSelf || gameManager.subMenuOpen || gameManager.inventoryScreen.activeSelf)
        {
            selectedObjText.alpha = 0;
            return;
        }
        else
        {
            selectedObjText.alpha = 1;
        }

        if (player != null && player.selectedObject != null)
        {
            Vector3 _pos = player.mainCam.WorldToScreenPoint(player.selectedObject.transform.position);
            _pos.z = 0;

            selectedObjText.transform.position = _pos;

            var newPos = selectedObjText.transform.position;
            //Mathf.Clamp(newPos.x, 0, Screen.width/2);
            //Mathf.Clamp(newPos.y, 0, Screen.height/2);
            selectedObjText.transform.position = newPos;
        }
    }

    private bool CheckIfHoveringOverUI()//UI should take priority
    {
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = player.playerInput.PlayerDefault.MousePosition.ReadValue<Vector2>();

        List<RaycastResult> rayHitList = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, rayHitList);
        foreach (RaycastResult rayHit in rayHitList)
        {
            var hoverable = rayHit.gameObject.GetComponent<Hoverable>();
            if (hoverable != null)
            {
                if (hoverable.SpecialCase)
                {
                    hoverable.DoSpecialCase();
                }
                if (hoverable.Name != "" || hoverable.Prefix != "")
                {
                    ChangeText(hoverable);
                }
                return true;
            }
        }
        if (EventSystem.current.IsPointerOverGameObject())
        {
            RemoveText();
            return true;
        }
        return false;
    }

    public void RemoveText()
    {
        hoverText.text = "";
    }

    public void ChangeText(string val)
    {
        while (val.Contains("LMB"))
        {
            int stringIndex = val.IndexOf("LMB");
            val = val.Remove(stringIndex, 3);
            val = val.Insert(stringIndex, "<sprite name=\"LeftMouse\">");
        }
        while (val.Contains("RMB"))
        {
            int stringIndex = val.IndexOf("RMB");
            val = val.Remove(stringIndex, 3);
            val = val.Insert(stringIndex, "<sprite name=\"RightMouse\">");
        }
        while (val.Contains("MMB"))
        {
            int stringIndex = val.IndexOf("MMB");
            val = val.Remove(stringIndex, 3);
            val = val.Insert(stringIndex, "<sprite name=\"MiddleMouse\">");
        }
        hoverText.text = val;
    }

    public void ChangeText(Hoverable hover)
    {
        if (hover.Prefix != "")
        {
            hoverText.text = $"{hover.Prefix}{hover.Name}";
        }
        else if (hover.Name != "")
        {
            hoverText.text = hover.Name;
        }

        if (hover.ShiftCase && player.playerInput.PlayerDefault.SpecialModifier.ReadValue<float>() == 1f)
        {
            hoverText.text = $"{hover.ShiftPrefix}{hover.Name}";
        }
        else if (hover.ControlCase && player.playerInput.PlayerDefault.SecondSpecialModifier.ReadValue<float>() == 1f)
        {
            hoverText.text = $"{hover.ControlPrefix}{hover.Name}";
        }

        if (hover.Prefix != null)
        {
            while (hoverText.text.Contains("LMB"))
            {
                int stringIndex = hoverText.text.IndexOf("LMB");
                hoverText.text = hoverText.text.Remove(stringIndex, 3);
                hoverText.text = hoverText.text.Insert(stringIndex, "<sprite name=\"LeftMouse\">");
            }
            while (hoverText.text.Contains("RMB"))
            {
                int stringIndex = hoverText.text.IndexOf("RMB");
                hoverText.text = hoverText.text.Remove(stringIndex, 3);
                hoverText.text = hoverText.text.Insert(stringIndex, "<sprite name=\"RightMouse\">");
            }
            while (hoverText.text.Contains("MMB"))
            {
                int stringIndex = hoverText.text.IndexOf("MMB");
                hoverText.text = hoverText.text.Remove(stringIndex, 3);
                hoverText.text = hoverText.text.Insert(stringIndex, "<sprite name=\"MiddleMouse\">");
            }
        }
    }

    public void DisplaySelectedObjectText(Hoverable hover)
    {
        if (hover.Prefix != "")
        {
            selectedObjText.text = $"{hover.Prefix}{hover.Name}";
        }
        else if (hover.Name != "")
        {
            selectedObjText.text = hover.Name;
        }

        if (hover.ShiftCase && player.playerInput.PlayerDefault.SpecialModifier.ReadValue<float>() == 1f)
        {
            selectedObjText.text = $"{hover.ShiftPrefix}{hover.Name}";
        }
        else if (hover.ControlCase && player.playerInput.PlayerDefault.SecondSpecialModifier.ReadValue<float>() == 1f)
        {
            selectedObjText.text = $"{hover.ControlPrefix}{hover.Name}";
        }
        if (hover.Prefix != null)
        {
            while (selectedObjText.text.Contains("LMB"))
            {
                int stringIndex = selectedObjText.text.IndexOf("LMB");
                selectedObjText.text = selectedObjText.text.Remove(stringIndex, 3);
                selectedObjText.text = selectedObjText.text.Insert(stringIndex, "<sprite name=\"LeftMouse\">");
            }
            while (selectedObjText.text.Contains("RMB"))
            {
                int stringIndex = selectedObjText.text.IndexOf("RMB");
                selectedObjText.text = selectedObjText.text.Remove(stringIndex, 3);
                selectedObjText.text = selectedObjText.text.Insert(stringIndex, "<sprite name=\"RightMouse\">");
            }
            while (selectedObjText.text.Contains("MMB"))
            {
                int stringIndex = selectedObjText.text.IndexOf("MMB");
                selectedObjText.text = selectedObjText.text.Remove(stringIndex, 3);
                selectedObjText.text = selectedObjText.text.Insert(stringIndex, "<sprite name=\"MiddleMouse\">");
            }
        }
    }

    public void RemoveObjectText()
    {
        selectedObjText.text = "";
    }
}
