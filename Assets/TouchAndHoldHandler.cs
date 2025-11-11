using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class TouchAndHoldHandler : MonoBehaviour, IUpdateSelectedHandler, IPointerDownHandler, IPointerUpHandler
{
    public bool isPressed;
    public event EventHandler OnTouch;
    public event EventHandler OnRelease;

    // Start is called before the first frame update
    public void OnUpdateSelected(BaseEventData data)
    {
        //if (isPressed && OnTouch != null)
        //{
        //    OnTouch(this, EventArgs.Empty);
        //}
    }
    public void OnPointerDown(PointerEventData data)
    {
        isPressed = true;
        OnTouch(this, EventArgs.Empty);
    }
    public void OnPointerUp(PointerEventData data)
    {
        isPressed = false;
        if (OnRelease != null)
        {
            OnRelease(this, EventArgs.Empty);
        }
    }
}