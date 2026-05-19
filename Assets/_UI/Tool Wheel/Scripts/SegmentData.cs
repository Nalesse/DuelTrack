using UnityEngine;
using UnityEngine.UI;

// attached to each segment on the tool wheel.
// Used for easily grabbing references and associating data with each segment like the tool type
public class SegmentData : MonoBehaviour
{
    [field: SerializeField] public Image Image { get; private set;}
    // sets what tool this segment represents, set in the inspector.
    [field: SerializeField] public ToolType ToolType  { get; private set; }

    public void SetColor(Color color)
    {
        Image.color = color;
    }
}
