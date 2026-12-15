using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [HideInInspector] public TreeSelectionManager treeSelectionManager;

    [HideInInspector] public GameplayManager gameplayManager;
    
    [HideInInspector] public ProgressionManager progressionManager;
    [HideInInspector] public InputManager inputManager;
    [HideInInspector] public Camera currentCamera;

    private List<ManagerParent> worldMapManagers = new();
    private List<ManagerParent> treeViewManagers = new();
    
    private PlayerInput inputComponent;

    private TreeClimb.TreeClimbSession activeClimbSession;

    private readonly HashSet<Guid> claimedClimbRewards = new();

    private BoomluisteraarCollectibleProvider collectibleProvider;

    private string activeClimbTreeId;

    private Dictionary<Scene, string> sceneNames = new()
    {
        [Scene.TreeView] = "GameplayScene",
        [Scene.WorldMap] = "WorldMap",
        [Scene.JumpUpMiniGame] = "Packages/com.treeclimb.runtime/Runtime/Scenes/TreeClimb.unity",
    };


    public static GameManager Instance;
    
    //Unity Event Functions
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeManagers();
    }

    private void Start()
    {
        //input manager is initialized in the scene for inspector tooling
        inputManager = InputManager.Instance;
        inputComponent = inputManager.gameObject.GetComponent<PlayerInput>();
    }

    //Public Functions
    public void SwitchScene(Scene scene)
    {
        Debug.Log($"Switching to {scene.ToString()}");
        currentCamera = null;
        List<ManagerParent> managers = new();
        
        if (scene == Scene.WorldMap) managers = worldMapManagers;
        else if (scene == Scene.TreeView) managers = treeViewManagers;
        
        LoadScene(scene, managers);
    }

    public void SetCurrentCamera(Camera camera)
    {
        currentCamera = camera;

        if (inputComponent == null && InputManager.Instance != null)
            inputComponent = InputManager.Instance.GetComponent<PlayerInput>();

        if (inputComponent != null)
            inputComponent.camera = camera;
    }
    
    //Private Functions
    private void InitializeManagers()
    {
        progressionManager = gameObject.AddComponent<ProgressionManager>();
        treeSelectionManager = gameObject.AddComponent<TreeSelectionManager>();
        gameplayManager = gameObject.AddComponent<GameplayManager>();
        
        worldMapManagers.Add(treeSelectionManager);
        treeViewManagers.Add(gameplayManager);

        InitializeManagers(worldMapManagers);
        InitializeManagers(treeViewManagers);
        
        SetManagersEnabled(treeViewManagers, false);
    }

    /*
    private void LoadScene(Scene scene, List<ManagerParent> managers)
    {
        SetManagersEnabled(worldMapManagers, false);
        SetManagersEnabled(treeViewManagers, false);
        
        SceneManager.LoadScene(sceneNames[scene]);
        SetManagersEnabled(managers, true);
    }
    */

    private void LoadScene(Scene scene, List<ManagerParent> managers)
    {
        string scenePath = sceneNames[scene];

        int buildIndex = -1;


        if (scene == Scene.JumpUpMiniGame)
        {
            buildIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);

            if (buildIndex < 0)
            {
                Debug.LogError("TreeClimb scene could not be resolved.");

                return;
            }

            PrepareTreeClimb();
        }


        SetManagersEnabled(worldMapManagers, false);
        SetManagersEnabled(treeViewManagers, false);


        if (scene == Scene.JumpUpMiniGame)
        {
            SceneManager.LoadScene(buildIndex);
        }
        else
        {
            SceneManager.LoadScene(scenePath);
        }


        SetManagersEnabled(managers, true);
    }

    private void PrepareTreeClimb()
    {
        TreeClimb.TreeClimbSession.SessionReady -= OnTreeClimbReady;
        TreeClimb.TreeClimbSession.SessionReady += OnTreeClimbReady;


        if (collectibleProvider == null)
        {
            collectibleProvider =
                new BoomluisteraarCollectibleProvider(progressionManager);
        }


        activeClimbTreeId = StaticVariables.SelectedTreeId;


        var request = new TreeClimb.TreeClimbLaunchRequest
        {
            ExternalProgression = true,

            LockPortraitOrientation = true,

            TreeId = activeClimbTreeId,

            Collectibles = collectibleProvider,

            PreviousScores = collectibleProvider.GetScores(activeClimbTreeId)
        };


        TreeClimb.TreeClimbSession.PrepareLaunch(request);


        Debug.Log($"Launching TreeClimb for tree: {activeClimbTreeId}");

        Debug.Log($"Available collectibles: " +
            $"{collectibleProvider.GetPool(activeClimbTreeId).Items.Count}");
    }

    private void OnTreeClimbReady(TreeClimb.TreeClimbSession session)
    {
        TreeClimb.TreeClimbSession.SessionReady -= OnTreeClimbReady;


        activeClimbSession = session;

        claimedClimbRewards.Clear();


        activeClimbSession.ExitRequested += OnTreeClimbExit;

        activeClimbSession.RunFinished += OnTreeClimbRunFinished;


        Debug.Log("TreeClimb session connected to host.");
    }

    private void OnTreeClimbRunFinished(TreeClimb.PlatformerRunResult result)
    {
        if (result.IsPractice)
        {
            return;
        }


        if (!claimedClimbRewards.Add(result.RunInstanceId))
        {
            return;
        }


        collectibleProvider?.RecordScore(
            activeClimbTreeId,
            result.FinalScore);


        if (!string.IsNullOrWhiteSpace(result.CollectibleReward))
        {
            string collectibleId = result.CollectibleReward;

            if (!progressionManager.CollectibleIsUnlocked(collectibleId))
            {
                progressionManager.UnlockCollectible(collectibleId);

                Debug.Log($"Collectible unlocked: " +
                    $"{StaticVariables.GetCollectibleName(collectibleId)}");
            }
        }


        progressionManager.AddPoints(result.XpReward);


        Debug.Log($"TreeClimb final score: {result.FinalScore}");

        Debug.Log($"TreeClimb XP awarded: {result.XpReward}");

        Debug.Log($"Total player XP: {progressionManager.playerExperience}");
    }

    private void OnTreeClimbExit()
    {
        if (activeClimbSession != null)
        {
            activeClimbSession.ExitRequested -= OnTreeClimbExit;

            activeClimbSession.RunFinished -= OnTreeClimbRunFinished;


            activeClimbSession = null;
        }


        SwitchScene(Scene.TreeView);
    }

    //Helpers
    private void SetManagersEnabled(List<ManagerParent> managers, bool enabled)
    {
        foreach (ManagerParent managerParent in managers)
        {
            managerParent.enabled = enabled;
        }
    }

    private void InitializeManagers(List<ManagerParent> managers)
    {
        foreach (ManagerParent managerParent in managers)
        {
            managerParent.Initialize(this);
        }
    }
}

public enum Scene
{
    TitleScreen,
    WorldMap,
    TreeView,
    JumpUpMiniGame
}