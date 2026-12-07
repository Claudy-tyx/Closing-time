using System.Collections.Generic;
using UnityEngine;

// The crosswalk area cars must keep clear of on a red light.
//
// A car decides when it first touches the crosswalk: on red it stops
// right at the edge and waits for green. On green it drives on and
// finishes crossing, even if the light changes while it's on the
// crosswalk (so it never stops in the middle of it).
public class VehicleCrossingStopZone : MonoBehaviour
{
    [Header("Traffic Light")]
    [SerializeField] private TrafficLightController trafficLight;

    // How many of each car's hitboxes are inside (a car has a body and a
    // front sensor). The car has left only when all of them have.
    private readonly Dictionary<VehicleController, int> overlapCounts =
        new Dictionary<VehicleController, int>();

    // Cars stopped at the edge, waiting for green.
    private readonly List<VehicleController> waitingCars =
        new List<VehicleController>();

    private readonly List<VehicleController> removedCars =
        new List<VehicleController>();

    private bool CarsMustStop =>
        trafficLight != null && trafficLight.CarsMustStop;

    private void FixedUpdate()
    {
        RemoveDestroyedCars();

        if (waitingCars.Count == 0 || CarsMustStop)
            return;

        // Green: everyone waiting drives on.
        foreach (VehicleController vehicle in waitingCars)
        {
            if (vehicle != null)
                vehicle.ContinueDriving();
        }

        waitingCars.Clear();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        VehicleController vehicle = GetVehicle(other);

        if (vehicle == null)
            return;

        overlapCounts.TryGetValue(vehicle, out int count);
        overlapCounts[vehicle] = count + 1;

        // Already on the crosswalk: it decided when it arrived.
        if (count > 0)
            return;

        if (CarsMustStop)
        {
            vehicle.StopAtCrossing();
            waitingCars.Add(vehicle);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        VehicleController vehicle = GetVehicle(other);

        if (vehicle == null ||
            !overlapCounts.TryGetValue(vehicle, out int count))
            return;

        if (count > 1)
        {
            overlapCounts[vehicle] = count - 1;
            return;
        }

        overlapCounts.Remove(vehicle);

        if (waitingCars.Remove(vehicle))
            vehicle.ContinueDriving();
    }

    private void OnDisable()
    {
        foreach (VehicleController vehicle in waitingCars)
        {
            if (vehicle != null)
                vehicle.ContinueDriving();
        }

        waitingCars.Clear();
        overlapCounts.Clear();
    }

    // Cars are detected by their trigger hitboxes only. A stopped car's
    // solid blocker switches on and off and must not count.
    private static VehicleController GetVehicle(Collider2D other)
    {
        if (other == null || !other.isTrigger)
            return null;

        return other.GetComponentInParent<VehicleController>();
    }

    private void RemoveDestroyedCars()
    {
        waitingCars.RemoveAll(vehicle => vehicle == null);

        if (overlapCounts.Count == 0)
            return;

        removedCars.Clear();

        foreach (VehicleController vehicle in overlapCounts.Keys)
        {
            if (vehicle == null)
                removedCars.Add(vehicle);
        }

        foreach (VehicleController vehicle in removedCars)
            overlapCounts.Remove(vehicle);
    }
}
