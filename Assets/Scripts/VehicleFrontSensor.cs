using System.Collections.Generic;
using UnityEngine;

// A thin box just in front of a car. It tells the car what's in its way:
// a car ahead in the same lane (follow it at its speed), or a car crossing
// in front at an intersection (wait until it has passed).
public class VehicleFrontSensor : MonoBehaviour
{
    [SerializeField] private VehicleController myVehicle;

    // Other cars whose body is inside this sensor.
    private readonly HashSet<VehicleController> detectedVehicles =
        new HashSet<VehicleController>();

    private void Awake()
    {
        if (myVehicle == null)
            myVehicle = GetComponentInParent<VehicleController>();
    }

    public bool Detects(VehicleController vehicle)
    {
        return vehicle != null && detectedVehicles.Contains(vehicle);
    }

    // How fast this car may drive (up to desiredSpeed) given what's in
    // front of it. 0 means it has to wait.
    // blocker: the car it's waiting for, if it has to wait.
    // givingWay: it's only waiting for a car crossing its path (no stopped
    // car ahead in its own lane), so it could drive on if traffic gets stuck.
    public float GetAllowedSpeed(
        float desiredSpeed,
        out VehicleController blocker,
        out bool givingWay)
    {
        blocker = null;
        givingWay = false;

        if (myVehicle == null)
            return desiredSpeed;

        detectedVehicles.RemoveWhere(vehicle => vehicle == null);

        float followSpeed = desiredSpeed;
        VehicleController carAhead = null;
        VehicleController crossingCar = null;

        foreach (VehicleController vehicle in detectedVehicles)
        {
            if (vehicle == myVehicle || !vehicle.isActiveAndEnabled)
                continue;

            if (vehicle.CurrentDirection == myVehicle.CurrentDirection)
            {
                // Same lane: only cars in front count.
                Vector2 difference =
                    vehicle.transform.position - myVehicle.transform.position;

                if (Vector2.Dot(difference, myVehicle.ForwardDirection) <= 0f)
                    continue;

                // Follow it, never faster than it goes.
                if (vehicle.CurrentSpeed < followSpeed)
                {
                    followSpeed = Mathf.Max(0f, vehicle.CurrentSpeed);
                    carAhead = vehicle;
                }
            }
            else if (vehicle.IsHorizontal != myVehicle.IsHorizontal)
            {
                // A car crossing in front, at an intersection. If both cars
                // are in each other's way, the one going left/right goes
                // first.
                bool bothInTheWay = vehicle.Sees(myVehicle);

                if (bothInTheWay && myVehicle.IsHorizontal)
                    continue;

                crossingCar = vehicle;
            }

            // Cars going the opposite way are in the other lane: ignore.
        }

        if (crossingCar != null)
        {
            blocker = crossingCar;

            // Only a car giving way to crossing traffic may be told to go
            // anyway to clear a jam. One stuck behind a stopped car in its
            // own lane would drive into that car.
            givingWay = followSpeed > 0f;

            return 0f;
        }

        if (followSpeed <= 0f)
            blocker = carAhead;

        return followSpeed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        VehicleController vehicle = GetVehicleBody(other);

        if (vehicle != null)
            detectedVehicles.Add(vehicle);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        VehicleController vehicle = GetVehicleBody(other);

        if (vehicle != null)
            detectedVehicles.Remove(vehicle);
    }

    // Returns the car if this collider is a car's body. Other cars' front
    // sensors don't count (they're empty space in front of the car), and
    // neither does a stopped car's solid blocker, which switches on and off.
    private VehicleController GetVehicleBody(Collider2D other)
    {
        if (other == null || !other.isTrigger)
            return null;

        if (other.GetComponent<VehicleFrontSensor>() != null)
            return null;

        VehicleController vehicle =
            other.GetComponentInParent<VehicleController>();

        if (vehicle == null || vehicle == myVehicle)
            return null;

        return vehicle;
    }
}
