using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>Opt-in executable integration test. Normal launches never run this component.</summary>
public sealed class NamiSmokeTest : MonoBehaviour
{
    private SaveManager saves;
    private string originalFilename;
    private int checks;
    private bool capture;
    private bool requestCaptured;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--nami-smoke-test") < 0) return;
        var driver = new GameObject("NAMI automated playthrough");
        DontDestroyOnLoad(driver);
        driver.AddComponent<NamiSmokeTest>();
    }

    private IEnumerator Start()
    {
        var test = Run();
        while (true)
        {
            bool next;
            object instruction;
            try { next = test.MoveNext(); instruction = next ? test.Current : null; }
            catch (Exception error)
            {
                Debug.LogError("NAMI_SMOKE_FAIL: " + error);
                Cleanup();
                Application.Quit(1);
                yield break;
            }
            if (!next) break;
            yield return instruction;
        }
        Debug.Log("NAMI_SMOKE_PASS: " + checks + " assertions; seven days, pause, restart, checkpoint and ending verified.");
        Cleanup();
        Application.Quit(0);
    }

    private IEnumerator Run()
    {
        // Let the normal scene/bootstrap and all Start methods finish first.
        yield return null;
        yield return null;
        capture = Array.IndexOf(Environment.GetCommandLineArgs(), "--nami-capture") >= 0;
        if (capture)
        {
            Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, "Logs"));
            yield return null;
            yield return null;
            Capture("Menu");
            yield return null;
            yield return null;
        }
        var game = FindFirstObjectByType<GameManager>();
        var prompts = FindFirstObjectByType<PromptManager>();
        var days = FindFirstObjectByType<DayManager>();
        var spawner = FindFirstObjectByType<CustomerSpawner>();
        var resources = FindFirstObjectByType<ResourceManager>();
        saves = FindFirstObjectByType<SaveManager>();
        var machines = FindObjectsByType<MachineController>(FindObjectsSortMode.None);
        Check(game != null && prompts != null && days != null && spawner != null && resources != null && saves != null,
            "All gameplay systems loaded");
        Check(machines.Length == 2, "Both machines loaded");
        Check(spawner.workstationSeats != null && spawner.workstationSeats.Length >= 4 &&
            spawner.workstationDropPoints != null && spawner.workstationDropPoints.Length == spawner.workstationSeats.Length,
            "All workstation targets have matching seats and drop points");
        originalFilename = saves.filename;
        saves.filename = "nami_smoke_" + Guid.NewGuid().ToString("N") + ".json";
        // Keep the real flow and coroutines; compress shift scheduling for automated validation.
        game.shiftDurationSeconds = 1f;
        spawner.intervalBetweenCustomers = .02f;
        spawner.customerPrefab.walkingSpeed = 100f;
        foreach (var machine in machines) machine.processSeconds = .15f;

        Check(saves.TrySave(new SaveManager.SaveData { nextDay = 4, resources = resources.Snapshot() }),
            "Tutorial preservation checkpoint is prepared");
        Check(game.StartTutorialRun(), "Interactive tutorial starts independently");
        spawner.BeginDay(Array.Empty<PromptData>(), days.PatienceMultiplier);
        game.CheckShiftComplete();
        Check(game.IsTutorialRun && game.Phase == GamePhase.Playing &&
            saves.TryLoad(out var tutorialCheckpoint) && tutorialCheckpoint.nextDay == 4,
            "Tutorial completion cannot open a summary or alter the main save");
        game.EndTutorialRun();
        game.NewRun();
        Check(game.Phase == GamePhase.VisualNovel && game.CurrentDay == 1 && !saves.HasSave,
            "New game clears progress and enters day one");
        if (capture)
        {
            yield return null;
            yield return null;
            Capture("VisualNovel");
            yield return null;
            yield return null;
        }
        bool testedPauseAndRestart = false;
        int expectedCompleted = 0, expectedRejected = 0;
        for (int day = 1; day <= 7; day++)
        {
            Check(game.CurrentDay == day && game.Phase == GamePhase.VisualNovel, "Visual novel sequence day " + day);
            game.OpenBriefing();
            Check(game.Phase == GamePhase.Briefing, "Visual novel advances to briefing day " + day);
            if (capture && day == 1)
            {
                yield return null;
                yield return null;
                Capture("Briefing");
                yield return null;
                yield return null;
            }
            int briefingWater = resources.Water;
            game.StartShift();
            Check(game.IsGameplayActive, "Shift starts");
            Check(resources.Water == briefingWater, "Starting a shift does not consume water before a machine is used");
            var schedule = days.PromptsForCurrentDay();
            for (int request = 0; request < schedule.Length; request++)
            {
                float deadline = Time.realtimeSinceStartup + 8f;
                while (spawner.FirstCustomerAtEntrance == null)
                {
                    Check(Time.realtimeSinceStartup < deadline && game.Phase == GamePhase.Playing, "Customer arrives in time");
                    yield return null;
                }
                var customer = spawner.FirstCustomerAtEntrance;
                if (capture && !requestCaptured)
                {
                    yield return null;
                    yield return null;
                    Capture("Gameplay");
                    yield return null;
                    yield return null;
                }
                bool seated = false;
                int workstationIndex = request % spawner.workstationDropPoints.Length;
                if (customer.BeginWorkstationDrag())
                {
                    Transform dropPoint = spawner.workstationDropPoints[workstationIndex];
                    if (dropPoint != null)
                    {
                        customer.MoveDuringWorkstationDrag(dropPoint.position);
                        seated = spawner.TryDropCustomerAt(customer, dropPoint.position);
                    }
                    if (!seated) customer.CancelWorkstationDrag();
                }
                Check(seated && customer.WorkstationIndex == workstationIndex,
                    "Customer can reach workstation " + workstationIndex);
                deadline = Time.realtimeSinceStartup + 3f;
                while (customer.Status != CustomerStatus.Waiting)
                {
                    Check(Time.realtimeSinceStartup < deadline && game.IsGameplayActive, "Customer reaches the assigned workstation");
                    yield return null;
                }
                Check(prompts.TryOffer(customer), "Customer request opens");
                Check(!prompts.TryOffer(customer), "Second request blocked while holding a request");
                if (capture && !requestCaptured)
                {
                    yield return null;
                    yield return null;
                    Capture("Request");
                    yield return null;
                    yield return null;
                    requestCaptured = true;
                }
                if (customer.Prompt.isJunkPrompt)
                {
                    Check(prompts.RejectPrompt() && prompts.State == PromptState.None, "Wasteful request rejected");
                    expectedRejected++;
                    continue;
                }

                if (!testedPauseAndRestart)
                {
                    float patience = customer.PatienceRemaining;
                    game.Pause();
                    Check(game.IsPaused && !prompts.AcceptPrompt(), "Paused request cannot be accepted");
                    yield return new WaitForSecondsRealtime(.18f);
                    Check(Mathf.Abs(customer.PatienceRemaining - patience) < .001f, "Pause freezes customer patience");
                    game.Resume();
                }

                Check(prompts.AcceptPrompt(), "Request accepted");
                MachineController selected = null;
                foreach (var machine in machines)
                    if (machine.OutputQuality >= customer.Prompt.requiredQuality &&
                        (selected == null || machine.WaterCost < selected.WaterCost)) selected = machine;
                Check(selected != null, "A suitable machine exists");
                int waterBefore = resources.Water;
                Check(prompts.TryStartProcessing(selected), "Machine starts");
                Check(resources.Water == waterBefore - selected.WaterCost, "Water charged exactly once");
                Check(!prompts.TryStartProcessing(selected) && resources.Water == waterBefore - selected.WaterCost,
                    "Duplicate machine use does not charge twice");
                if (!testedPauseAndRestart)
                {
                    float machineTime = selected.SecondsRemaining;
                    game.Pause();
                    yield return new WaitForSecondsRealtime(.18f);
                    Check(Mathf.Abs(machineTime - selected.SecondsRemaining) < .001f, "Pause freezes machine processing");
                    game.Resume();
                    game.RestartShift();
                    Check(prompts.State == PromptState.None && selected.State == MachineState.Idle &&
                        resources.Water == game.ShiftStartStats.water && game.PromptsAccepted == 0,
                        "Restart cancels work and restores shift resources/counters");
                    testedPauseAndRestart = true;
                    request--;
                    continue;
                }
                deadline = Time.realtimeSinceStartup + 3f;
                while (prompts.State != PromptState.ReadyAtMachine)
                {
                    Check(Time.realtimeSinceStartup < deadline && game.IsGameplayActive, "Processing reaches ready state");
                    yield return null;
                }
                Check(prompts.TryCollectResult(selected) && prompts.State == PromptState.CarryingResult, "Result collected");
                if (prompts.dispatchPoint != null)
                {
                    Check(prompts.player != null, "Dispatch has player reference");
                    prompts.player.position = prompts.dispatchPoint.position + Vector3.up * (prompts.deliveryRadius + 2f);
                    Check(!prompts.TryDeliver(customer) && prompts.State == PromptState.CarryingResult,
                        "Delivery rejects an out-of-range player");
                    prompts.player.position = prompts.dispatchPoint.position;
                    var body = prompts.player.GetComponent<Rigidbody2D>();
                    if (body != null) { body.position = prompts.dispatchPoint.position; body.linearVelocity = Vector2.zero; }
                }
                var interaction = prompts.player.GetComponent<PlayerInteraction>();
                Check(interaction != null, "Player has tap-to-interact control");
                interaction.QueueCustomer(customer);
                float deliveryDeadline = Time.realtimeSinceStartup + 2f;
                while (prompts.State != PromptState.None)
                {
                    Check(Time.realtimeSinceStartup < deliveryDeadline && game.IsGameplayActive,
                        "Tap interaction reaches the customer and delivers");
                    yield return null;
                }
                Check(prompts.State == PromptState.None, "Tap interaction delivers at dispatch");
                expectedCompleted++;
            }
            float summaryDeadline = Time.realtimeSinceStartup + 4f;
            while (game.Phase != GamePhase.ShiftSummary)
            {
                Check(Time.realtimeSinceStartup < summaryDeadline && game.Phase == GamePhase.Playing, "Shift reaches summary");
                yield return null;
            }
            Check(game.PromptsCompleted == expectedCompleted && game.PromptsRejected == expectedRejected,
                "Cumulative counters match day " + day);
            if (day == 1)
            {
                var before = resources.Snapshot();
                Check(saves.TryLoad(out var checkpoint) && checkpoint.nextDay == 2, "Day one checkpoint targets day two");
                game.BackToMainMenu();
                game.ContinueRun();
                Check(game.Phase == GamePhase.VisualNovel && game.CurrentDay == 2 && resources.Water == before.water &&
                    game.PromptsCompleted == expectedCompleted, "Continue restores resources and enters next visual novel");
            }
            else game.NextDayOrEnding();
        }
        Check(game.Phase == GamePhase.Ending && game.CurrentEnding == EndingType.BalancedFuture,
            "Seven-day balanced ending reached");
        Check(game.CustomersTimedOut == 0 && !saves.HasSave, "Completed run clears checkpoint");
        if (capture)
        {
            yield return null;
            yield return null;
            Capture("Ending");
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(.3f);
        }
    }

    private void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        checks++;
    }

    private void Cleanup()
    {
        Time.timeScale = 1f;
        if (saves == null || originalFilename == null) return;
        saves.DeleteSave();
        saves.filename = originalFilename;
    }

    private static void Capture(string label)
    {
        string path = Path.Combine(Environment.CurrentDirectory, "Logs", "Nami-" + label + ".png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("NAMI_CAPTURE: " + path);
    }
}
