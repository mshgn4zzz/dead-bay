using System;
using DeadBay.Application;
using DeadBay.Domain;

namespace DeadBay.Core.Tests
{
    public class CoreScenarios
    {
        public static void Main()
        {
            CoreScenarios scenarios = new CoreScenarios();
            scenarios.CheckPumpTelegraph();
            scenarios.CheckPumpRestart();
            scenarios.CheckWorkingPumpAcrossHallTransition();
            scenarios.CheckValveSequence();
            scenarios.CheckOrderedCabinets();
            scenarios.CheckTerminalStates();
            scenarios.CheckRestartClearsProgress();
            scenarios.CheckHearingBySurfaceAndPace();
            scenarios.CheckHearingBySeparationAndMasking();
            scenarios.CheckStateChangeNotification();

            Console.WriteLine("Passed 10 Dead Bay core scenarios.");
        }

        private void CheckPumpTelegraph()
        {
            StationRun run = new StationRun();
            Expect(run.TryStartPump(0), "The current hall pump should start.");
            Expect(run.GetPumpPhase(0) == PumpPhase.Starting, "The warning must precede the masking window.");
            Expect(run.IsPumpMasking(0) == false, "The starting pump should not mask footsteps.");
            run.Tick(1f);
            Expect(run.IsPumpMasking(0) == false, "The warning should last longer than one second.");
            run.Tick(0.5f);
            Expect(run.IsPumpMasking(0), "The pump should mask footsteps after the warning.");
            Expect(run.GetPumpRemaining(0) > 7f, "The first pump should give enough time to cross the shortcut.");
        }

        private void CheckPumpRestart()
        {
            StationRun run = new StationRun();
            run.TryStartPump(0);
            Expect(run.TryStartPump(0) == false, "Holding the lever should not refresh the window.");
            run.Tick(9.5f);
            Expect(run.GetPumpPhase(0) == PumpPhase.Cooldown, "The pump must cool down after masking.");
            Expect(run.TryStartPump(0) == false, "The pump must reject lever pulls during cooldown.");
            run.Tick(6f);
            Expect(run.TryStartPump(0), "The route should remain playable after a missed masking window.");
            run.Tick(30f);
            Expect(run.GetPumpPhase(0) == PumpPhase.Idle, "A long frame must consume all three timed phases.");
        }

        private void CheckWorkingPumpAcrossHallTransition()
        {
            StationRun run = new StationRun();
            run.TryStartPump(0);
            run.Tick(1.5f);
            ConfirmValves(run, 0);
            Expect(run.TryCompleteHall(0), "A running pump and aligned flow should enable the control cabinet.");
            Expect(run.IsPumpMasking(0), "Completing the cabinet should let the current cycle finish naturally.");
            run.Tick(18f);
            Expect(run.GetPumpPhase(0) == PumpPhase.Idle, "Completed halls must still advance their active cycles.");
        }

        private void CheckValveSequence()
        {
            StationRun run = new StationRun();
            Expect(run.GetValveRequirement(0) == 2, "Two lines feed the intake.");
            Expect(run.GetValveRequirement(1) == 3 && run.GetValveRequirement(2) == 3,
                "The next halls each contain three valves.");
            Expect(run.TryConfirmValve(0, 0) == false, "The intake line is dry before the pump starts.");
            run.TryStartPump(0);
            run.Tick(1.5f);
            Expect(run.TryConfirmValve(0, 1) == false, "The intake valves have a service sequence.");
            Expect(run.TryConfirmValve(1, 0) == false, "The future hall should be locked.");
            Expect(run.TryConfirmValve(0, 0), "The first intake valve should be accepted.");
            Expect(run.TryConfirmValve(0, 0) == false, "Reusing the first valve must preserve progress.");
            Expect(run.GetValveProgress(0) == 1, "Only the first intake valve should be open.");
            Expect(run.TryCompleteHall(0) == false, "A partially primed line cannot arm the relay.");
            run.Tick(20f);
            Expect(run.TryConfirmValve(0, 1), "The quiet route must stay valid after the window expires.");
            Expect(run.TryCompleteHall(0), "Both intake valves should enable the relay.");
        }

        private void ConfirmValves(StationRun run, int hall)
        {
            for (int order = 0; order < run.GetValveRequirement(hall); order++)
            {
                Expect(run.TryConfirmValve(hall, order), "The next valve should be operable.");
            }
        }

        private void CheckOrderedCabinets()
        {
            StationRun run = new StationRun();
            Expect(run.TryTransmit() == false, "The radio must remain locked until all three cabinets are complete.");
            Expect(run.TryStartPump(1) == false, "A later hall cannot advance the current assignment.");
            Expect(run.TryCompleteHall(0) == false, "The cabinet requires a completed pump start.");
            run.TryStartPump(0);
            Expect(run.TryCompleteHall(0) == false, "The warning is not enough to power the cabinet yet.");
            run.Tick(20f);
            ConfirmValves(run, 0);
            Expect(run.TryCompleteHall(0), "The long route must allow completion after the sound window expires.");
            Expect(run.IsHallComplete(0) && run.CurrentHall == 1, "The next hall should become the assignment.");
            Expect(run.TryCompleteHall(0) == false, "Reusing a completed cabinet cannot advance progress.");
            Expect(run.TryCompleteHall(2) == false, "The last hall must not be completed out of order.");
        }

