using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR 
    using ParrelSync;
#endif

//mob culling idea: all mobs should be a parent of MOBMANAGER. Save mobs's pos like tiles. Then check all "tiles" around player and if they contain a mob, enable it. Mobs too far will disable selves.

//would it be too expensive to simply change their parent to each tile they walk on? Yes probably...

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; set; }

    public GameObject localPlayer;
    public PlayerMain localPlayerMain;
    public string playerName;
    [SerializeField] private int currentPlayerIndex = 1;
    public List<PlayerMain> playerList = new List<PlayerMain>();
    public bool isServer;
    public bool multiplayerEnabled;
    public bool pvpEnabled;
    public string joinCode;
    public Transform pfProjectile;
    private PlayerMain playerMain;
    public UI_EquipSlot playerHandSlot;
    //public GameObject minigame;
    public GameObject chestUI;
    public WorldGeneration world;
    public DayNightCycle dayCycle;
    public MusicManager musicPlayer;
    public GameObject pauseMenu;
    public GameObject journal;
    private UI_JournalBehavior journalBehavior;
    public TextMeshProUGUI dayCountTxt;
    public LayerMask tileMask;
    private bool closedGameNormally;
    public enum DifficultyOptions
    {
        forgiving,
        normal,
        hardcore,
    }

    public DifficultyOptions difficulty;

    public List<string> objTypeArray;//change name to list not array bro
    public List<Vector3> objTransformArray;
    public List<float> objUsesArray;
    public List<float> objHealthArray;
    public List<bool> attachmentArray;
    public List<int> attachmentIndexArray;

    private PlayerSaveData playerSave = new PlayerSaveData();
    private List<WorldObjectData> worldObjectDataList = new List<WorldObjectData>();

    public bool isLoading;
    public event EventHandler onLoad;

    private string playerInfoSaveFileName;
    public string tileSaveFileName;
    public string chunkSaveFileName;
    public string itemsSaveFileName;
    public string objectsSaveFileName;
    public string naturalObjectsSaveFileName;
    private string worldSeedFileName;
    private string worldMobsFileName;
    private string parasiteSaveFileName;
    private string journalSaveFileName;
    private string weatherSaveFileName;
    private string timeSaveFileName;

    //public event EventHandler onLoad;

    private bool eraseWarning = false;
    private bool resetWarning = false;

    public bool fastForward;

    private int worldGenSeed;

    public bool subMenuOpen = false;
    public GameObject optionsMenu;
    [SerializeField] private GameObject helpMenu;
    [SerializeField] private GameObject controlsMenu;
    [SerializeField] private Animator craftingUIanimator;
    public bool crafterMenuOpen = false;
    public Vector3 playerHome;
    public bool playerHasHome;

    [SerializeField] GameObject localNetworkManager;

    [SerializeField] GameObject gameUI;
    [SerializeField] GameObject clientHelper;
    public event EventHandler OnPlayerSpawned;
    public event EventHandler OnLocalPlayerSpawned;//local player being the client's player, and not just any player in the server
    public event EventHandler OnJoinedServer;

    [SerializeField] public GameObject inventoryScreen;
    [SerializeField] private RectTransform inventoryGroup;

    [SerializeField] private bool startInMP;
    [SerializeField] private bool startInSP;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (DifficultySetter.Instance != null && !DifficultySetter.Instance.goingToLoad)
        {
            Debug.Log("This is a fresh game, so delete old save files");
            LoseSaveFiles();
        }

        if (!Directory.Exists(Application.persistentDataPath + "/SaveFiles"))
        {
            Directory.CreateDirectory(Application.persistentDataPath + "/SaveFiles");
        }
        playerInfoSaveFileName = Application.persistentDataPath + "/SaveFiles/PlayerInfo.json";
        tileSaveFileName = Application.persistentDataPath + "/SaveFiles/TileSave.json";
        chunkSaveFileName = Application.persistentDataPath + "/SaveFiles/ChunkSave.json";
        itemsSaveFileName = Application.persistentDataPath + "/SaveFiles/ItemsSave.json";
        objectsSaveFileName = Application.persistentDataPath + "/SaveFiles/ObjectsSave.json";
        naturalObjectsSaveFileName = Application.persistentDataPath + "/SaveFiles/NaturalObjectsSave.json";
        worldSeedFileName = Application.persistentDataPath + "/SaveFiles/WorldSeed.json";
        worldMobsFileName = Application.persistentDataPath + "/SaveFiles/MobSave.json";
        parasiteSaveFileName = Application.persistentDataPath + "/SaveFiles/ParasiteSave.json";
        journalSaveFileName = Application.persistentDataPath + "/SaveFiles/JournalSave.json";
        weatherSaveFileName = Application.persistentDataPath + "/SaveFiles/WeatherSave.json";
        timeSaveFileName = Application.persistentDataPath + "/SaveFiles/TimeSave.json";

        if (!Directory.Exists(Application.persistentDataPath + "/SaveFiles/ServerPlayerSaves"))
        {
            Directory.CreateDirectory(Application.persistentDataPath + "/SaveFiles/ServerPlayerSaves");
        }

        if (Application.isEditor)
        {
            //dayCycle.currentTime = 111;//so we dont sit thru the slow sunrise
#if UNITY_EDITOR
            if (startInMP)
            {
                if (!ClonesManager.IsClone())
                {
                    multiplayerEnabled = true;
                    playerName = "host";
                    HostServer();
                }
                else
                {
                    multiplayerEnabled = true;//check if connection successful in the future
                    playerName = "client";
                    JoinServer(GUIUtility.systemCopyBuffer);
                }
            }
            else if (startInSP)
            {
                StartSinglePlayer();
            }
#endif

            if (!Directory.Exists(Application.persistentDataPath + "/SaveFiles/EDITORSAVES"))
            {
                Directory.CreateDirectory(Application.persistentDataPath + "/SaveFiles/EDITORSAVES");
            }

            playerInfoSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/PlayerInfo.json";
            tileSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/TileSave.json";
            chunkSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ChunkSave.json";
            itemsSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ItemsSave.json";
            objectsSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ObjectsSave.json";
            naturalObjectsSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/NaturalObjectsSave.json";
            worldSeedFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/WorldSeed.json";
            worldMobsFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/MobSave.json";
            parasiteSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ParasiteSave.json";
            journalSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/JournalSave.json";
            RecipeSaveController.Instance.recipeCraftedSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/RecipeCraftedSave.json";
            RecipeSaveController.Instance.recipeDiscoverySaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/RecipeDiscoveriesSave.json";
            weatherSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/WeatherSave.json";
            timeSaveFileName = Application.persistentDataPath + "/SaveFiles/EDITORSAVES/TimeSave.json";

            if (!Directory.Exists(Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ServerPlayerSaves"))
            {
                Directory.CreateDirectory(Application.persistentDataPath + "/SaveFiles/EDITORSAVES/ServerPlayerSaves");
            }
        }

        //playerMain = localPlayer.GetComponent<PlayerMain>();
        //minigame = GameObject.FindGameObjectWithTag("Bellow");
        //minigame.SetActive(false);
        chestUI.SetActive(false);
        journal.SetActive(false);
        craftingUIanimator.SetBool("Open", false);
        craftingUIanimator.SetBool("Close", true);
        //UnityEngine.Random.InitState((int)DateTime.Now.Ticks);
        Debug.Log("SEED SET!");
        worldGenSeed = (int)DateTime.Now.Ticks;
        if (!world.dontRegenWorld)
        {
            world.GenerateWorld();
        }
        DayNightCycle.Instance.OnDawn += DoDawnTasks;
        DayNightCycle.Instance.OnNight += DoNightTasks;

        journalBehavior = journal.transform.parent.GetComponent<UI_JournalBehavior>();
        if (journalBehavior == null)
        {
            Debug.LogError("Journal behavior NULL. THIS IS BECAUSE U CHANGED THE HEIRARCHY OF THE JOURNAL PLS CONSULT THIS LINE");//i love this
        }
    }

    public void StartSinglePlayer()
    {
        NetworkManager.Singleton.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7777, null);
        NetworkManager.Singleton.StartHost();
    }

    public async void HostServer()
    {
        multiplayerEnabled = true;
        await UnityServices.InitializeAsync();

        AuthenticationService.Instance.SignedIn += () => { Debug.Log($"Signed in {AuthenticationService.Instance.PlayerId}"); };
        
        await AuthenticationService.Instance.SignInAnonymouslyAsync();
        CreateRelay();
    }

    public async void JoinServer(string code)
    {
        multiplayerEnabled = true;
        await UnityServices.InitializeAsync();

        AuthenticationService.Instance.SignedIn += () => { Debug.Log($"Signed in {AuthenticationService.Instance.PlayerId}"); };

        await AuthenticationService.Instance.SignInAnonymouslyAsync();

        JoinRelay(code);
    }

    public async void CreateRelay()
    {
        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(10);

            joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            GUIUtility.systemCopyBuffer = joinCode;
            Announcer.SetText($"Join Code: {joinCode} Copied To Clipboard");

            NetworkManager.Singleton.GetComponent<UnityTransport>().SetHostRelayData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
                );
            NetworkManager.Singleton.StartHost();
        }
        catch (RelayServiceException e)
        {
            Announcer.SetText(e.ToString(), Color.red);
            GUIUtility.systemCopyBuffer = e.ToString();
            Debug.LogError(e);
            Application.Quit(1);
        }
    }

    public async void JoinRelay(string code)
    {
        try
        {
            Debug.Log($"Joining with code: {code}");
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(code);

            NetworkManager.Singleton.GetComponent<UnityTransport>().SetClientRelayData(
                joinAllocation.RelayServer.IpV4,
                (ushort)joinAllocation.RelayServer.Port,
                joinAllocation.AllocationIdBytes,
                joinAllocation.Key,
                joinAllocation.ConnectionData,
                joinAllocation.HostConnectionData
                );

            NetworkManager.Singleton.StartClient();

            StartCoroutine(WaitToAnnounceJoinServer());
        }
        catch (RelayServiceException e)
        {
            Announcer.SetText(e.ToString(), Color.red);
            GUIUtility.systemCopyBuffer = e.ToString();
            Debug.LogError(e);
            Application.Quit(1);
        }
    }

    private IEnumerator WaitToAnnounceJoinRetry()
    {
        yield return new WaitForSeconds(8);
        Announcer.SetText("If you've entered the wrong lobby code, use the console to try again or reset the game", Color.blue);
    }

    private IEnumerator WaitToAnnounceHostRetry()
    {
        yield return new WaitForSeconds(8);
        Announcer.SetText("If you would like to try again, use the console or reset the game", Color.blue);
    }

    public IEnumerator WaitToAnnounceJoinServer()
    {
        yield return new WaitForSeconds(.5f);
        JoinedServer();
    }

    public void JoinedServer()
    {
        OnJoinedServer?.Invoke(this, EventArgs.Empty);
    }

    public void NewPlayerSpawned(PlayerMain player, bool isLocalPlayer)//runs on every mr schmidt in every client. sends rpcs every time.
    {
        if (player.IsOwnedByServer && isLocalPlayer)//we are server setting our own Id of 0
        {
            Debug.Log("Setting ourself as server player!");
            isServer = true;
            player.playerId.Value = 0;//ID 0 will be the server owner
            playerMain = player;
            localPlayer = player.gameObject;
            localPlayerMain = player;
            OnLocalPlayerSpawned?.Invoke(this, EventArgs.Empty);
            WorldGeneration.Instance.player = player;
            if (DifficultySetter.Instance != null && DifficultySetter.Instance.goingToLoad)
            {
                StartCoroutine(WaitToLoad());
            }
        }
        else if (isServer)//only set Ids if we r the server
        {
            Debug.Log("Setting non-server player!");
            player.playerId.Value = currentPlayerIndex;
            currentPlayerIndex++;
            WorldGeneration.Instance.SendWorldData();
            OnPlayerSpawned?.Invoke(this, EventArgs.Empty);
        }
        else if (isLocalPlayer)
        {
            playerMain = player;
            localPlayer = player.gameObject;
            localPlayerMain = player;
            OnLocalPlayerSpawned?.Invoke(this, EventArgs.Empty);
            WorldGeneration.Instance.player = player;
            Debug.Log($"Requesting save for: {playerName}");
            RequestClientSaveData(NetworkManager.Singleton.LocalClientId, playerName);

        }
        else//if not server but still spawning another player 
        {
            OnPlayerSpawned?.Invoke(this, EventArgs.Empty);
        }
        playerList.Add(player);
    }

    public void RemovePlayerFromPlayerList(int playerId)
    {
        Debug.Log("Searching for player to remove");
        for (int i = 0; i < playerList.Count; i++)
        {
            if (playerList[i] == null || playerList[i].playerId.Value == playerId)
            {
                Debug.Log($"Removing player");
                playerList.RemoveAt(i);
                return;
            }
        }
    }

    public GameObject FindPlayerById(int id)
    {
        var players = playerList;
        foreach (var player in players)
        {
            if (player.playerId.Value == id)
            {
                return player.gameObject;
            }
        }
        Debug.LogError($"Incorrect Id entered: {id}");
        return null;
    }

    private void DoDawnTasks(object sender, EventArgs e)
    {
        if (DayNightCycle.Instance.currentDay > 1 && !DayNightCycle.Instance.isLoading)//if loading, DONT SAVE AGAIN LOL!
        {
            StartCoroutine(DoDailySave());
        }
    }

    private void DoNightTasks(object sender, EventArgs e)
    {
        if (DayNightCycle.Instance.dayType == DayNightCycle.DayType.BlackMoon && !DayNightCycle.Instance.isLoading)//Save when we start a black moon
        {
            StartCoroutine(DoDailySave());
        }
    }

    private IEnumerator DoDailySave()
    {
        if (!isServer)
        {
            yield break;
        }
        Announcer.SetText("Saving...");
        yield return new WaitForSeconds(1);
        Save();
    }

    public void ResetGame(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (!resetWarning && localPlayer != null)
            {
                Announcer.SetText("WARNING: HIT F9 AGAIN TO RESTART THE GAME", Color.red);
                resetWarning = true;
                Invoke(nameof(ResetWorldWarning), 3f);
            }
            else
            {
                Time.timeScale = 1;
                SceneManager.LoadScene(1);
            }
        }
    }

    public void ToggleGodMode(InputAction.CallbackContext context)
    {
        if (context.performed && Application.isEditor)
        {
            if (!playerMain.godMode)
            {
                Announcer.SetText("GOD MODE ENABLED");
                playerMain.hpManager.RestoreHealth(9999);
                playerMain.healthBar.SetHealth(playerMain.hpManager.currentHealth);
                playerMain.godMode = true;
            }
            else
            {
                Announcer.SetText("GOD MODE DISABLED");
                playerMain.godMode = false;
            }
        }
    }

    public void ToggleGodMode(bool isForced = false)
    {
        if (!Application.isEditor && !isForced)
        {
            return;
        }
        if (!playerMain.godMode)
        {
            Announcer.SetText("GOD MODE ENABLED");
            playerMain.hpManager.RestoreHealth(9999);
            playerMain.healthBar.SetHealth(playerMain.hpManager.currentHealth);
            playerMain.godMode = true;
        }
        else
        {
            Announcer.SetText("GOD MODE DISABLED");
            playerMain.godMode = false;
        }
    }

    public void ToggleSpeedMode(InputAction.CallbackContext context)
    {
        if (!Application.isEditor)
        {
            return;
        }
        if (context.performed)
        {
            if (fastForward)
            {
                Announcer.SetText("SUPER SPEED DISABLED");
                Time.timeScale = 1;
                fastForward = false;
            }
            else
            {
                Announcer.SetText("SUPER SPEED ENABLED");
                Time.timeScale = 5;
                fastForward = true;
            }
        }
    }

    public void ToggleSpeedMode(bool forced = false)
    {
        if (!Application.isEditor && !forced)
        {
            //return;
        }
        if (fastForward)
        {
            Announcer.SetText("SUPER SPEED DISABLED");
            Time.timeScale = 1;
            fastForward = false;
        }
        else
        {
            Announcer.SetText("SUPER SPEED ENABLED");
            Time.timeScale = 5;
            fastForward = true;
        }
    }

    public void ToggleFreeCrafting(InputAction.CallbackContext context)
    {
        if (!context.performed || !Application.isEditor)
        {
            return;
        }

        ToggleFreeCrafting();
    }

    public void ToggleFreeCrafting()
    {
        if (!playerMain.freeCrafting)
        {
            Announcer.SetText("FREE CRAFTING ENABLED");
            playerMain.freeCrafting = true;
            playerMain.audio.Play("KilnLight1", localPlayer.transform.position, gameObject);
            playerMain.inventory.RefreshInventory();
        }
        else
        {
            Announcer.SetText("FREE CRAFTING DISABLED");
            playerMain.freeCrafting = false;
            playerMain.audio.Stop("KilnLight1");
            playerMain.audio.Play("KilnOut", localPlayer.transform.position, gameObject);
            playerMain.inventory.RefreshInventory();
        }
    }

    public void OnToggleFreeStuff(InputAction.CallbackContext context)
    {
        if (context.performed)//cheats
        {
            Time.timeScale = .1f;
            return;

            gameUI.SetActive(!gameUI.activeSelf);
            return;

            Announcer.SetText("ITEMS SPAWNED");
            StartCoroutine(NightEventManager.Instance.SummonDepthWalkers(true));
            return;
        }
    }

    public void OnToggleCraftingButtonDown(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OpenCloseCraftingTab();
        }
    }

    public void OnToggleJournalButtonDown(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ToggleJournal();
        }
    }

    public void OnTogglePauseButtonDown(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            TogglePause();
        }
    }

    public void OnToggleRetry(InputAction.CallbackContext context)
    {
        if (context.performed && playerMain.StateMachine.currentPlayerState == playerMain.deadState)
        {
            if (difficulty == DifficultyOptions.hardcore)
            {
                return;
            }

            localPlayer.transform.position = playerHome;
            playerMain.hpManager.SetCurrentHealth(playerMain.maxHealth/4);
            playerMain.hungerManager.SetHunger(playerMain.maxHunger/4);
            playerMain.healthBar.SetHealth(playerMain.hpManager.currentHealth);
            playerMain.StateMachine.ChangeState(playerMain.defaultState, true);
            playerMain.GetComponent<TemperatureReceiver>().ResetTemperature();

            if (playerMain.speedRoutine != null)
            {
                StopCoroutine(playerMain.speedRoutine);
            }
            playerMain.speedMult = 1;
            playerMain.playerAnimator.Rebind();
            playerMain.playerAnimator.Update(0f);
            playerMain.playerAnimator.Play("Front_Idle", 0, 0f);

            playerMain.playerSideAnimator.Rebind();
            playerMain.playerSideAnimator.Update(0f);
            playerMain.playerSideAnimator.Play("Side_Idle", 0, 0f);

            playerMain.playerBackAnimator.Rebind();
            playerMain.playerBackAnimator.Update(0f);
            playerMain.playerBackAnimator.Play("Side_Idle", 0, 0f);
        }
    }

    public void ToggleFullScreen(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (Screen.fullScreenMode == FullScreenMode.FullScreenWindow)
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
            }
            else
            {
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
            } 
        }
    }

    public void ToggleShadows(InputAction.CallbackContext context)
    {
        if (DayNightCycle.Instance.globalLight.shadows == LightShadows.None)
        {
            DayNightCycle.Instance.globalLight.shadows = LightShadows.Hard;
        }
        else
        {
            DayNightCycle.Instance.globalLight.shadows = LightShadows.None;
        }
    }

    public void OpenCloseCraftingTab()
    {
        if (subMenuOpen || pauseMenu.activeSelf)
        {
            return;
        }

        if (crafterMenuOpen)
        {
            craftingUIanimator.SetBool("Open", false);
            craftingUIanimator.SetBool("Close", true);
            crafterMenuOpen = false;
        }
        else
        {
            craftingUIanimator.SetBool("Open", true);
            craftingUIanimator.SetBool("Close", false);
            crafterMenuOpen = true;
        }

        if (crafterMenuOpen)
        {
            Camera_Behavior.Instance.LockCursor(false);
        }
        else if (!inventoryScreen.activeSelf)
        {
            Camera_Behavior.Instance.LockCursor(true);
        }
        
    }

    public void ToggleJournal()
    {
        if (DebugController.Instance.showConsole)
        {
            return;
        }
        if (!subMenuOpen)
        {
            journal.SetActive(!journal.activeSelf);
            TogglePause(true);
            if (!journal.activeSelf)
            {
                CheckIfNewEntrySeen();
                pauseMenu.transform.localScale = new Vector3(.75f, .75f, .75f);
            }
            else
            {
                journal.GetComponentInParent<UI_JournalBehavior>().CheckIfNewEntrySeen();
            }
        }
        else
        {
            TogglePause();
        }
    }

    public void JournalPageRight(InputAction.CallbackContext context)
    {
        if (context.performed && journal.activeSelf)
        {
            journalBehavior.PageRight();
        }
    }

    public void JournalPageLeft(InputAction.CallbackContext context)
    {
        if (context.performed && journal.activeSelf)
        {
            journalBehavior.PageLeft();
        }
    }

    public void ToggleInventory()
    {
        if (!subMenuOpen && !pauseMenu.activeSelf)
        {
            inventoryScreen.SetActive(!inventoryScreen.activeSelf);

            if (inventoryScreen.activeSelf)//leave cursor if we wanna continue crafting
            {
                Camera_Behavior.Instance.LockCursor(false);
            }
            else if (!crafterMenuOpen)
            {
                Camera_Behavior.Instance.LockCursor(true);

                //foreach(var slot in UI_ItemSlotController.Instance)
            }
        }
        if (!inventoryScreen.activeSelf)
        {
            UI_ItemSlotController.Instance.ShutAllContainers();
            inventoryGroup.localScale = Vector3.one;
            var newPos = inventoryGroup.anchoredPosition;
            newPos.y = 135;
            inventoryGroup.anchoredPosition = newPos;
            var homePos = HomeArrow.Instance.GetComponent<RectTransform>().anchoredPosition;
            homePos.y = 25;
            HomeArrow.Instance.GetComponent<RectTransform>().anchoredPosition = homePos;
        }
        else
        {
            inventoryGroup.localScale = Vector3.one * 1.25f;
            var newPos = inventoryGroup.anchoredPosition;
            newPos.y = 180;
            inventoryGroup.anchoredPosition = newPos;
            var homePos = HomeArrow.Instance.GetComponent<RectTransform>().anchoredPosition;
            homePos.y = 200;
            HomeArrow.Instance.GetComponent<RectTransform>().anchoredPosition = homePos;
        }
    }

    public void TogglePause(bool openJournal = false)
    {
        if (subMenuOpen || inventoryScreen.activeSelf)
        {
            subMenuOpen = false;
            optionsMenu.SetActive(false);
            helpMenu.SetActive(false);
            controlsMenu.SetActive(false);
            journal.SetActive(false);
            CheckIfNewEntrySeen();
            //pauseMenu.SetActive(true);
            inventoryScreen.SetActive(false);

            if (crafterMenuOpen)
            {
                OpenCloseCraftingTab();
            }

            pauseMenu.SetActive(true);
            pauseMenu.transform.localScale = new Vector3(.75f, .75f, .75f);
        }
        else if (!pauseMenu.activeSelf)
        {
            dayCountTxt.text = $"Day {DayNightCycle.Instance.currentDay}";
            musicPlayer.audio.Pause("Music1");
            musicPlayer.audio.Pause("Music2");
            musicPlayer.audio.Pause("Music3");
            musicPlayer.audio.Pause("Music4");
            musicPlayer.audio.Pause("Battle");
            musicPlayer.audio.Pause("BattleLoop");
            pauseMenu.SetActive(true);
            if (openJournal)
            {
                pauseMenu.transform.localScale = new Vector3(.5f, .5f, .5f);
            }
            if (!multiplayerEnabled)
            {
                Time.timeScale = 0f;
            }
        }
        else
        {
            journal.SetActive(false);
            pauseMenu.SetActive(false);
            pauseMenu.transform.localScale = new Vector3(.75f, .75f, .75f);

            CheckIfNewEntrySeen();

            Time.timeScale = 1f;
            subMenuOpen = false;
            fastForward = false;
            musicPlayer.audio.UnPause("Music1");
            musicPlayer.audio.UnPause("Music2");
            musicPlayer.audio.UnPause("Music3");
            musicPlayer.audio.UnPause("Music4");
            musicPlayer.audio.UnPause("Battle");
            musicPlayer.audio.UnPause("BattleLoop");
        }
        Camera_Behavior.Instance.LockCursor(!pauseMenu.activeSelf);
    }

    private void CheckIfNewEntrySeen()
    {
        if (UI_JournalBehavior.Instance.entrySeen)
        {
            if (UI_JournalBehavior.Instance.newEntry != null)
            {
                UI_JournalBehavior.Instance.newEntry.color = Color.black;
            }
            UI_JournalBehavior.Instance.entrySeen = false;
            UI_JournalBehavior.Instance.newEntry = null;
        }
    }

    public void SetSubMenuBool(bool open)
    {
        subMenuOpen = open;
    }

    public void AttemptToClearSaveData()
    {
        if (!eraseWarning)
        {
            Announcer.SetText("WARNING: CLICK BUTTON AGAIN TO CLEAR ALL SAVE DATA", Color.red);
            eraseWarning = true;
            Invoke(nameof(ResetEraseWarning), 3f);
        }
        else
        {
            ClearAllSaveData();
        }
    }
    public void ExitGame()
    {
        if (!isServer && multiplayerEnabled)
        {
            SendClientPlayerSaveDataToServer();
        }

        if (playerMain.GetComponent<HealthManager>().currentHealth > 0)
        {
            Save();
            closedGameNormally = true;
        }
        Application.Quit();
    }

    private void OnApplicationQuit()
    {
        if (!isServer && multiplayerEnabled)
        {
            SendClientPlayerSaveDataToServer();
        }

        if (dayCycle.currentDay > 1 && closedGameNormally)
        {
            Save();
        }
    }

    private void ResetEraseWarning()
    {
        eraseWarning = false;
    }

    private void ResetWorldWarning()
    {
        resetWarning = false;
    }

    public void LoseSaveFiles()
    {
        if (Application.isEditor)
        {
            if (Directory.Exists(Application.persistentDataPath + "/SaveFiles/EDITORSAVES"))
            {
                Directory.Delete(Application.persistentDataPath + "/SaveFiles/EDITORSAVES", true);
            }
        }
        else
        {
            if (Directory.Exists(Application.persistentDataPath + "/SaveFiles"))
            {
                Directory.Delete(Application.persistentDataPath + "/SaveFiles", true);
            }
        }
    }

    public void ClearAllSaveData()
    {
        PlayerPrefs.DeleteAll();
        File.Delete(tileSaveFileName);
        File.Delete(playerInfoSaveFileName);
        File.Delete(worldSeedFileName);
        File.Delete(worldMobsFileName);
        File.Delete(parasiteSaveFileName);
        File.Delete(journalSaveFileName);
        File.Delete(RecipeSaveController.Instance.recipeCraftedSaveFileName);
        File.Delete(RecipeSaveController.Instance.recipeDiscoverySaveFileName);
        Announcer.SetText("SAVA DATA ERASED");
        eraseWarning = false;
    }

    public void Save()
    {
        if (!isServer)
        {
            return;
        }

        //onSave?.Invoke(this, EventArgs.Empty);
        playerSave.playerPos = localPlayer.transform.position;
        playerSave.playerPos.y = 0;
        playerSave.health = localPlayer.GetComponentInParent<HealthManager>().currentHealth;
        playerSave.hunger = localPlayer.GetComponentInParent<HungerManager>().currentHunger;
        var adrenaline = playerMain.GetComponent<AdrenalineManager>();
        playerSave.adrenalineProgress = adrenaline.adrenalineProgress;
        playerSave.adrenalineCountdown = adrenaline.adrenalineCountdown;
        playerSave.inAdrenalineMode = adrenaline.inAdrenalineMode;
        playerSave.inSlowMode = adrenaline.inSlowMode;
        var ether = playerMain.GetComponent<EtherShardManager>();
        playerSave.shardReady = ether.shardReady;
        playerSave.shardProgress = ether.shardChargeProgress;
        playerSave.inEther = localPlayerMain.GetComponent<EtherShardManager>().inEther;
        playerMain.UnequipItem(Item.EquipType.HandGear);

        if (playerHasHome || playerHome != Vector3.zero)
        {
            playerSave.playerHasHome = true;
            playerSave.playerHomePos = playerHome;
        }
        else
        {
            playerSave.playerHasHome = false;
            playerSave.playerHomePos = Vector3.zero;
        }

        if (multiplayerEnabled && playerList.Count > 1)
        {
            SaveNonHostPlayerData();
        }

        SavePlayerInventory();
        //SavePlayerPlacedItems();
        SaveParasiteData();
        SaveObjects();
        SaveWorld();
        SaveTime();
        SaveWeather();
        SaveJournal();
        RecipeSaveController.Instance.SaveRecipes();
        Announcer.SetText("SAVED");
        PlayerPrefs.Save();

        Debug.Log($"SAVED POSITION: {playerSave.playerPos}");
    }

    private void SaveNonHostPlayerData()
    {
        foreach (var player in playerList)
        {
            if (player != null)
            {
                string playerSaveDirectory = "";
                if (Application.isEditor)
                {
                    playerSaveDirectory = $"{Application.persistentDataPath}/SaveFiles/EDITORSAVES/ServerPlayerSaves/{player.playerName}";
                }
                else
                {
                    playerSaveDirectory = $"{Application.persistentDataPath}/SaveFiles/ServerPlayerSaves/{player.playerName}";
                }

                if (!Directory.Exists(playerSaveDirectory))
                {
                    Directory.CreateDirectory(playerSaveDirectory);
                }
            }
        }
        ClientHelper.Instance.PreparePlayerSaveDataRPC();
    }

    public void SendClientPlayerSaveDataToServer()
    {
        string playerSaveDirectory = "";
        if (Application.isEditor)
        {
            playerSaveDirectory = $"{Application.persistentDataPath}/SaveFiles/EDITORSAVES/ServerPlayerSaves/{playerName}";
        }
        else
        {
            playerSaveDirectory = $"{Application.persistentDataPath}/SaveFiles/ServerPlayerSaves/{playerName}";
        }

        if (!Directory.Exists(playerSaveDirectory))
        {
            Directory.CreateDirectory(playerSaveDirectory);
        }

        ReadyPlayerSaveData();
    }

    public void ReadyPlayerSaveData()
    {
        var playerSave = new PlayerSaveData();
        playerSave.playerPos = localPlayerMain.transform.position;
        playerSave.health = localPlayerMain.GetComponent<HealthManager>().currentHealth;
        playerSave.hunger = localPlayerMain.GetComponent<HungerManager>().currentHunger;
        var adrenaline = localPlayerMain.GetComponent<AdrenalineManager>();
        playerSave.inAdrenalineMode = adrenaline.inAdrenalineMode;
        playerSave.inSlowMode = adrenaline.inSlowMode;
        playerSave.adrenalineProgress = adrenaline.adrenalineProgress;
        playerSave.adrenalineCountdown = adrenaline.adrenalineCountdown;
        var etherShard = localPlayerMain.GetComponent<EtherShardManager>();
        playerSave.inEther = etherShard.inEther;
        playerSave.shardProgress = etherShard.shardChargeProgress;
        playerSave.shardReady = etherShard.shardReady;
        playerSave.playerHasHome = playerHasHome;
        playerSave.playerHomePos = playerHome;

        var playerInv = localPlayerMain.inventory;
        for (int i = 0; i < playerInv.GetItemList().Length; i++)
        {
            if (playerInv.GetItemList()[i] != null)
            {
                playerSave.playerInvTypes.Add(i, playerInv.GetItemList()[i].itemSO.itemID);
                playerSave.playerInvAmounts.Add(i, playerInv.GetItemList()[i].amount);
                playerSave.playerInvDurabilities.Add(i, playerInv.GetItemList()[i].uses);
                playerSave.playerInvAmmo.Add(i, playerInv.GetItemList()[i].ammo);

                if (playerInv.GetItemList()[i].containedItems != null && playerInv.GetItemList()[i].containedItems.Length > 0)
                {
                    int[] containedTypes = new int[playerInv.GetItemList()[i].containedItems.Length];

                    for (int j = 0; j < playerInv.GetItemList()[i].containedItems.Length; j++)
                    {
                        if (playerInv.GetItemList()[i].containedItems[j] != null)
                        {
                            containedTypes[j] = (playerInv.GetItemList()[i].containedItems[j].itemSO.itemID);
                        }
                    }
                    containedTypes.Reverse();
                    playerSave.playerInvContainedTypes.Add(i, containedTypes);
                }
            }
            else//if null
            {
                playerSave.playerInvTypes.Add(i, -1);//if item is null, save empty string, and skip this slot when we load
            }
        }

        if (localPlayerMain.equipmentManager.handItem != null)//handslot
        {
            playerSave.handItemType = localPlayerMain.equipmentManager.handItem.itemSO.itemID;
            playerSave.handItemAmount = localPlayerMain.equipmentManager.handItem.amount;
            playerSave.handItemUses = localPlayerMain.equipmentManager.handItem.uses;
            playerSave.handItemAmmo = localPlayerMain.equipmentManager.handItem.ammo;
        }
        else
        {
            playerSave.handItemType = -1;
        }

        if (localPlayerMain.equipmentManager.headItem != null)//headslot
        {
            playerSave.headItemType = localPlayerMain.equipmentManager.headItem.itemSO.itemID;
            playerSave.headItemAmount = localPlayerMain.equipmentManager.headItem.amount;
            playerSave.headItemUses = localPlayerMain.equipmentManager.headItem.uses;
            playerSave.headItemAmmo = localPlayerMain.equipmentManager.headItem.ammo;
        }
        else
        {
            playerSave.headItemType = -1;
        }

        if (localPlayerMain.equipmentManager.chestItem != null)//chestslot
        {
            playerSave.chestItemType = localPlayerMain.equipmentManager.chestItem.itemSO.itemID;
            playerSave.chestItemAmount = localPlayerMain.equipmentManager.chestItem.amount;
            playerSave.chestItemUses = localPlayerMain.equipmentManager.chestItem.uses;
            playerSave.chestItemAmmo = localPlayerMain.equipmentManager.chestItem.ammo;
        }
        else
        {
            playerSave.chestItemType = -1;
        }

        if (localPlayerMain.equipmentManager.legsItem != null)
        {
            playerSave.legsItemType = localPlayerMain.equipmentManager.legsItem.itemSO.itemID;
            playerSave.legsItemAmount = localPlayerMain.equipmentManager.legsItem.amount;
            playerSave.legsItemUses = localPlayerMain.equipmentManager.legsItem.uses;
            playerSave.legsItemAmmo = localPlayerMain.equipmentManager.legsItem.ammo;
        }
        else
        {
            playerSave.legsItemType = -1;
        }

        if (localPlayerMain.equipmentManager.feetItem != null)
        {
            playerSave.feetItemType = localPlayerMain.equipmentManager.feetItem.itemSO.itemID;
            playerSave.feetItemAmount = localPlayerMain.equipmentManager.feetItem.amount;
            playerSave.feetItemUses = localPlayerMain.equipmentManager.feetItem.uses;
            playerSave.feetItemAmmo = localPlayerMain.equipmentManager.feetItem.ammo;
        }
        else
        {
            playerSave.feetItemType = -1;
        }

        playerSave.mobRide = localPlayerMain.mobRide;

        ClientHelper.Instance.SendPlayerSaveDataRPC(playerSave, playerName);
    }

    public void ReceivePlayerSaveData(PlayerSaveData playerSave, string playerName)
    {
        Debug.Log($"saving data for {playerName}");
        string playerSaveFile = "";
        if (Application.isEditor)
        {
            playerSaveFile = $"{Application.persistentDataPath}/SaveFiles/EDITORSAVES/ServerPlayerSaves/{playerName}/PlayerInfo.json";
        }
        else
        {
            playerSaveFile = $"{Application.persistentDataPath}/SaveFiles/ServerPlayerSaves/{playerName}/PlayerInfo.json";
        }
            
        var playerSaveJson = JsonConvert.SerializeObject(playerSave, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(playerSaveFile, string.Empty);
        File.WriteAllText(playerSaveFile, playerSaveJson);
    }

    private void RequestClientSaveData(ulong clientID, string playerName)
    {
        ClientHelper.Instance.RequestClientSaveDataRPC(clientID, playerName);
    }

    public void SendClientSaveData(ulong clientID, string playerName)
    {
        Debug.Log($"Sending save data to: {playerName}");
        string playerSaveFile = "";
        if (Application.isEditor)
        {
            playerSaveFile = $"{Application.persistentDataPath}/SaveFiles/EDITORSAVES/ServerPlayerSaves/{playerName}/PlayerInfo.json";
        }
        else
        {
            playerSaveFile = $"{Application.persistentDataPath}/SaveFiles/ServerPlayerSaves/{playerName}/PlayerInfo.json";
        }

        if (File.Exists(playerSaveFile))
        {
            var playerSaveJson = File.ReadAllText(playerSaveFile);
            var playerJsonSave = JsonConvert.DeserializeObject<PlayerSaveData>(playerSaveJson);
            var playerSave = playerJsonSave;

            ClientHelper.Instance.BeginSendClientSaveData(playerSave, clientID);
        }
        else
        {
            Debug.Log($"Client has no save data with player name: {playerName}");
        }
    }

    public void LoadNewClientSaveData(PlayerSaveData playerSave)
    {
        Debug.Log("Loading new data!");

        localPlayer.GetComponent<PlayerMain>().hpManager.currentHealth = playerSave.health;
        localPlayer.GetComponent<PlayerMain>().healthBar.SetHealth(playerSave.health);
        localPlayer.GetComponent<HungerManager>().currentHunger = playerSave.hunger;
        localPlayerMain.rb.MovePosition(playerSave.playerPos);
        localPlayerMain.transform.position = playerSave.playerPos;
        var adrenaline = playerMain.GetComponent<AdrenalineManager>();

        adrenaline.ResetAdrenaline();
        adrenaline.adrenalineReady = false;
        adrenaline.adrenalineProgress = playerSave.adrenalineProgress;
        adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
        adrenaline.inAdrenalineMode = playerSave.inAdrenalineMode;
        adrenaline.inSlowMode = playerSave.inSlowMode;

        var ether = playerMain.GetComponent<EtherShardManager>();
        ether.ResetUI();
        ether.shardReady = playerSave.shardReady;
        if (playerSave.shardReady)
        {
            ether.FullyCharged();
        }
        ether.shardChargeProgress = 0;
        ether.AddCharge(playerSave.shardProgress);

        if (playerSave.inEther)
        {
            localPlayer.GetComponent<EtherShardManager>().EnterEtherMode();
            EtherShardManager.SendToEther(localPlayer, false, true);
        }

        if (playerSave.inAdrenalineMode)
        {
            StartCoroutine(adrenaline.StartAdrenaline());
            adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
        }

        if (playerSave.inSlowMode)
        {
            StartCoroutine(adrenaline.LeaveAdrenaline());
            adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
        }

        if (playerSave.playerHasHome)
        {
            localPlayerMain.SetBeacon(playerSave.playerHomePos);
        }

        if (playerMain.mobRide != null)
        {
            playerMain.UnrideCreature();
        }

        if (playerSave.mobRide != null)
        {
            playerMain.mobRide = playerSave.mobRide;
            var mob = RealMob.SpawnMob(transform.position, new Mob { mobSO = MobObjArray.Instance.SearchMobList(playerSave.mobRide.mobType) });
            mob.mobSaveData = playerMain.mobRide;
            playerMain.RideCreature(mob);
        }

        int i = 0;
        while (i < localPlayer.GetComponent<PlayerMain>().inventory.GetItemList().Length)//each item in inventory
        {
            if (playerSave.playerInvTypes.ContainsKey(i))
            {
                playerSave.playerInvTypes.TryGetValue(i, out int itemType);
                playerSave.playerInvAmounts.TryGetValue(i, out int itemAmount);
                playerSave.playerInvDurabilities.TryGetValue(i, out int itemUses);
                playerSave.playerInvAmmo.TryGetValue(i, out int itemAmmo);
                playerSave.playerInvContainedTypes.TryGetValue(i, out int[] containedTypes);

                if (itemType == -1)
                {
                    //do nothing
                }
                else
                {
                    localPlayer.GetComponent<PlayerMain>().inventory.GetItemList()[i] = new Item
                    {
                        itemSO = ItemObjectArray.Instance.SearchItemList(itemType),
                        amount = itemAmount,
                        uses = itemUses,
                        ammo = itemAmmo,
                        equipType = ItemObjectArray.Instance.SearchItemList(itemType).equipType,
                        containedItems = new Item[ItemObjectArray.Instance.SearchItemList(itemType).maxStorageSpace]
                    };

                    if (containedTypes != null && containedTypes.Length > 0)
                    {
                        for (int j = 0; j < containedTypes.Length; j++)
                        {
                            if (containedTypes[j] != -1)
                            {
                                localPlayer.GetComponent<PlayerMain>().inventory.GetItemList()[i].containedItems[j] = new Item
                                {
                                    itemSO = ItemObjectArray.Instance.SearchItemList(containedTypes[j]),
                                    amount = 1,
                                };
                            }
                        }
                    }
                }
            }
            i++;
        }

        if (playerSave.headItemType != -1)
        {
            localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerSave.headItemType), amount = playerSave.headItemAmount, uses = playerSave.headItemUses, ammo = playerSave.headItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerSave.headItemType).equipType });
        }

        if (playerSave.chestItemType != -1)
        {
            localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerSave.chestItemType), amount = playerSave.chestItemAmount, uses = playerSave.chestItemUses, ammo = playerSave.chestItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerSave.chestItemType).equipType });
        }

        if (playerSave.legsItemType != -1)
        {
            localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerSave.legsItemType), amount = playerSave.legsItemAmount, uses = playerSave.legsItemUses, ammo = playerSave.legsItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerSave.legsItemType).equipType });
        }

        if (playerSave.feetItemType != -1)
        {
            localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerSave.feetItemType), amount = playerSave.feetItemAmount, uses = playerSave.feetItemUses, ammo = playerSave.feetItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerSave.feetItemType).equipType });
        }

        localPlayer.GetComponent<PlayerMain>().uiInventory.RefreshInventoryItems();
    }

    public void TryToLoad()//called from button
    {
        if (difficulty == DifficultyOptions.hardcore)
        {
            Announcer.SetText("CANNOT LOAD ON HARDCORE!", Color.red);
            return;
        }
        Load();
    }

    private IEnumerator WaitToLoad()
    {
        yield return new WaitForSeconds(.1f);
        Load();
    }

    public void Load()
    {
        if (File.Exists(playerInfoSaveFileName))
        {
            //reset renderer stuff
            RenderSettings.fogDensity = 0.025f;

            if (playerMain.StateMachine.currentPlayerState == playerMain.deadState)
            {
                playerMain.StateMachine.ChangeState(playerMain.defaultState, true);
            }

            var playerSaveJson = File.ReadAllText(playerInfoSaveFileName);
            var playerJsonSave = JsonConvert.DeserializeObject<PlayerSaveData>(playerSaveJson);
            playerSave = playerJsonSave;

            playerMain.enemyList.Clear();

            localPlayer.GetComponent<PlayerMain>().hpManager.currentHealth = playerSave.health;
            localPlayer.GetComponent<PlayerMain>().healthBar.SetHealth(playerSave.health);
            localPlayer.GetComponent<HungerManager>().currentHunger = playerSave.hunger;
            localPlayerMain.rb.MovePosition(playerSave.playerPos);
            localPlayerMain.transform.position = playerSave.playerPos;
            var adrenaline = playerMain.GetComponent<AdrenalineManager>();

            adrenaline.ResetAdrenaline();
            adrenaline.adrenalineReady = false;
            adrenaline.adrenalineProgress = playerSave.adrenalineProgress;
            adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
            adrenaline.inAdrenalineMode = playerSave.inAdrenalineMode;
            adrenaline.inSlowMode = playerSave.inSlowMode;

            var ether = playerMain.GetComponent<EtherShardManager>();
            ether.ResetUI();
            ether.shardReady = playerSave.shardReady;
            if (playerSave.shardReady)
            {
                ether.FullyCharged();
            }
            ether.shardChargeProgress = 0;
            ether.AddCharge(playerSave.shardProgress);
            
            if (playerSave.inEther)
            {
                localPlayer.GetComponent<EtherShardManager>().EnterEtherMode();
                EtherShardManager.SendToEther(localPlayer, false, true);
            }

            if (playerSave.inAdrenalineMode)
            {
                StartCoroutine(adrenaline.StartAdrenaline());
                adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
            }

            if (playerSave.inSlowMode)
            {
                StartCoroutine(adrenaline.LeaveAdrenaline());
                adrenaline.adrenalineCountdown = playerSave.adrenalineCountdown;
            }

            if (playerSave.playerHasHome)
            {
                localPlayerMain.SetBeacon(playerSave.playerHomePos);
            }

            //playerMain.chunkPosition = new int[] { Mathf.RoundToInt(localPlayer.transform.position.x / 25), Mathf.RoundToInt(localPlayer.transform.position.z / 25) };

            //player.gameObject.GetComponent<PlayerController>().ChangeTarget(playerPos);
            LoadPlayerInventory();
            //LoadPlayerPlacedItems();
            LoadWorld();
            //LoadObjects();
            LoadparasiteData();
            LoadTime();
            LoadWeather();
            LoadJournal();
            RecipeSaveController.Instance.LoadRecipes();
            TogglePause();
            onLoad?.Invoke(this, EventArgs.Empty);
            Announcer.SetText("LOADED");
        }
        else
        {
            Announcer.SetText("ERROR: SAVE NOT FOUND", Color.red);
        }
    }

    private void SavePlayerInventory()
    {
        playerSave.playerInvTypes.Clear();
        playerSave.playerInvDurabilities.Clear();
        playerSave.playerInvAmounts.Clear();
        playerSave.playerInvAmmo.Clear();
        playerSave.playerInvContainedTypes.Clear();
        localPlayer.GetComponent<PlayerMain>().StopHoldingItem();
        Inventory playerInv = localPlayer.GetComponent<PlayerMain>().inventory;
        PlayerMain main = localPlayer.GetComponent<PlayerMain>();

        main.uiInventory.CloseContainers();

        playerSave.difficulty = (int)difficulty;

        if (playerMain.mobRide != null)
        {
            playerSave.mobRide = playerMain.mobRide;
        }
        else
        {
            playerSave.mobRide = null;
        }

        for (int i = 0; i < playerInv.GetItemList().Length; i++)
        {
            if (playerInv.GetItemList()[i] != null)
            {
                playerSave.playerInvTypes.Add(i, playerInv.GetItemList()[i].itemSO.itemID);
                playerSave.playerInvAmounts.Add(i, playerInv.GetItemList()[i].amount);
                playerSave.playerInvDurabilities.Add(i, playerInv.GetItemList()[i].uses);
                playerSave.playerInvAmmo.Add(i, playerInv.GetItemList()[i].ammo);

                if (playerInv.GetItemList()[i].containedItems != null && playerInv.GetItemList()[i].containedItems.Length > 0)
                {
                    int[] containedTypes = new int[playerInv.GetItemList()[i].containedItems.Length];

                    for (int j = 0; j < playerInv.GetItemList()[i].containedItems.Length; j++)
                    {
                        if (playerInv.GetItemList()[i].containedItems[j] != null)
                        {
                            containedTypes[j] = (playerInv.GetItemList()[i].containedItems[j].itemSO.itemID);
                        }
                    }
                    containedTypes.Reverse();
                    playerSave.playerInvContainedTypes.Add(i, containedTypes);
                }
            }
            else//if null
            {
                playerSave.playerInvTypes.Add(i, -1);//if item is -1, save empty string, and skip this slot when we load
            }
        }
        if (localPlayer.GetComponent<PlayerMain>().equipmentManager.handItem != null)//handslot
        {
            playerSave.handItemType = main.equipmentManager.handItem.itemSO.itemID;
            playerSave.handItemAmount = main.equipmentManager.handItem.amount;
            playerSave.handItemUses = main.equipmentManager.handItem.uses;
            playerSave.handItemAmmo = main.equipmentManager.handItem.ammo;
        }
        else
        {
            playerSave.handItemType = -1;
        }

        if (localPlayer.GetComponent<PlayerMain>().equipmentManager.headItem != null)//headslot
        {
            playerSave.headItemType = main.equipmentManager.headItem.itemSO.itemID;
            playerSave.headItemAmount = main.equipmentManager.headItem.amount;
            playerSave.headItemUses = main.equipmentManager.headItem.uses;
            playerSave.headItemAmmo = main.equipmentManager.headItem.ammo;
        }
        else
        {
            playerSave.headItemType = -1;
        }

        if (localPlayer.GetComponent<PlayerMain>().equipmentManager.chestItem != null)//chestslot
        {
            playerSave.chestItemType = main.equipmentManager.chestItem.itemSO.itemID;
            playerSave.chestItemAmount = main.equipmentManager.chestItem.amount;
            playerSave.chestItemUses = main.equipmentManager.chestItem.uses;
            playerSave.chestItemAmmo = main.equipmentManager.chestItem.ammo;
        }
        else
        {
            playerSave.chestItemType = -1;
        }

        if (localPlayer.GetComponent<PlayerMain>().equipmentManager.legsItem != null)
        {
            playerSave.legsItemType = main.equipmentManager.legsItem.itemSO.itemID;
            playerSave.legsItemAmount = main.equipmentManager.legsItem.amount;
            playerSave.legsItemUses = main.equipmentManager.legsItem.uses;
            playerSave.legsItemAmmo = main.equipmentManager.legsItem.ammo;
        }
        else
        {
            playerSave.legsItemType = -1;
        }

        if (localPlayer.GetComponent<PlayerMain>().equipmentManager.feetItem != null)
        {
            playerSave.feetItemType = main.equipmentManager.feetItem.itemSO.itemID;
            playerSave.feetItemAmount = main.equipmentManager.feetItem.amount;
            playerSave.feetItemUses = main.equipmentManager.feetItem.uses;
            playerSave.feetItemAmmo = main.equipmentManager.feetItem.ammo;
        }
        else
        {
            playerSave.feetItemType = -1;
        }

        var playerSaveJson = JsonConvert.SerializeObject(playerSave, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(playerInfoSaveFileName, string.Empty);
        File.WriteAllText(playerInfoSaveFileName, playerSaveJson);
    }

    private void LoadPlayerInventory()
    {
        int i = 0;
        localPlayer.GetComponent<PlayerMain>().inventory.ClearArray();
        localPlayer.GetComponent<PlayerMain>().UnequipItem(Item.EquipType.HandGear, false);
        localPlayer.GetComponent<PlayerMain>().UnequipItem(Item.EquipType.HeadGear, false);
        localPlayer.GetComponent<PlayerMain>().UnequipItem(Item.EquipType.ChestGear, false);
        localPlayer.GetComponent<PlayerMain>().UnequipItem(Item.EquipType.LegGear, false);
        localPlayer.GetComponent<PlayerMain>().UnequipItem(Item.EquipType.FootGear, false);
        localPlayer.GetComponent<PlayerMain>().heldItem = null;
        localPlayer.GetComponent<PlayerMain>().StopHoldingItem();//save held item later im lazy
        localPlayer.GetComponent<PlayerMain>().inventory.ClearArray();

        if (File.Exists(playerInfoSaveFileName))
        {
            var playerSaveJson = File.ReadAllText(playerInfoSaveFileName);
            var playerJsonSave = JsonConvert.DeserializeObject<PlayerSaveData>(playerSaveJson);

            difficulty = (DifficultyOptions)playerJsonSave.difficulty;

            if (playerMain.mobRide != null)
            {
                playerMain.UnrideCreature();
            }

            if (playerJsonSave.mobRide != null)
            {
                playerMain.mobRide = playerJsonSave.mobRide;
                var mob = RealMob.SpawnMob(transform.position, new Mob { mobSO = MobObjArray.Instance.SearchMobList(playerJsonSave.mobRide.mobType) });
                mob.mobSaveData = playerMain.mobRide;
                playerMain.RideCreature(mob);
            }

            while (i < localPlayer.GetComponent<PlayerMain>().inventory.GetItemList().Length)//each item in inventory
            {
                if (playerJsonSave.playerInvTypes.ContainsKey(i))
                {
                    playerJsonSave.playerInvTypes.TryGetValue(i, out int itemType);
                    playerJsonSave.playerInvAmounts.TryGetValue(i, out int itemAmount);
                    playerJsonSave.playerInvDurabilities.TryGetValue(i, out int itemUses);
                    playerJsonSave.playerInvAmmo.TryGetValue(i, out int itemAmmo);
                    playerJsonSave.playerInvContainedTypes.TryGetValue(i, out int[] containedTypes);
                    
                    if (itemType == -1)
                    {
                        //do nothing
                    }
                    else
                    {
                        localPlayer.GetComponent<PlayerMain>().inventory.GetItemList()[i] = new Item
                        {
                            itemSO = ItemObjectArray.Instance.SearchItemList(itemType),
                            amount = itemAmount,
                            uses = itemUses,
                            ammo = itemAmmo,
                            equipType = ItemObjectArray.Instance.SearchItemList(itemType).equipType,
                            containedItems = new Item[ItemObjectArray.Instance.SearchItemList(itemType).maxStorageSpace]                            
                        };

                        if (containedTypes != null && containedTypes.Length > 0)
                        {
                            for (int j = 0; j < containedTypes.Length; j++)
                            {
                                if (containedTypes[j] != -1)
                                {
                                    localPlayer.GetComponent<PlayerMain>().inventory.GetItemList()[i].containedItems[j] = new Item
                                    {
                                        itemSO = ItemObjectArray.Instance.SearchItemList(containedTypes[j]),
                                        amount = 1,
                                    };
                                }
                            }
                        }
                    }
                }
                i++;
            }

            if (playerJsonSave.handItemType != -1)
            {
                //dont load hand item anymore since they share itemslots
                //player.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerJsonSave.handItemType), amount = playerJsonSave.handItemAmount, uses = playerJsonSave.handItemUses, ammo = playerJsonSave.handItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerJsonSave.handItemType).equipType }, playerMain.handSlot);
            }

            if (playerJsonSave.headItemType != -1)
            {
                localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerJsonSave.headItemType), amount = playerJsonSave.headItemAmount, uses = playerJsonSave.headItemUses, ammo = playerJsonSave.headItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerJsonSave.headItemType).equipType });
            }

            if (playerJsonSave.chestItemType != -1)
            {
                localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerJsonSave.chestItemType), amount = playerJsonSave.chestItemAmount, uses = playerJsonSave.chestItemUses, ammo = playerJsonSave.chestItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerJsonSave.chestItemType).equipType });
            }

            if (playerJsonSave.legsItemType != -1)
            {
                localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerJsonSave.legsItemType), amount = playerJsonSave.legsItemAmount, uses = playerJsonSave.legsItemUses, ammo = playerJsonSave.legsItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerJsonSave.legsItemType).equipType });
            }

            if (playerJsonSave.feetItemType != -1)
            {
                localPlayer.GetComponent<PlayerMain>().EquipItem(new Item { itemSO = ItemObjectArray.Instance.SearchItemList(playerJsonSave.feetItemType), amount = playerJsonSave.feetItemAmount, uses = playerJsonSave.feetItemUses, ammo = playerJsonSave.feetItemAmmo, equipType = ItemObjectArray.Instance.SearchItemList(playerJsonSave.feetItemType).equipType });
            }

            localPlayer.GetComponent<PlayerMain>().uiInventory.RefreshInventoryItems();
        }
        else
        {
            Debug.LogError("No player data found");
        }
    }

    private void SavePlayerPlacedItems()
    {
        var itemList = new List<ItemsSaveData>();
        foreach (GameObject _obj in GameObject.FindGameObjectsWithTag("Item"))
        {
            if (!_obj.transform.parent)//if we ever give them a parent... CHANGE THIS!
            {
                _obj.GetComponent<RealItem>().Save();
                itemList.Add(_obj.GetComponent<RealItem>().item.itemData);
            }
        }

        var itemSaveJson = JsonConvert.SerializeObject(itemList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(itemsSaveFileName, string.Empty);
        File.WriteAllText(itemsSaveFileName, itemSaveJson);
    }

    private void LoadPlayerPlacedItems()
    {
        foreach(GameObject _obj in GameObject.FindGameObjectsWithTag("Item"))
        {
            if (!_obj.transform.parent)
            {
                Destroy(_obj);
            }
        }

        if (File.Exists(itemsSaveFileName))
        {
            var itemSavesJson = File.ReadAllText(itemsSaveFileName);
            var itemSaves = JsonConvert.DeserializeObject<List<ItemsSaveData>>(itemSavesJson);

            foreach (var save in itemSaves)
            {
                if (save.itemType != "NULL")
                {
                    //var item = RealItem.SpawnRealItem(save.pos, save, true);

                    /*if (item.item.itemSO.canStoreItems)
                    {
                        item.item.containedItems = new Item[item.item.itemSO.maxStorageSpace];
                    }

                    if (save.containedTypes != null)
                    {
                        Item[] containedTypes = new Item[save.containedTypes.Length];
                        for (int i = 0; i < save.containedTypes.Length; i++)
                        {
                            if (save.containedTypes[i] != null)
                            {
                                containedTypes[i] = new Item
                                {
                                    itemSO = ItemObjectArray.Instance.SearchItemList(save.containedTypes[i]),
                                    amount = 1
                                };
                            }
                        }
                        item.item.containedItems = containedTypes;
                    }*/
                }
                else
                {
                    Debug.LogError("Skipped null item during load!");
                    //in future wipe all NULL items in save file?
                }
            }
        }
        else
        {
            Debug.LogError("No items save found!");
        }

    }

    private void SaveObjects()
    {
        worldObjectDataList.Clear();
        foreach (GameObject _obj in GameObject.FindGameObjectsWithTag("WorldObject"))
        {
            if (_obj.GetComponent<RealWorldObject>() != null && _obj.GetComponent<RealWorldObject>().woso.isPlayerMade || _obj.GetComponent<RealWorldObject>() != null && _obj.GetComponent<RealWorldObject>().woso.isParasiteMade)
            {
                if (_obj.GetComponent<DoorBehavior>() != null && _obj.GetComponent<DoorBehavior>().isOpen)
                {
                    _obj.GetComponent<DoorBehavior>().ToggleOpen();
                }

                RealWorldObject _realObj = _obj.GetComponent<RealWorldObject>();
                _realObj.SaveData();
                worldObjectDataList.Add(_realObj.saveData);
            }
        }

        var naturalObjList = world.naturalObjectSaveList;

        foreach (GameObject _obj in GameObject.FindGameObjectsWithTag("WorldObject"))
        {
            if (_obj.GetComponent<RealWorldObject>() && !_obj.GetComponent<RealWorldObject>().woso.isPlayerMade && !_obj.GetComponent<RealWorldObject>().woso.isParasiteMade)
            {
                RealWorldObject _realObj = _obj.GetComponent<RealWorldObject>();
                _realObj.SaveData();
            }
        }

        var objectSaveJson = JsonConvert.SerializeObject(worldObjectDataList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore});
        File.WriteAllText(objectsSaveFileName, string.Empty);
        File.WriteAllText(objectsSaveFileName, objectSaveJson);

        var naturalObjJson = JsonConvert.SerializeObject(naturalObjList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(naturalObjectsSaveFileName, string.Empty);
        File.WriteAllText(naturalObjectsSaveFileName, naturalObjJson);
    }

    private void LoadObjects()
    {
        foreach (GameObject _obj in GameObject.FindGameObjectsWithTag("WorldObject"))
        {
            if (_obj.GetComponent<RealWorldObject>() != null)
            {
                if (_obj.GetComponent<RealWorldObject>().obj.woso.isContainer && _obj.GetComponent<RealWorldObject>().IsContainerOpen())
                {
                    _obj.GetComponent<Storage>().CloseContainer();
                }
                _obj.GetComponent<NetworkObject>().Despawn();
            }
        }

        if (File.Exists(objectsSaveFileName))
        {
            var objSavesJson = File.ReadAllText(objectsSaveFileName);
            var objSaves = JsonConvert.DeserializeObject<List<WorldObjectData>>(objSavesJson);

            foreach (var saveObj in objSaves)
            {
                var obj = RealWorldObject.SpawnWorldObject(saveObj.pos, new WorldObject { woso = WosoArray.Instance.SearchWOSOList(saveObj.objType)}, true);
                obj.LoadData(saveObj);
            }
        }
        else
        {
            Debug.LogError("No Objects Save Found!");
        }

        /*foreach (var tile in world.TileObjList)
        {
            for (int i = 0; i < tile.transform.childCount; i++)
            {
                if (tile.transform.GetChild(i).GetComponent<RealWorldObject>() != null)
                {
                    Destroy(tile.transform.GetChild(i).gameObject);
                }
            }
        }*/

        if (File.Exists(naturalObjectsSaveFileName))
        {
            var converter = new JsonVec2Converter();
            var naturalObjJson = File.ReadAllText(naturalObjectsSaveFileName);
            var naturalObjSaves = JsonConvert.DeserializeObject<List<WorldObjectData>>(naturalObjJson, converter);
            world.GenerateNewNaturalObjDict(naturalObjSaves);
        }
        else
        {
            Debug.LogError("No Natural Objects Save Found!");
        }
    }

    private void SaveParasiteData()
    {
        var parasiteSaveJson = JsonConvert.SerializeObject(ParasiteFactionManager.parasiteData, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(parasiteSaveFileName, string.Empty);
        File.WriteAllText(parasiteSaveFileName, parasiteSaveJson);
    }

    private void LoadparasiteData()
    {
        if (File.Exists(parasiteSaveFileName))
        {
            ParasiteFactionManager.Instance.StopAllCoroutines();//stop checking player
            var parasiteSaveJson = File.ReadAllText(parasiteSaveFileName);
            var parasiteSave = JsonConvert.DeserializeObject<ParasiteFactionData>(parasiteSaveJson);

            ParasiteFactionManager.parasiteData = parasiteSave;//omg u can just... do this???!?!!!

            if (ParasiteFactionManager.parasiteData.checkingPlayerLocation)
            {
                StartCoroutine(ParasiteFactionManager.Instance.CheckPlayerLocation());
            }

            ParasiteFactionManager.Instance.LoadParasiteData();
        }
        else
        {
            Debug.LogError("No parasite data found");
        }
    }

    private void SaveWorld()//CRITICAL Something with saving mobs broke so I have to fix that somewhere....
    {
        List<TileData> tileDataList = new List<TileData>();
        foreach (var tile in world.TileDataList)
        {
            tileDataList.Add(tile);
        }
        Debug.Log(tileDataList.Count);
        List<MobSaveData> mobSaveList = new List<MobSaveData>();

        /*for (int i = 0; i < MobManager.Instance.transform.childCount; i++)
        {
            var child = MobManager.Instance.transform.GetChild(i);
            RealMob _mob = child.GetComponent<RealMob>();
            _mob.SaveData();
            mobSaveList.Add(_mob.mobSaveData);
        }*/

        foreach (var mob in GameObject.FindGameObjectsWithTag("Mob"))
        {
            mob.GetComponent<RealMob>().SaveData();
            //Debug.Log($"saving {mob.GetComponent<RealMob>().mobSaveData.mobType} at: {mob.GetComponent<RealMob>().currentChunk.chunkPos}");
        }

        foreach(var item in GameObject.FindGameObjectsWithTag("Item"))
        {
            item.GetComponent<RealItem>().Save();
        }

        foreach(var chunk in world.chunkDataList)
        {
            //Debug.Log($"{chunk.chunkPos} has {chunk.mobDataList.Count} mobs");
        }

        var mobListJson = JsonConvert.SerializeObject(mobSaveList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(worldMobsFileName, string.Empty);
        File.WriteAllText(worldMobsFileName, mobListJson);

        var tileJson = JsonConvert.SerializeObject(tileDataList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(tileSaveFileName, string.Empty);
        File.WriteAllText(tileSaveFileName, tileJson);

        var chunkJson = JsonConvert.SerializeObject(world.chunkDataList, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(chunkSaveFileName, string.Empty);
        File.WriteAllText(chunkSaveFileName, chunkJson);

        var worldSeed = JsonConvert.SerializeObject(world.worldSeed, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });

        File.WriteAllText(worldSeedFileName, string.Empty);
        File.WriteAllText(worldSeedFileName, worldSeed);
        Debug.Log("done saving world");
    }

    private void LoadWorld()
    {
        if (File.Exists(tileSaveFileName))
        {
            //world.StopAllCoroutines();
            isLoading = true;
            world.chunkDictionary.Clear();
            //var gos = GameObject.FindGameObjectsWithTag("Tile");
            /*foreach (var _obj in world.TileObjList)//need to search this list because we cant grab disabled objs without references + we never delete tiles mid-game
            {
                Debug.Log("Destroyed " + _obj);
                Destroy(_obj);
            }

            world.TileObjList.Clear();*/

            for (int i = 0; i < MobManager.Instance.transform.childCount; i++)
            {
                var mob = MobManager.Instance.transform.GetChild(i);
                Destroy(mob.gameObject);
            }

            foreach (GameObject _obj in GameObject.FindGameObjectsWithTag("WorldObject"))
            {
                if (_obj.GetComponent<RealWorldObject>() != null)
                {
                    if (_obj.GetComponent<RealWorldObject>().obj.woso.isContainer && _obj.GetComponent<RealWorldObject>().IsContainerOpen())
                    {
                        _obj.GetComponent<Storage>().CloseContainer();
                    }
                    _obj.GetComponent<NetworkObject>().Despawn();
                }
            }

            foreach (GameObject _item in GameObject.FindGameObjectsWithTag("Item"))
            {
                if (_item.GetComponent<RealItem>() != null)
                {
                    _item.GetComponent<NetworkObject>().Despawn();
                }
            }

            world.mobList.Clear();
            world.TileDataList.Clear();
            world.tileDataDict.Clear();
            world.existingChunkDictionary.Clear();
            world.chunkDictionary.Clear();
            world.chunkDataList.Clear();
            world.activeTileObjDict.Clear();
            world.chunkPool.DespawnAllObjects();

            //UnityEngine.Random.state
            var tileSaveJson = File.ReadAllText(tileSaveFileName);
            var chunkSaveJson = File.ReadAllText(chunkSaveFileName);

            var tileListJson = JsonConvert.DeserializeObject<List<TileData>>(tileSaveJson);
            var chunkListJson = JsonConvert.DeserializeObject<List<ChunkData>>(chunkSaveJson);

            world.SetTileDataDictionary(tileListJson);
            world.SetChunkDataDictionary(chunkListJson);

            var worldSeedJson = File.ReadAllText(worldSeedFileName);
            var worldSeed = JsonConvert.DeserializeObject<WorldSaveData>(worldSeedJson);
            world.worldSeed = worldSeed;
            world.LoadWorld();
            isLoading = false;
            //StartCoroutine(world.CheckPlayerPosition());
        }
        else
        {
            Debug.LogError("WORLD SAVE NOT FOUND ");
        }
    }

    private void SaveTime()
    {
        DayNightCycle.Instance.SaveTime();
        var timeSave = JsonConvert.SerializeObject(DayNightCycle.Instance.saveData, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(timeSaveFileName, string.Empty);
        File.WriteAllText(timeSaveFileName, timeSave);
    }

    private void LoadTime()
    {
        if (File.Exists(timeSaveFileName))
        {
            var timeSaveJson = File.ReadAllText(timeSaveFileName);
            var timeSave = JsonConvert.DeserializeObject<TimeSaveData>(timeSaveJson);

            dayCycle.LoadNewTime(timeSave.currentTime, timeSave.currentDay, timeSave.currentDayOfYear, timeSave.currentYear, timeSave.currentSeason, timeSave.currentSeasonProgress, timeSave.currentDayType);
        }
        else
        {
            Debug.LogError("NO TIME SAVE FOUND");
        }
    }

    private void SaveWeather()
    {
        WeatherManager.Instance.SaveWeather();
        var weatherSave = JsonConvert.SerializeObject(WeatherManager.Instance.weatherSave, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        File.WriteAllText(weatherSaveFileName, string.Empty);
        File.WriteAllText(weatherSaveFileName, weatherSave);
    }

    private void LoadWeather()
    {
        if (File.Exists(weatherSaveFileName))
        {
            var weatherSaveJson = File.ReadAllText(weatherSaveFileName);
            var weatherSave = JsonConvert.DeserializeObject<WeatherSaveData>(weatherSaveJson);

            WeatherManager.Instance.LoadWeatherData(weatherSave.rainProgress, weatherSave.thunderProgress, weatherSave.stormCooldown, weatherSave.isRaining, weatherSave.targetReached);
        }
        else
        {
            Debug.LogError("NO WEATHER SAVE FOUND");
        }
    }

    private void SaveJournal()
    {
        var journalJson = JsonConvert.SerializeObject(JournalNoteController.Instance.existingEntries, Formatting.Indented, new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore, NullValueHandling = NullValueHandling.Ignore });
        File.WriteAllText(journalSaveFileName, string.Empty);
        File.WriteAllText(journalSaveFileName, journalJson);
    }

    private void LoadJournal()
    {
        if (File.Exists(journalSaveFileName))
        {
            var journalJson = File.ReadAllText(journalSaveFileName);
            var journalSave = JsonConvert.DeserializeObject<List<JournalEntry>>(journalJson);
            List<JournalEntry> newList = journalSave;
            JournalNoteController.Instance.LoadEntries(newList);
        }
    }
}
