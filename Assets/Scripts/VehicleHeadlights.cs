using UnityEngine;

// A headlight beam on the road in front of a car. NightLighting adds this when
// the car appears. The beam is sized to the car (a motorcycle gets a small one,
// a bus a big one) and turns whenever the car changes direction.
public class VehicleHeadlights : MonoBehaviour
{
    // How far in from the car's front edge the beam starts, in world units.
    private const float FrontInset = 0.04f;

    // For cars driving sideways, how far up the sprite the beam sits (0 = bottom, 1 = top).
    private const float SideBeamHeight = 0.25f;

    // Seen from the side, only the lower part of the sprite is the car's
    // footprint on the road. This is how much of the height counts as its front.
    private const float SideFrontShare = 0.6f;

    private VehicleController vehicle;
    private SpriteRenderer body;
    private Transform beam;
    private Vector2 beamSpriteSize;
    private float lengthScale;
    private float widthScale;

    private VehicleController.MoveDirection shownDirection;
    private Sprite shownSprite;

    public void Setup(
        VehicleController vehicle,
        SpriteRenderer body,
        SpriteRenderer beamRenderer,
        float lengthScale,
        float widthScale)
    {
        this.vehicle = vehicle;
        this.body = body;
        this.lengthScale = lengthScale;
        this.widthScale = widthScale;

        beam = beamRenderer.transform;
        beamSpriteSize = beamRenderer.sprite.bounds.size;

        Refresh();
    }

    private void LateUpdate()
    {
        if (beam == null || vehicle == null || body == null)
            return;

        if (vehicle.CurrentDirection != shownDirection || body.sprite != shownSprite)
            Refresh();
    }

    private void Refresh()
    {
        if (beam == null || vehicle == null || body == null)
            return;

        shownDirection = vehicle.CurrentDirection;
        shownSprite = body.sprite;

        Bounds bounds = body.bounds;
        float sideY = bounds.min.y + bounds.size.y * SideBeamHeight;
        bool sideways =
            shownDirection == VehicleController.MoveDirection.Left ||
            shownDirection == VehicleController.MoveDirection.Right;

        float carLength = sideways ? bounds.size.x : bounds.size.y;
        float carFront = sideways ? bounds.size.y * SideFrontShare : bounds.size.x;

        Vector3 origin;
        float angle;

        switch (shownDirection)
        {
            case VehicleController.MoveDirection.Left:
                origin = new Vector3(bounds.min.x + FrontInset, sideY, 0f);
                angle = 180f;
                break;

            case VehicleController.MoveDirection.Up:
                origin = new Vector3(bounds.center.x, bounds.max.y - FrontInset, 0f);
                angle = 90f;
                break;

            case VehicleController.MoveDirection.Down:
                origin = new Vector3(bounds.center.x, bounds.min.y + FrontInset, 0f);
                angle = -90f;
                break;

            default:
                origin = new Vector3(bounds.max.x - FrontInset, sideY, 0f);
                angle = 0f;
                break;
        }

        origin.z = transform.position.z;
        beam.position = origin;
        beam.rotation = Quaternion.Euler(0f, 0f, angle);

        // Size the beam to this car. Undo the car's own scale so the numbers
        // are in world units. (Cars are always scaled evenly.)
        float parentScale = Mathf.Abs(transform.lossyScale.x);
        if (parentScale < 0.0001f)
            parentScale = 1f;

        float length = carLength * lengthScale;
        float width = carFront * widthScale;

        beam.localScale = new Vector3(
            length / beamSpriteSize.x / parentScale,
            width / beamSpriteSize.y / parentScale,
            1f
        );
    }
}
