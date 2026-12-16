using System.Runtime.InteropServices;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        Vector2 windowPoint;
        bool windowInput;

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [DllImport("TidePointer")] static extern void TidePointerEnable();
        [DllImport("TidePointer")] static extern int TidePointerRead(out float x, out float y);
        [DllImport("TidePointer")] static extern void TidePointerDisable();
#endif

        void StartWindowInput()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!Application.isBatchMode) TidePointerEnable();
#endif
        }

        void StopWindowInput()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!Application.isBatchMode) TidePointerDisable();
#endif
        }

        Vector2 WindowPixel => windowInput ? windowPoint : (Vector2)Input.mousePosition;

        void ReadWindowPointer()
        {
            windowInput = false;
            windowPoint = Input.mousePosition;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (Application.isBatchMode || !Application.isFocused || chartExternal) return;
            Vector2 reported = Input.mousePosition;
            if (reported.x >= 0 && reported.x < Screen.width && reported.y >= 0 && reported.y < Screen.height) return;
            if (TidePointerRead(out float x, out float y) == 0) return;
            windowPoint = new Vector2(x * Screen.width, y * Screen.height);
            windowInput = true;
#endif
        }
    }
}
