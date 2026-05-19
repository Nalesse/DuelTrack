using System.IO;
using UnityEditor;
using UnityEngine;

// Editor tool that generates sprite icons of each grid object for use in the catalogue.
// Works best in an empty scene so that background objects do not interfere with the image.
// targets the inspector of any object that has the ThemeObjectListSO script.
// Which in our case will be the SO assets for each theme
[CustomEditor(typeof(ThemeObjectListSO))]
public class GridObjectImageGenerator : Editor
{
    // texture that the camera will render out to
    private RenderTexture renderTexture;
    // pixel data for the camera image. We need to convert the render texture into this in order to save it
    private Texture2D texture2D;
    private GameObject cameraGameObject;
    private GameObject keyLightGameObject;
    private GameObject fillLightGameObject;
    private GameObject currentPrefab;
    private Camera camera;


    // built-in unity function that is called whenever the inspector is rendered to the screen
    public override void OnInspectorGUI()
    {
        // draw the inspector as normal. Without this the inspector fields would not render
        DrawDefaultInspector();
        
        // add 10 pixels of space to the bottom of the inspector
        GUILayout.Space(10);

        // create a button at the bottom of the inspector with a height of 30
        if (GUILayout.Button("Generate Prefab Images", GUILayout.Height(30)))
        {
            // everything inside the if is run when the button is pressed
            
            // grab a reference to the ThemeObjectListSO class on the inspector
            var gridObjectListSO = (ThemeObjectListSO)target;

            // loop through each grid object and generate a sprite for it
            foreach (GridObjectData gridObject in gridObjectListSO.GridObjects)
            {
                GeneratePrefabImage(gridObject, gridObjectListSO);
            }
            
            // Cleans up the scene by removing any leftover objects
            PrefabCleanup();
            AssetDatabase.SaveAssets();
        }
        
    }
    
    private void GeneratePrefabImage(GridObjectData gridObjectData, ThemeObjectListSO themeObjectListSO)
    {
        // render the prefab with the camera
        RenderPrefab(gridObjectData.Prefab);

        // create a folder for the sprites. This is safe to run multiple times because if the folder already exits, it just skips it without overwriting any data
        const string folderPath = "Assets/_UI/Object Catalogue/Generated Sprites";
        Directory.CreateDirectory(folderPath);

        // build a path where we are going to save the image of the current prefab
        string path = $"{folderPath}/{gridObjectData.Name}.png";

        // grab the data from the texture 2D and save it as a PNG
        File.WriteAllBytes(path, texture2D.EncodeToPNG());
        // tell unity to import the asset
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        // sets the import settings for the sprite we just created
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        // reimport the asset to apply the settings
        importer.SaveAndReimport();

        // set the current grid objects sprite field in the inspector to the sprite that we just created
        gridObjectData.Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        // Tell unity that the theme needs to be refreshed since we edited the inspector field for the sprite
        EditorUtility.SetDirty(themeObjectListSO);
    }

    private void RenderPrefab(GameObject prefab)
    {
        // spawn the prefab in the scene
        currentPrefab = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        
        // reusing camera and lights to improve performance
        if (!cameraGameObject)
        {
            // spawn the camera in the scene
            SetupCamera();
        }

        // reuse lights if they already exist
        if (!keyLightGameObject || !fillLightGameObject)
        {
            // spawn a key light and fill light so that the model appears lit in the image
            keyLightGameObject = SetupLight(Quaternion.Euler(50f, -30f, 0f), 1.2f);
            fillLightGameObject = SetupLight(Quaternion.Euler(340f, 30f, 0f), 0.4f);
        }
        
        // set the camera position and rotation so that the object is in view of the camera.
        SetCameraPositionAndRotation();
        
        // tell the camera to render 1 frame
        RenderCameraView();
        
        // immediately destroy the prefab.
        // Since this is running in the editor and not in play mode, we need to use destroy immediate 
        // or else unity will not clean up the object properly
        DestroyImmediate(currentPrefab);

    }
    private void SetupCamera()
    {
        // spawns a camera in the scene and sets the properties on it
        cameraGameObject = new GameObject("Camera");
        camera = cameraGameObject.AddComponent<Camera>();
        
        // sets the background color to be completely transparent so that we get a transparent image when we save it
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0, 0, 0, 0);
        
        // we want a perspective shot to highlight that the model is 3D
        camera.orthographic = false;
        camera.fieldOfView = 40f; // changing this will decide how close the model is to the camera.
                                  // Through testing 40 seems like the best value
    }
    
    // moves and rotates the camera so that it is looking at the object
    private void SetCameraPositionAndRotation()
    {
        // gets the bounds of the prefab so we can make sure it is in view of the camera
        Bounds bounds = GetBounds(currentPrefab);
        
        Vector3 offsetInfluence = new Vector3(-1f, 0.7f, -1f).normalized; // controls how much distance affects each axis and in what direction
        float distance = bounds.size.magnitude * 1.5f; // the magnitude is used so the distance is scaled based on the prefabs size
        
        // move the camera to create some distance from the prefab
        cameraGameObject.transform.position = bounds.center + offsetInfluence * distance;
        // rotate camera to look at the center of the prefab
        cameraGameObject.transform.LookAt(bounds.center);
    }
    
    // destroy the leftover objects to clean up the scene
    private void PrefabCleanup()
    {
        RenderTexture.active = null;
        camera.targetTexture = null;
        
        DestroyImmediate(cameraGameObject);
        DestroyImmediate(keyLightGameObject);
        DestroyImmediate(fillLightGameObject);
        DestroyImmediate(renderTexture);
    }
    
    // tell the camera to render one frame
    private void RenderCameraView()
    {
        // the width and height of the image
        const int width = 512;
        const int height = 512;
        
        // reusing textures to improve performance
        
        if (!renderTexture)
        {
            const int depth = 24;
            
            // create a render texture and assign it to the camera.
            // We are using ARGB32 so that we have an alpha channel so the background is transparent
            renderTexture = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32);
            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
        }

        if (!texture2D)
        {
            // create a texture 2D with the same dimensions and format as the render texture
            texture2D = new Texture2D(width, height, TextureFormat.RGBA32, false);
        }
        
        //These vars are just for readability since the parameter names for ReadPixels() and Rect() can be confusing
        const int writePixelStartPosX = 0;
        const int writePixelStartPosY = 0;

        const int originX = 0;
        const int originY = 0;
        
        // render 1 frame
        camera.Render();
        
        // copy the pixels from the active render texture on to the texture2D.
        // Please note that the ReadPixels() function has a large performance impact
        // because this is an editor tool, the performance is not as big of a deal.
        // But I still had to optimize it to stop the editor from freezing for long periods of time.
        // if you plan to adapt this script to run during gameplay, then I would recommend not using ReadPixels and instead use the async version, which is better for performance.
        // The downside to the async version is that it is harder to use and will be very confusing if you are not familiar with callbacks and async function. The documentation for it is also not great
        // https://docs.unity3d.com/ScriptReference/Rendering.AsyncGPUReadback.Request.html
        texture2D.ReadPixels(new Rect(originX, originY, width, height), writePixelStartPosX, writePixelStartPosY);
        texture2D.Apply();

    }

    // helper function for creating a light with a set rotation and intensity
    private GameObject SetupLight(Quaternion rotation, float intensity)
    {
        var lightGameObject = new GameObject();
        var light = lightGameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        lightGameObject.transform.rotation = rotation;
        return lightGameObject;
    }
    
    // Gets a combined bounds by looping through all the child renderers on a game object
    private Bounds GetBounds(GameObject gameObject)
    {
        Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds(gameObject.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        return bounds;
    }
}
