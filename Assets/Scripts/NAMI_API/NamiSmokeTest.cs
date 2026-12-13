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
        bool smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "--nami-smoke-test") >= 0;
        bool showcase = Array.IndexOf(Environment.GetCommandLineArgs(), "--nami-showcase") >= 0;
        if (!smoke && !showcase) return;
        Application.runInBackground = true;
        var driver = new GameObject("NAMI automated playthrough");
        DontDestroyOnLoad(driver);
        driver.AddComponent<NamiSmokeTest>();
    }

    private IEnumerator Start()
    {
        var test = Array.IndexOf(Environment.GetCommandLineArgs(), "--nami-showcase") >= 0 ? Showcase() : Run();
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
        var game = FindAnyObjectByType<GameManager>();
        var prompts = FindAnyObjectByType<PromptManager>();
        var days = FindAnyObjectByType<DayManager>();
        var spawner = FindAnyObjectByType<CustomerSpawner>();
        var resources = FindAnyObjectByType<ResourceManager>();
        saves = FindAnyObjectByType<SaveManager>();
        var machines = FindObjectsByType<MachineController>();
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
        bool testedPauseAndRestart = false, testedRedo = false, testedParallel = false;
        int expectedCompleted = 0, expectedRejected = 0;
        player = prompts.player;
        interaction = player.GetComponent<PlayerInteraction>();
        Check(interaction != null, "Player has tap-to-interact control");
        foreach (var machine in machines) if (machine.Type == MachineType.Spring) spring = machine; else tidal = machine;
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
            int handled = 0;
            while (handled < schedule.Length)
            {
                if (day == 2 && !testedParallel)
                {
                    yield return ParallelJobs(game, spawner, prompts, resources);
                    testedParallel = true;
                    game.RestartShift();
                    Check(prompts.Jobs.Count == 0 && spring.State == MachineState.Idle && tidal.State == MachineState.Idle,
                        "Restart after parallel work clears every job and machine");
                    handled = 0;
                    continue;
                }
                CustomerController customer = null;
                yield return NextSeatedCustomer(spawner, handled, c => customer = c);
                if (capture && !requestCaptured)
                {
                    yield return null;
                    yield return null;
                    Capture("Gameplay");
                    yield return null;
                    yield return null;
                }
                Check(prompts.TryOffer(customer), "Customer request opens");
                Check(!prompts.TryOffer(customer), "The same request cannot be opened twice");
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
                    handled++;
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
                    Check(prompts.AcceptPrompt(PromptStyle.Clear, spring) != null, "Request accepted with a clear prompt");
                    int waterBefore = resources.Water;
                    Check(prompts.TryStartProcessing(spring), "Machine starts");
                    Check(resources.Water == waterBefore - spring.WaterCost, "Water charged exactly once");
                    Check(!prompts.TryStartProcessing(spring) && resources.Water == waterBefore - spring.WaterCost,
                        "Duplicate machine use does not charge twice");
                    float machineTime = spring.SecondsRemaining;
                    game.Pause();
                    yield return new WaitForSecondsRealtime(.18f);
                    Check(Mathf.Abs(machineTime - spring.SecondsRemaining) < .001f, "Pause freezes machine processing");
                    game.Resume();
                    game.RestartShift();
                    Check(prompts.State == PromptState.None && spring.State == MachineState.Idle &&
                        resources.Water == game.ShiftStartStats.water && game.PromptsAccepted == 0,
                        "Restart cancels work and restores shift resources/counters");
                    testedPauseAndRestart = true;
                    handled = 0;
                    continue;
                }

                MachineController best = PromptCraft.IsComplex(customer.Prompt) ? tidal : spring;
                if (!testedRedo)
                {
                    // A vague prompt on SPRING misses the mark: the customer stays and asks for a redo.
                    yield return Serve(prompts, customer, PromptStyle.Vague, spring, false, resources);
                    Check(!customer.IsLeaving && customer.NeedsRetry && customer.Attempts == 1 && prompts.ShiftStats.redos == 1,
                        "A vague prompt misses and the customer asks for a redo");
                    Check(prompts.TryOffer(customer), "The redo request can be reopened");
                    testedRedo = true;
                }
                else Check(prompts.TryOffer(customer) || prompts.OfferedCustomer == customer, "Request stays open for a decision");
                yield return Serve(prompts, customer, PromptStyle.Clear, best, true, resources);
                Check(customer == null || customer.IsLeaving, "A clear prompt on the right machine satisfies the customer");
                expectedCompleted++;
                handled++;
            }
            float summaryDeadline = Time.realtimeSinceStartup + 5f;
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

    private Transform player;
    private PlayerInteraction interaction;
    private MachineController spring, tidal;

    /// <summary>Real-time play with real walking and two parallel jobs, captured at calm moments (--nami-showcase).</summary>
    private IEnumerator Showcase()
    {
        yield return null;
        yield return null;
        Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, "Logs"));
        var game = FindAnyObjectByType<GameManager>();
        var prompts = FindAnyObjectByType<PromptManager>();
        var spawner = FindAnyObjectByType<CustomerSpawner>();
        saves = FindAnyObjectByType<SaveManager>();
        originalFilename = saves.filename;
        saves.filename = "nami_showcase_" + Guid.NewGuid().ToString("N") + ".json";
        foreach (var machine in FindObjectsByType<MachineController>()) if (machine.Type == MachineType.Spring) spring = machine; else tidal = machine;
        player = prompts.player;
        interaction = player.GetComponent<PlayerInteraction>();
        PlayerPrefs.SetInt("NamiTutorialComplete", 1);
        typeof(UIManager).GetMethod("FinishTutorial", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.Invoke(game.ui, null);
        yield return new WaitForSecondsRealtime(1f);
        Capture("Showcase-0-Menu");
        yield return null;
        yield return null;
        game.NewRun();
        yield return new WaitForSecondsRealtime(1.2f);
        Capture("Showcase-1-Story");
        yield return null;
        yield return null;
        game.OpenBriefing();
        yield return new WaitForSecondsRealtime(1f);
        Capture("Showcase-2-Briefing");
        yield return null;
        yield return null;
        spawner.intervalBetweenCustomers = .4f;
        game.StartShift();
        yield return new WaitForSecondsRealtime(1.4f);
        Capture("Showcase-3-ShiftBanner");
        yield return null;
        yield return null;
        var seated = new System.Collections.Generic.List<CustomerController>();
        float deadline = Time.realtimeSinceStartup + 25f;
        while (seated.Count < 3 && Time.realtimeSinceStartup < deadline)
        {
            var waiting = spawner.FirstCustomerAtEntrance;
            if (waiting != null && spawner.TryAutoSeat(waiting)) seated.Add(waiting);
            yield return null;
        }
        while (Time.realtimeSinceStartup < deadline && !seated.TrueForAll(c => c == null || c.IsSeated)) yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        Capture("Showcase-4-Seated");
        yield return null;
        yield return null;
        CustomerController first = seated[0], second = seated.Count > 1 ? seated[1] : null;
        Check(prompts.TryOffer(first), "Showcase request opens");
        yield return new WaitForSecondsRealtime(1f);
        Capture("Showcase-5-Workbench");
        yield return null;
        yield return null;
        MachineController firstMachine = PromptCraft.IsComplex(first.Prompt) ? tidal : spring;
        Check(prompts.AcceptPrompt(PromptStyle.Clear, firstMachine) != null, "Showcase first card");
        if (second != null && !second.Prompt.isJunkPrompt && prompts.TryOffer(second))
            prompts.AcceptPrompt(PromptStyle.Rambling, firstMachine == spring ? tidal : spring);
        else prompts.CloseOffer();
        interaction.QueueMachine(spring);
        interaction.QueueMachine(tidal);
        yield return new WaitForSecondsRealtime(.7f);
        Capture("Showcase-6-WalkingToMachines");
        yield return null;
        yield return null;
        deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline && prompts.HeldCount > 0) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        Capture("Showcase-7-BothMachinesRunning");
        yield return null;
        yield return null;
        deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline && spring.State != MachineState.Ready && tidal.State != MachineState.Ready) yield return null;
        yield return new WaitForSecondsRealtime(.3f);
        Capture("Showcase-8-Ready");
        yield return null;
        yield return null;
        foreach (var machine in new[] { spring, tidal })
        {
            deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline && machine.State == MachineState.Processing) yield return null;
            if (machine.State == MachineState.Ready) interaction.QueueMachine(machine);
        }
        deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline && !(prompts.HeldCount == 2 || (prompts.IsHoldingResult && spring.State != MachineState.Ready && tidal.State != MachineState.Ready))) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        Capture("Showcase-9-CarryingResults");
        yield return null;
        yield return null;
        interaction.QueueCustomer(first);
        if (second != null) interaction.QueueCustomer(second);
        yield return new WaitForSecondsRealtime(.8f);
        Capture("Showcase-10-Delivering");
        yield return null;
        yield return null;
        deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline && !first.IsLeaving) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        Capture("Showcase-11-Reaction");
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        Capture("Showcase-12-WalkingOut");
        yield return null;
        yield return null;
        PlayerPrefs.DeleteKey("NamiTutorialComplete");
    }

    private IEnumerator NextSeatedCustomer(CustomerSpawner spawner, int index, Action<CustomerController> found)
    {
        float deadline = Time.realtimeSinceStartup + 8f;
        CustomerController customer = null;
        while (customer == null)
        {
            Check(Time.realtimeSinceStartup < deadline, "Customer arrives in time");
            foreach (var active in spawner.ActiveCustomers)
                if (active != null && active.CanInteract && FindAnyObjectByType<PromptManager>().JobFor(active) == null) { customer = active; break; }
            if (customer == null && spawner.FirstCustomerAtEntrance != null)
            {
                var waiting = spawner.FirstCustomerAtEntrance;
                if (index % 2 == 0) Check(spawner.TryAutoSeat(waiting), "Tapping a customer seats them at a free desk");
                else
                {
                    int target = -1;
                    for (int i = 0; i < spawner.workstationDropPoints.Length; i++)
                        if (spawner.IsWorkstationFree(i)) { target = i; break; }
                    Check(target >= 0 && waiting.BeginWorkstationDrag(), "Customer can be picked up from the door");
                    waiting.MoveDuringWorkstationDrag(spawner.workstationDropPoints[target].position);
                    bool seated = spawner.TryDropCustomerAt(waiting, spawner.workstationDropPoints[target].position);
                    if (!seated) waiting.CancelWorkstationDrag();
                    Check(seated && waiting.WorkstationIndex == target, "Customer can be dragged to workstation " + target);
                }
            }
            yield return null;
        }
        found(customer);
    }

    private IEnumerator Serve(PromptManager prompts, CustomerController customer, PromptStyle style, MachineController machine,
        bool expectSatisfied, ResourceManager resources)
    {
        PromptJob job = prompts.AcceptPrompt(style, machine);
        Check(job != null, "Request accepted (" + style + ")");
        int waterBefore = resources.Water;
        Check(prompts.TryStartProcessing(machine), "Machine starts (" + machine.Type + ")");
        Check(resources.Water == waterBefore - machine.CostFor(style), "Water matches the prompt style and machine");
        float deadline = Time.realtimeSinceStartup + 3f;
        while (job.Stage != JobStage.Ready)
        {
            Check(Time.realtimeSinceStartup < deadline, "Processing reaches ready state");
            yield return null;
        }
        Check(prompts.TryCollectResult(machine) && job.Stage == JobStage.ResultInHand, "Result collected");
        Vector3 deliveryPoint = prompts.DeliveryPoint(customer);
        var body = player.GetComponent<Rigidbody2D>();
        player.position = deliveryPoint + Vector3.up * (prompts.deliveryRadius + 2f);
        if (body != null) { body.position = player.position; body.linearVelocity = Vector2.zero; }
        Check(!prompts.TryDeliver(customer) && job.Stage == JobStage.ResultInHand, "Delivery rejects an out-of-range player");
        player.position = deliveryPoint;
        if (body != null) { body.position = deliveryPoint; body.linearVelocity = Vector2.zero; }
        yield return null;
        interaction.QueueCustomer(customer);
        deadline = Time.realtimeSinceStartup + 2f;
        while (prompts.JobFor(customer) != null)
        {
            Check(Time.realtimeSinceStartup < deadline, "Tap interaction reaches the customer and delivers");
            yield return null;
        }
        if (expectSatisfied) Check(customer.IsLeaving, "Customer leaves satisfied");
    }

    /// <summary>Two hands, two machines at once, and a third card blocked while both hands are full.</summary>
    private IEnumerator ParallelJobs(GameManager game, CustomerSpawner spawner, PromptManager prompts, ResourceManager resources)
    {
        CustomerController first = null, second = null, third = null;
        yield return NextSeatedCustomer(spawner, 0, c => first = c);
        Check(prompts.TryOffer(first) && prompts.AcceptPrompt(PromptStyle.Clear, spring) != null, "First card in hand");
        yield return NextSeatedCustomer(spawner, 1, c => second = c);
        Check(prompts.TryOffer(second), "A second request can be read while holding a card");
        Check(prompts.AcceptPrompt(PromptStyle.Clear, tidal) != null && prompts.HeldCount == 2, "Second card in the other hand");
        yield return NextSeatedCustomer(spawner, 2, c => third = c);
        Check(prompts.TryOffer(third) && prompts.AcceptPrompt(PromptStyle.Clear, spring) == null, "Full hands block a third card");
        prompts.CloseOffer();
        Check(prompts.TryStartProcessing(spring) && prompts.TryStartProcessing(tidal), "Both machines start");
        Check(spring.State == MachineState.Processing && tidal.State == MachineState.Processing && prompts.HeldCount == 0,
            "SPRING and TIDAL process in parallel");
        Check(prompts.JobFor(first).Machine == spring && prompts.JobFor(second).Machine == tidal,
            "Each card goes to the machine chosen for it");
        float deadline = Time.realtimeSinceStartup + 3f;
        while (spring.State != MachineState.Ready || tidal.State != MachineState.Ready)
        {
            Check(Time.realtimeSinceStartup < deadline, "Both machines finish");
            yield return null;
        }
        Check(prompts.TryCollectResult(spring) && prompts.TryCollectResult(tidal) && prompts.HeldCount == 2 && prompts.IsHoldingResult,
            "Two results carried at once");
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
