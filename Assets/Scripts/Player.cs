using UnityEngine;
using Fusion;

public class Player: NetworkBehaviour
{
    private CharacterController _cc;

    [SerializeField] float speed = 5f;
    [SerializeField] GameObject ballPrefab;

    private Camera firstPersonCamera;
    public override void Spawned() {   // Instead of Awake, Start
        Debug.Log("Player object is spawned");
        _cc = GetComponent<CharacterController>();
        if (this.HasInputAuthority) {  // The camera should follow only the local player. (In Host mode, the host has state authority over all players).
            firstPersonCamera = Camera.main;
            var firstPersonCameraComponent = firstPersonCamera.GetComponent<FirstPersonCamera>();
            if (firstPersonCameraComponent && firstPersonCameraComponent.isActiveAndEnabled)
                firstPersonCameraComponent.SetTarget(this.transform);
        }
    }

    private Vector3 moveDirection, velocity;
    public override void FixedUpdateNetwork() {    // Instead of  Update and FixedUpdate
        if (base.GetInput(out NetworkInputData inputData)) {
            transform.rotation = Quaternion.Euler(0, inputData.lookYaw, 0);  // Look in the same direction as the camera

            if (inputData.moveActionValue.magnitude > 0) {
                moveDirection = new Vector3(inputData.moveActionValue.x, 0, inputData.moveActionValue.y);
                moveDirection.Normalize();
                velocity = transform.TransformDirection(moveDirection * speed); // Move in the direction you look:
                Vector3 DeltaX = velocity * Runner.DeltaTime;
                //Debug.Log($"moveDirection={moveDirection}, velocity={velocity}, DeltaX = {DeltaX}");
                // On a client, Fusion often returns the player to the last position received from the host, and then replays the newer inputs.
                // CharacterController remembers its own old position and ignores this correction, unless we synchronize it before moving.
                Physics.SyncTransforms();
                _cc.Move(DeltaX);
            }

            if (HasStateAuthority) { // Only the server can spawn new objects ; otherwise you will get an exception "ClientCantSpawn".
                if (inputData.shootActionValue) {
                    Debug.Log("SHOOT!");
                    Vector3 shootDirection = transform.TransformDirection(moveDirection);
                    Runner.Spawn(ballPrefab,
                        transform.position + shootDirection, Quaternion.LookRotation(shootDirection),
                        Object.InputAuthority);
                }
            }
        }
    }
}
