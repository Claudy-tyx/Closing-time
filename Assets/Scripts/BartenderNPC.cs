using System.Collections;
using UnityEngine;

public class BartenderNPC : InteractableObject
{
    [Header("References")]
    [SerializeField] private BartenderDialogueUI dialogueUI;
    [SerializeField] private PlayerStatsUI playerStatsUI;

    [Header("First Time Introduction")]
    [SerializeField] private PlayerSpeechBubble playerSpeechBubble;

    [TextArea(2, 5)]
    [SerializeField] private string[] introductionLines =
    {
        "Finally awake, are you?",
        "You've had quite a night. It's getting late.",
        "You should probably get yourself home.",
        "I'd give you directions, but I've no idea where you live.",
        "You'll have to find your own way back. Take care!"
    };

    [TextArea(2, 5)]
    [SerializeField] private string[] playerIntroductionLines =
    {
        "Where do I live again?",
        "Ugh... I can't seem to remember.",
        "I guess I'll recognise my house when I see it."
    };

    [Header("General Hints")]
    [TextArea(2, 4)]
    [SerializeField] private string[] generalHints =
    {
        "Keep an eye on your consciousness. Once it's gone, you're done for.",
        "Upgrades might seem expensive, but they'll save you a lot of trouble.",
        "Don't rush across the road. Those drivers aren't slowing down for you.",
        "Sometimes the longer route is the safer one.",
        "If you're struggling, try improving your balance first.",
        "Watch for the exclamation mark above your head! When it flashes red, brake or turn before you fall!"
    };

    [Header("Map")]
    [SerializeField] private PubMapUI pubMapUI;

    private int nextHintIndex;
    private bool automaticDialogueStarted;
    private Coroutine tutorialRoutine;
    private bool introductionInProgress;

    private IEnumerator Start()
    {
        yield return null;
        TryStartMilestoneDialogue();
    }

    protected override void Interact()
    {
        if (dialogueUI == null ||
            BartenderDialogueUI.IsDialogueActive ||
            introductionInProgress ||
            tutorialRoutine != null)
            return;

        if (generalHints == null || generalHints.Length == 0)
            return;

        string hint = generalHints[nextHintIndex];

        nextHintIndex =
            (nextHintIndex + 1) % generalHints.Length;

        dialogueUI.ShowDialogue(new string[] { hint });

        Debug.Log(
            $"[BARTENDER DEBUG] " +
            $"DialogueActive={BartenderDialogueUI.IsDialogueActive}, " +
            $"IntroActive={introductionInProgress}, " +
            $"TutorialActive={tutorialRoutine != null}"
        );
    }

    private void TryStartMilestoneDialogue()
    {
        RunManager manager = RunManager.Instance;

        if (automaticDialogueStarted ||
            dialogueUI == null ||
            manager == null)
            return;

        int failures = manager.TotalFailedRuns;

        if (manager.Data == null)
            return;

        // First-time story introduction.
        if (manager.TotalRunsStarted == 0 &&
            !manager.Data.IntroductionCompleted)
        {
            introductionInProgress = true;

            StartMilestone(
                introductionLines,
                StartPlayerIntroduction
            );
        }
        else if (failures >= 1 &&
                !manager.FirstUpgradeTutorialCompleted)
        {
            StartMilestone(
                new string[]
                {
                    "Back already? That didn't take long.",
                    "You won't get very far if you keep passing out.",
                    "See that distance you've been walking? You can spend it on upgrades.",
                    "Here, I'll give you enough to buy your first Consciousness upgrade.",
                    "Open your upgrades and follow the arrow."
                },
                StartConsciousnessTutorial
            );
        }

        else if (failures >= 1 &&
                manager.FirstUpgradeTutorialCompleted &&
                !manager.Data.CoinUpgradeTutorialCompleted)
        {
            automaticDialogueStarted = true;
            StartCoinUpgradeTutorial();
        }
        else if (failures >= 3 &&
                 !manager.ThirdFailureRewardClaimed)
        {
            StartMilestone(
                new string[]
                {
                    "Running short on cash?",
                    "You'd be surprised what people throw away around here.",
                    "Try checking the trash cans. You might find something valuable.",
                    "Here, take these 10 coins. Consider it a little encouragement!"
                },
                manager.ClaimThirdFailureReward
            );
        }
        else if (failures >= 5 &&
                 !manager.FifthFailureRewardClaimed)
        {
            StartMilestone(
                new string[]
                {
                    "You look terrible. Have you eaten anything?",
                    "The shops around town sell food and drinks.",
                    "Some can restore your hearts or consciousness.",
                    "Here, take 15 coins. Get yourself something useful!"
                },
                manager.ClaimFifthFailureReward
            );
        }
        else if (failures >= 10 &&
         !manager.PubMapUnlocked)
        {
            StartMilestone(
                new string[]
                {
                    "Ten failed attempts? Seriously?",
                    "Alright, I think you need a little more help.",
                    "Here, take this map of the city.",
                    "You can open it whenever you're back at the pub.",
                    "Maybe now you'll finally find your way home!"
                },
                UnlockPubMap
            );
        }

        else if (failures >= 15 &&
         !manager.Data.HomeLocationRevealed)
        {
            StartMilestone(
                new string[]
                {
                    "Back again? You've really been struggling to find your way home.",

                    "Luckily, your neighbour stopped by earlier.",

                    "They were kind enough to mark your house on your map.",

                    "Take a look before you leave. Hopefully you'll make it home this time!"
                },
                RevealHomeLocation
            );
        }
    }