        private void CheckTerminalStates()
        {
            StationRun completedRun = new StationRun();

            for (int hall = 0; hall < StationRun.HallCount; hall++)
            {
                Expect(completedRun.TryStartPump(hall), "The assigned pump should respond.");
                completedRun.Tick(2f);
                ConfirmValves(completedRun, hall);
                Expect(completedRun.TryCompleteHall(hall), "The assigned cabinet should be operable.");
            }

            Expect(completedRun.TryTransmit(), "All three cabinets should enable the transmitter.");
            completedRun.Catch();
            Expect(completedRun.Status == RunStatus.Transmitted, "Capture cannot overwrite the ending.");
            Expect(completedRun.TryTransmit() == false, "Transmission must be applied once.");

            StationRun caughtRun = new StationRun();
            caughtRun.Catch();
            Expect(caughtRun.Status == RunStatus.Caught, "Capture must set the failure state.");
            Expect(caughtRun.TryStartPump(0) == false, "A caught player cannot operate the pump.");
        }

        private void CheckRestartClearsProgress()
        {
            StationRun run = new StationRun();
            run.TryStartPump(0);
            run.Tick(2f);
            ConfirmValves(run, 0);
            run.TryCompleteHall(0);
            run.TryStartPump(1);
            run.Tick(2f);
            Expect(run.TryConfirmValve(1, 0), "The second hall should be partially restored.");
            run.Catch();
            run.Restart();
            Expect(run.Status == RunStatus.Running, "Restart should resume gameplay.");
            Expect(run.CurrentHall == 0, "Restart should return the assignment to the first hall.");
            Expect(run.IsHallComplete(0) == false, "Restart must clear the already-completed cabinet.");
            Expect(run.TryCompleteHall(0) == false, "Restart must clear the remembered pump start.");
            Expect(run.GetPumpPhase(1) == PumpPhase.Idle, "Restart must reset an earlier pump cycle.");
            Expect(run.GetValveProgress(0) == 0 && run.GetValveProgress(1) == 0,
                "Restart must clear complete and partial valve progress.");
        }

        private void CheckHearingBySurfaceAndPace()
        {
            HearingModel model = new HearingModel();
            float concreteWalk = model.GetFootstepRadius(SurfaceKind.Concrete, PaceKind.Walk);
            float grateWalk = model.GetFootstepRadius(SurfaceKind.Grate, PaceKind.Walk);
            float waterWalk = model.GetFootstepRadius(SurfaceKind.Water, PaceKind.Walk);
            float waterSprint = model.GetFootstepRadius(SurfaceKind.Water, PaceKind.Sprint);
            Expect(model.CanHear(concreteWalk, 8f, 0, false) == false, "Walking on concrete should be quiet.");
            Expect(model.CanHear(grateWalk, 8f, 0, false), "The grate should ring across the same hall.");
            Expect(waterSprint > waterWalk, "Sprinting in water should increase the audible radius.");
            Expect(model.CanHear(waterSprint, 14f, 1, false), "Splashing sprints must reach the adjacent hall.");
        }

        private void CheckHearingBySeparationAndMasking()
        {
            HearingModel model = new HearingModel();
            float radius = model.GetFootstepRadius(SurfaceKind.Grate, PaceKind.Walk);
            Expect(model.CanHear(radius, 8f, 1, false) == false, "Walls must attenuate footstep noise.");
            Expect(model.CanHear(radius, 8f, 0, true) == false, "The pump must mask a grate crossing.");
            Expect(model.CanHear(radius, 0.8f, 0, true), "Very close footsteps can still break through masking.");
            Expect(model.CanHear(0f, 0f, 0, false) == false, "A silent source should never alert the listener.");
        }

        private void CheckStateChangeNotification()
        {
            StationRun run = new StationRun();
            ChangeCounter observer = new ChangeCounter();
            run.Changed += observer.OnChanged;
            Expect(run.TryStartPump(0), "The first pull should start the pump.");
            Expect(observer.Count == 1, "Starting the pump should notify the presenter once.");
            run.Tick(0.3f);
            Expect(observer.Count == 1, "A countdown update should not enqueue a phase change.");
            run.Tick(1.2f);
            Expect(observer.Count == 2, "Entering masking should notify the presenter once.");
            run.Changed -= observer.OnChanged;
        }

        private void Expect(bool isTrue, string failure)
        {
            if (isTrue == false)
            {
                throw new InvalidOperationException(failure);
            }
        }
    }
}
