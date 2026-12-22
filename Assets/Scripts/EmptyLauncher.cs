// From the Fusion 2 Tutorial: https://doc.photonengine.com/fusion/current/tutorials/host-mode-basics/2-setting-up-a-scene#launching-fusion
using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// This class demonstrates the most basic procedure for launching Fusion NetworkRunner.
// INetworkRunnerCallbacks is an interface that contains all "On*" methods relevant to connecting to Fusion Network Runner.
public class EmptyLauncher: MonoBehaviour, INetworkRunnerCallbacks {

    private void Awake() {
        string mainScript = "Assets/Scripts/EmptyLauncher.cs";
        DateTime scriptTime = File.GetLastWriteTime(mainScript);
        Debug.Log($"EmptyLauncher Awake. Last write time of {mainScript} is {scriptTime}");
    }

    // Part A: Event handling

    public virtual void OnPlayerJoined(NetworkRunner runner, PlayerRef player) {
        Debug.Log($"OnPlayerJoined {player}");
    }
    public virtual void OnPlayerLeft(NetworkRunner runner, PlayerRef player) {
        Debug.Log($"OnPlayerLeft {player}");
    }
    public virtual void OnInput(NetworkRunner runner, NetworkInput input) {
        // This event is called so that the programmer can set the input:
        // input.Set(data);
        //Debug.Log($"OnInput {input}");
    }
    public virtual void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) {
        // This event is called so that the programmer can set a default input, in case the input is missing:
        // input.Set(defaultData);
        // It is optional - it is used only when smoothness during network hiccups is important.
        //Debug.Log($"OnInputMissing {player} {input}");
    }
    public virtual void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) {
        Debug.Log($"OnShutdown reason={shutdownReason}");
    }

#pragma warning disable UNT0006 // Incorrect message signature (this is incorrect for the old Unity UNET interface, but it is correct for Fusion)
    public virtual void OnConnectedToServer(NetworkRunner runner) {
        Debug.Log($"OnConnectedToServer");
    }
    public virtual void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) {
        Debug.Log($"OnDisconnectedFromServer {reason}");
    }