    private void RevealHomeLocation()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null || manager.Data == null)
            return;

        manager.Data.RevealHomeLocation();

        if (pubMapUI != null)
            pubMapUI.OpenMap(); // adding update to force open map now

        Debug.Log("Home location revealed!");
    }

    private void StartPlayerIntroduction()
    {
        PlayerController player =
            FindFirstObjectByType<PlayerController>();

        if (playerSpeechBubble == null && player != null)
        {
            playerSpeechBubble =
                player.GetComponentInChildren<PlayerSpeechBubble>(
                    true
                );
        }

        if (playerSpeechBubble == null)
        {
            Debug.LogWarning(
                "Bartender: PlayerSpeechBubble not found."
            );

            introductionInProgress = false;
            automaticDialogueStarted = false;
            return;
        }

        if (player != null)
            player.SetMovementLocked(true);

        playerSpeechBubble.ShowDialoguePages(
            playerIntroductionLines,
            FinishIntroduction
        );
    }

    private void FinishIntroduction()
    {
        RunManager manager = RunManager.Instance;

        if (manager != null && manager.Data != null)
            manager.Data.CompleteIntroduction();

        introductionInProgress = false;

        PlayerController player =
            FindFirstObjectByType<PlayerController>();

        if (player != null)
            player.SetMovementLocked(false);

        Debug.Log("First-time introduction completed!");
    }

    private void StartMilestone(
        string[] lines,
        System.Action onFinished = null)
    {
        automaticDialogueStarted = true;
        dialogueUI.ShowDialogue(lines, onFinished);
    }

    private void StartConsciousnessTutorial()
    {
        if (tutorialRoutine != null)
            StopCoroutine(tutorialRoutine);

        tutorialRoutine =
            StartCoroutine(ConsciousnessTutorialRoutine());
    }

    private IEnumerator ConsciousnessTutorialRoutine()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null || manager.Data == null ||
            playerStatsUI == null)
            yield break;

        RunData data = manager.Data;

        int startingPurchases = data.ConsciousnessPurchases;

        // Give enough currency for the next Consciousness upgrade.
        int needed = Mathf.Max(
            0,
            data.GetConsciousnessCost() - data.DistanceAvailable
        );

        data.GrantDistanceCurrency(needed);

        PlayerController player =
            FindFirstObjectByType<PlayerController>();

        if (player != null)
            player.SetMovementLocked(true);

        playerStatsUI.Open();
        playerStatsUI.SetConsciousnessTutorialActive(true);

        // Wait until the player purchases Consciousness.
        yield return new WaitUntil(
            () => data.ConsciousnessPurchases > startingPurchases
        );

        playerStatsUI.SetConsciousnessTutorialActive(false);

        manager.CompleteFirstUpgradeTutorial();

        playerStatsUI.Close();

        tutorialRoutine = null;

        if (player != null)
            player.SetMovementLocked(false);

        StartCoinUpgradeTutorial();
    }

    private void StartCoinUpgradeTutorial()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null ||
            manager.Data == null ||
            dialogueUI == null)
            return;

        if (manager.Data.CoinUpgradeTutorialCompleted)
            return;

        dialogueUI.ShowDialogue(
            new string[]
            {
                "Distance isn't the only thing you can spend on upgrades.",

                "Collect coins while you're exploring the city.",

                "You can spend them on extra hearts, sprinting and other useful upgrades.",

                "Just select the Coins tab in your upgrades menu.",

                "You can reopen this menu using the upgrades button whenever you're back at the pub."
            },
            FinishCoinUpgradeTutorial
        );
    }

    private void FinishCoinUpgradeTutorial()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null || manager.Data == null)
            return;

        manager.Data.CompleteCoinUpgradeTutorial();

        if (playerStatsUI != null)
            playerStatsUI.OpenCoinUpgrades();

        Debug.Log("Coin upgrade tutorial completed!");
    }

    private void OnDestroy()
    {
        if (tutorialRoutine != null)
        {
            StopCoroutine(tutorialRoutine);
            tutorialRoutine = null;
        }

        if (playerStatsUI != null)
            playerStatsUI.SetConsciousnessTutorialActive(false);

        PlayerController player =
            FindFirstObjectByType<PlayerController>();

        if (player != null)
            player.SetMovementLocked(false);
    }

    private void UnlockPubMap()
    {
        RunManager manager = RunManager.Instance;

        if (manager == null)
            return;

        manager.UnlockPubMap();

        if (pubMapUI != null)
            pubMapUI.RefreshUnlock();

        Debug.Log("Bartender gifted the city map!");
    }
    }