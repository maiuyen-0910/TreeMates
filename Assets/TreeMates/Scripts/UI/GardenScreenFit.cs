using UnityEngine;
namespace TreeMates
{
    public sealed class GardenScreenFit : MonoBehaviour
    {
        private int width,height;
        private void LateUpdate()
        {
            if(width==Screen.width && height==Screen.height) return;
            width=Screen.width; height=Screen.height;
            TreeMatesArt.ConfigurePortrait(GetComponent<Canvas>());
        }
    }
}