#pragma warning restore UNT0006 // Incorrect message signature
    public virtual void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) {
        Debug.Log($"OnConnectRequest {request} {token}");
    }
    public virtual void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) {
        Debug.Log($"OnConnectFailed {remoteAddress} {reason}");
    }
    // Not used in Fusion 2.1, but the INetworkRunnerCallbacks interface of Fusion 2.0 still requires it.
    public virtual void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) {
        Debug.Log($"OnUserSimulationMessage {message}");
    }
    public virtual void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) {
        Debug.Log($"OnSessionListUpdated {sessionList}");
    }
    public virtual void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) {
        Debug.Log($"OnSessionListUpdated {data}");
    }
    public virtual void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) {
        Debug.Log($"OnHostMigration {hostMigrationToken}");
    }
    public virtual void OnSceneLoadDone(NetworkRunner runner) {
        Debug.Log($"OnSceneLoadDone");
    }
    public virtual void OnSceneLoadStart(NetworkRunner runner) { 
        Debug.Log($"OnSceneLoadStart");
    }
    public virtual void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) {
        //Debug.Log($"OnObjectExitAOI {obj} {player}");
    }

    public virtual void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) {
        //Debug.Log($"OnObjectEnterAOI {obj} {player}");
    }
    public virtual void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) {
        Debug.Log($"OnReliableDataReceived {player} {key} {data}");
    }
    public virtual void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) {
        Debug.Log($"OnReliableDataReceived {player} {key} {progress}");
    }



    // Part B: Starting a game

    protected Fusion.NetworkRunner _runner;
    protected Fusion.NetworkSceneManagerDefault _networkSceneManager;

    protected async void StartGame(GameMode mode, string sessionName) {
        /**
         * Game modes: 
         *   * Server, Client - used in a Dedicated-Server topology.
         *   * Host, Client   - used in a Host-Client topology.
         *   * Shared         - used in a Shared topology.
         *   * Single         - used to test the game as a single player (no network connection needed)
         */
        Debug.Log($"Starting game at mode {mode}, session {sessionName}");

        if (SceneManager.sceneCountInBuildSettings==0) {
            Debug.LogError($"CRITICAL ERROR: No scenes in build settings!" +
                           $"Possible solution: In MPPM, deactivate the player and then re-activate it. Or restart the editor.");
            return; // Stop execution
        }

        // Create the Fusion runner and let it know that we will be providing user input
        _runner = gameObject.AddComponent<Fusion.NetworkRunner>();
        _runner.ProvideInput = true;
        Destroy(_menu);  // The game is starting, so the menu is no longer needed.

        _networkSceneManager = gameObject.AddComponent<Fusion.NetworkSceneManagerDefault>();

        //gameObject.AddComponent<RunnerSimulatePhysics3D>();  
        // Needed only when using NetworkRigidBody.
        // Requires the Physics add-on: https://doc.photonengine.com/fusion/current/addons/physics/download

        // Create the network scene from the current scene
        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        int buildIndexFromPath = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(currentScene.path);

        Debug.Log($"=== SCENE DEBUG INFO ===");
        Debug.Log($"Active Scene Name: {currentScene.name}");
        Debug.Log($"Active Scene Path: {currentScene.path}");
        Debug.Log($"Active Scene IsValid: {currentScene.IsValid()}");
        Debug.Log($"Active Scene buildIndex (direct): {currentScene.buildIndex}");
        Debug.Log($"Total scenes in Build Settings: {SceneManager.sceneCountInBuildSettings}");

        Debug.Log($"[StartGame] Scene: {currentScene.name}, Path: {currentScene.path}, BuildIndexFromScene: {currentScene.buildIndex}, buildIndexFromPath: {buildIndexFromPath}");
        if (buildIndexFromPath == -1) {
            Debug.LogError($"CRITICAL ERROR: Scene '{currentScene.path}' is NOT in Build Settings! " +
                           $"Go to File > Build Profile and add this scene.");
            return; // Stop execution
        }

        // Now create the SceneRef from the index
        var scene = Fusion.SceneRef.FromIndex(buildIndexFromPath);
        // Start or join (depends on gamemode) a session with a specific name
        await _runner.StartGame(new StartGameArgs() {
            GameMode = mode,
            SessionName = sessionName,
            Scene = scene,
            SceneManager = _networkSceneManager
        });
    }

    string SESSION_NAME = "TestRoom";

    // Create a simple menu that allows the player to choose whether to host a new game or join an existing game.
    // The menu is built in code, so there is no need to add a canvas to each scene.
    private GameObject _menu;

    protected virtual void Start() {
        _menu = new GameObject("LauncherMenu", typeof(Canvas), typeof(GraphicRaycaster));
        _menu.transform.SetParent(this.transform, false);
        _menu.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        // UI buttons receive clicks only if there is an EventSystem in the scene.
        if (FindAnyObjectByType<EventSystem>() == null) {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(_menu.transform, false);
        }

        AddMenuButton(0, "Host", GameMode.Host);        // This mode requires Internet connection (to the Fusion cloud).
        AddMenuButton(1, "Client", GameMode.Client);    // This mode requires Internet connection (to the Fusion cloud).
        AddMenuButton(2, "1 Player", GameMode.Single);  // This mode does not require Internet connection.
        AddMenuButton(3, "Shared", GameMode.Shared);    // This mode requires Internet connection (to the Fusion cloud).
    }

    // Add a button to the menu, at the given row from the top-left corner of the screen.
    private void AddMenuButton(int row, string label, GameMode mode) {
        const int width = 120, height = 50;

        var buttonObject = new GameObject(label, typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(_menu.transform, false);
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(0, 1);  // top-left
        buttonRect.anchoredPosition = new Vector2(0, -row * height);
        buttonRect.sizeDelta = new Vector2(width, height);

        var button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = new Color(0.3f, 0.5f, 0.7f);
        colors.highlightedColor = new Color(0.4f, 0.6f, 0.8f);
        colors.pressedColor = new Color(0.2f, 0.4f, 0.6f);
        button.colors = colors;
        button.onClick.AddListener(() => StartGame(mode, SESSION_NAME));

        var textObject = new GameObject("Label", typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 25;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;  // fill the button
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
    }
}
