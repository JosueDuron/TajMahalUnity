using UnityEngine;

public sealed class TajMahalCameraController : MonoBehaviour
{
    public Camera viewCamera;
    public Transform orbitTarget;
    public float orbitDistance=180f, orbitMin=10f, orbitMax=420f, orbitSensitivity=.22f;
    public float orbitPanSpeed=.06f, moveSpeed=16f, lookSensitivity=2.2f;
    public float turnSpeed=90f;
    public float walkableGroundY=0f, firstPersonSpawnOffset=165f, jumpHeight=5.5f;
    public Vector3 firstPersonSpawnPosition;
    public float firstPersonSpawnYaw;
    public bool useFirstPersonSpawnPosition;
    public float spawnSurfaceProbeHeight=300f;
    public bool firstPerson;

    CharacterController character;
    Transform player;
    float yaw,pitch=12f, orbitViewYawOffset, orbitLookPitch, firstPersonLookPitch, verticalSpeed;
    float lookUpRepeatTimer, lookDownRepeatTimer;
    Vector3 orbitPosition;
    Quaternion orbitRotation;

    void Start()
    {
        if (!viewCamera) viewCamera=Camera.main;
        if (!orbitTarget) { var t=new GameObject("Orbit focus | Taj Mahal"); t.transform.position=Vector3.zero; orbitTarget=t.transform; }
        Vector3 d=viewCamera.transform.position-orbitTarget.position;
        orbitDistance=Mathf.Clamp(d.magnitude,orbitMin,orbitMax);
        yaw=Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg;
        pitch=Mathf.Asin(d.y/Mathf.Max(d.magnitude,.01f))*Mathf.Rad2Deg;
        orbitPosition=viewCamera.transform.position;
        orbitRotation=viewCamera.transform.rotation;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C)) ToggleMode();
        if (Input.GetKeyDown(KeyCode.Escape) && firstPerson) SetCursor(false);
        if (firstPerson) UpdateFirstPerson(); else UpdateOrbit();
    }

    static Vector2 ReadMovementKeys()
    {
        Vector2 direction=Vector2.zero;
        // WASD now provides the same movement that the arrows previously did.
        if (Input.GetKey(KeyCode.W)) direction.y+=1;
        if (Input.GetKey(KeyCode.S)) direction.y-=1;
        if (Input.GetKey(KeyCode.D)) direction.x+=1;
        if (Input.GetKey(KeyCode.A)) direction.x-=1;
        return direction.sqrMagnitude>1 ? direction.normalized : direction;
    }

    bool UpdateLookPitchKeys(ref float lookPitch)
    {
        bool changed=false;
        if (Input.GetKeyDown(KeyCode.UpArrow)) { lookPitch=Mathf.Min(90f,lookPitch+5f); lookUpRepeatTimer=.22f; changed=true; }
        else if (Input.GetKey(KeyCode.UpArrow))
        {
            lookUpRepeatTimer-=Time.deltaTime;
            if (lookUpRepeatTimer<=0f) { lookPitch=Mathf.Min(90f,lookPitch+5f); lookUpRepeatTimer=.12f; changed=true; }
        }
        else lookUpRepeatTimer=0f;

        if (Input.GetKeyDown(KeyCode.DownArrow)) { lookPitch=Mathf.Max(-45f,lookPitch-5f); lookDownRepeatTimer=.22f; changed=true; }
        else if (Input.GetKey(KeyCode.DownArrow))
        {
            lookDownRepeatTimer-=Time.deltaTime;
            if (lookDownRepeatTimer<=0f) { lookPitch=Mathf.Max(-45f,lookPitch-5f); lookDownRepeatTimer=.12f; changed=true; }
        }
        else lookDownRepeatTimer=0f;
        return changed;
    }

    void UpdateOrbit()
    {
        bool changed=false;
        Vector2 keys=ReadMovementKeys();
        if (keys.sqrMagnitude>.001f)
        {
            Vector3 forward=viewCamera.transform.forward; forward.y=0;
            if (forward.sqrMagnitude<.001f) forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            forward.Normalize();
            Vector3 right=Vector3.Cross(Vector3.up,forward).normalized;
            float pan=orbitDistance*orbitPanSpeed*Time.deltaTime;
            orbitTarget.position+=(right*keys.x+forward*keys.y)*pan;
            changed=true;
        }
        if(UpdateLookPitchKeys(ref orbitLookPitch)) changed=true;

        // Left/right arrows take over A/D's in-place turning action.
        if(Input.GetKey(KeyCode.LeftArrow)) { orbitViewYawOffset-=turnSpeed*Time.deltaTime; changed=true; }
        if(Input.GetKey(KeyCode.RightArrow)) { orbitViewYawOffset+=turnSpeed*Time.deltaTime; changed=true; }
        if(Input.GetKeyDown(KeyCode.R)) { orbitViewYawOffset+=180f; changed=true; }

        float wheel=Input.mouseScrollDelta.y;
        if(Mathf.Abs(wheel)>.001f) { orbitDistance=Mathf.Clamp(orbitDistance-wheel*orbitDistance*.08f,orbitMin,orbitMax); changed=true; }
        if (Input.GetMouseButton(1)) { yaw+=Input.GetAxis("Mouse X")*orbitSensitivity*5f; pitch-=Input.GetAxis("Mouse Y")*orbitSensitivity*5f; pitch=Mathf.Clamp(pitch,-12,78); changed=true; }
        if(!changed) return;

        Quaternion r=Quaternion.Euler(pitch,yaw,0);
        Vector3 p=orbitTarget.position+r*new Vector3(0,0,-orbitDistance);
        viewCamera.transform.position=Vector3.Lerp(viewCamera.transform.position,p,Time.deltaTime*12);
        Quaternion lookRotation=Quaternion.LookRotation(orbitTarget.position-viewCamera.transform.position);
        lookRotation=Quaternion.AngleAxis(orbitViewYawOffset,Vector3.up)*lookRotation;
        lookRotation*=Quaternion.Euler(-orbitLookPitch,0,0);
        viewCamera.transform.rotation=Quaternion.Slerp(viewCamera.transform.rotation,lookRotation,Time.deltaTime*12);
        if (Input.GetKeyDown(KeyCode.F)) { orbitPosition=viewCamera.transform.position; orbitRotation=viewCamera.transform.rotation; }
    }

    void UpdateFirstPerson()
    {
        if(Input.GetKey(KeyCode.LeftArrow)) { yaw=Mathf.Repeat(yaw-turnSpeed*Time.deltaTime,360f); player.rotation=Quaternion.Euler(0,yaw,0); }
        if(Input.GetKey(KeyCode.RightArrow)) { yaw=Mathf.Repeat(yaw+turnSpeed*Time.deltaTime,360f); player.rotation=Quaternion.Euler(0,yaw,0); }
        if(Input.GetKeyDown(KeyCode.R)) { yaw=Mathf.Repeat(yaw+180f,360f); player.rotation=Quaternion.Euler(0,yaw,0); }
        if (Input.GetMouseButtonDown(1)) SetCursor(true);
        if (Cursor.lockState==CursorLockMode.Locked)
        {
            yaw+=Input.GetAxis("Mouse X")*lookSensitivity;
            firstPersonLookPitch=Mathf.Clamp(firstPersonLookPitch+Input.GetAxis("Mouse Y")*lookSensitivity,-45f,90f);
            player.rotation=Quaternion.Euler(0,yaw,0);
            viewCamera.transform.localRotation=Quaternion.Euler(-firstPersonLookPitch,0,0);
        }

        UpdateLookPitchKeys(ref firstPersonLookPitch);
        viewCamera.transform.localRotation=Quaternion.Euler(-firstPersonLookPitch,0,0);

        // Keyboard movement works even before the mouse is captured.
        Vector2 keys=ReadMovementKeys();
        Vector3 move=player.forward*keys.y+player.right*keys.x;
        float speed=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift) ? moveSpeed*1.6f : moveSpeed;

        if (character.isGrounded)
        {
            verticalSpeed=-2f;
            if(Input.GetKeyDown(KeyCode.Space)) verticalSpeed=Mathf.Sqrt(jumpHeight*-2f*Physics.gravity.y);
        }
        else verticalSpeed+=Physics.gravity.y*Time.deltaTime;

        character.Move((move*speed+Vector3.up*verticalSpeed)*Time.deltaTime);
    }

    public void ToggleMode()
    {
        firstPerson=!firstPerson;
        if(firstPerson)
        {
            orbitPosition=viewCamera.transform.position;
            orbitRotation=viewCamera.transform.rotation;
            var p=new GameObject("FPS Player | CharacterController");
            player=p.transform;
            Vector3 spawn=useFirstPersonSpawnPosition ? firstPersonSpawnPosition : new Vector3(orbitTarget.position.x,walkableGroundY+.12f,orbitTarget.position.z-firstPersonSpawnOffset);
            // Keep the spawn at garden level. The tall plinth overlaps broad
            // ray probes near its edge and could incorrectly lift the player.
            spawn.y=walkableGroundY+.12f;
            player.position=spawn;
            player.rotation=Quaternion.Euler(0,useFirstPersonSpawnPosition ? firstPersonSpawnYaw : 0,0);
            yaw=player.eulerAngles.y;
            character=p.AddComponent<CharacterController>();
            character.height=1.8f; character.radius=.38f; character.center=new Vector3(0,.9f,0);
            character.stepOffset=.45f; character.slopeLimit=50; character.skinWidth=.08f;
            viewCamera.transform.SetParent(player);
            viewCamera.transform.localPosition=new Vector3(0,1.55f,0);
            viewCamera.transform.localRotation=Quaternion.identity;
            verticalSpeed=0;
            firstPersonLookPitch=0f;
            lookUpRepeatTimer=lookDownRepeatTimer=0f;
            SetCursor(false);
        }
        else
        {
            SetCursor(false);
            viewCamera.transform.SetParent(null);
            viewCamera.transform.position=orbitPosition;
            viewCamera.transform.rotation=orbitRotation;
            if(player) Destroy(player.gameObject);
        }
    }

    void SetCursor(bool locked) { Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None; Cursor.visible=!locked; }
}
