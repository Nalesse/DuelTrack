using System;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.Serialization;

// tracks all the cameras in a scene and handles switching between them. At the time of writing each camera is its own variable,
// but if this were to be scaled up with many more cameras, I would recommend moving to a better system that uses lists and custom data types(Classes).
public class CameraManager : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private CinemachineCamera buildCamera;
    
    [Header("Events")]
    // this should be removed and replaced with a static event. Event channels were an experiment I tried out,
    // but I ended up not liking them since it made it hard to track which classes an event belonged to or which classes were listening to it
    [SerializeField] private BoolEventChannel toggleToolWheelEventChannel;
    // this is an implementation of the singleton pattern that lets any class access the camera manager globally without having a reference to it,
    // but the downside is there can only ever be one instance in the scene.
    public static CameraManager Instance  { get; private set; }
    // get only property that lets other classes read the player cameras transform without being able to modify it
    public Transform PlayerCameraTransform => playerCamera.transform;

    // event that notifies other classes when the camera changes and passes along which camera it was changed to
    public event Action<CameraType> OnCameraChange;
    
    // reference to the input component of the player camera.
    // Lets us turn off being able to look around with the mouse when switching to other cameras and creating weird transitions when switching back.
    private CinemachineInputAxisController inputComponent;

    private void Awake()
    {
        // Singleton pattern setup, makes sure there is only one instance
        if (Instance != null && Instance != this) 
        { 
            Destroy(this); 
        } 
        else 
        { 
            Instance = this; 
        } 
        
        toggleToolWheelEventChannel.AddListener(TogglePlayerCameraInput);
        inputComponent = playerCamera.GetComponent<CinemachineInputAxisController>();
    }

    private void OnDestroy()
    {
        toggleToolWheelEventChannel.RemoveListener(TogglePlayerCameraInput);
    }

    // public function that other classes can call to switch the current camera
    public void SwitchCamera(CameraType cameraType)
    {
        switch (cameraType)
        {
            case CameraType.PlayerCamera:
                EnablePlayerCamera();
                break;
            case CameraType.BuildCamera:
                EnableBuildCamera();
                break;
            default:
                goto case CameraType.PlayerCamera;
        }
        
        OnCameraChange?.Invoke(cameraType);
    }
    
    // disables the player camera and turns on the build camera
    private void EnableBuildCamera()
    {
        // Switch cameras
        // cinemamachine will automatically transition to the camera that has the highest priority, so we can switch cameras by just changing the priority
        buildCamera.Priority = 1;
        playerCamera.Priority = 0;
        
        buildCamera.gameObject.SetActive(true);
        playerCamera.gameObject.SetActive(false);
        
    }
    
    // disables the build camera and enables the player cam
    private void EnablePlayerCamera()
    {
        // Switch cameras
        buildCamera.Priority = 0;
        playerCamera.Priority = 1;
        
        buildCamera.gameObject.SetActive(false);
        playerCamera.gameObject.SetActive(true);
    }

    private void TogglePlayerCameraInput(bool enable)
    {
        inputComponent.enabled = enable;
    }
}