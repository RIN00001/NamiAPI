using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public partial class UIManager
{
    // A ticket, paused screen or menu is a separate group. An arrow can never
    // select the machine or guest hidden underneath the current dialog.
    readonly List<Button> availableButtons = new List<Button>();
    readonly Vector3[] focusCorners = new Vector3[4];
    Button preferred, current, previousGuide;
    RectTransform focusBorder, buttonScope;
    EventSystem navEvents;
    bool keyboardMode, wasNavigating;
    UnityEngine.Events.UnityAction backAction;

    void FocusFirst(Button button) => preferred = button;

    void SetupInput()
    {
        navEvents=EventSystem.current ?? FindAnyObjectByType<EventSystem>();
        if (navEvents != null)
        {
            wasNavigating=navEvents.sendNavigationEvents;
            navEvents.sendNavigationEvents=false;
        }
        focusBorder=Box(canvas.parent,"Keyboard focus",0,0,24,24,Color.clear);
        for (int i=0;i<4;i++)
        {
            var side=Box(focusBorder,"Outline",0,0,0,0,StoryGold);
            if(i<2){
                side.anchorMin=new Vector2(0,i);side.anchorMax=new Vector2(1,i);
                side.pivot=new Vector2(.5f,i);side.sizeDelta=new Vector2(0,4);
            }
            else {
                side.anchorMin=new Vector2(i-2,0);side.anchorMax=new Vector2(i-2,1);
                side.pivot=new Vector2(i-2,.5f);side.sizeDelta=new Vector2(4,0);
            }
            side.anchoredPosition=Vector2.zero;
        }
        focusBorder.gameObject.SetActive(false);
    }

    bool CanFocus(Button b) => b!=null && b.isActiveAndEnabled && b.IsInteractable() &&
        buttonScope!=null && b.transform.IsChildOf(buttonScope);

    void ReadButtons()
    {
        availableButtons.Clear();
        if(buttonScope==null) return;
        buttonScope.GetComponentsInChildren(false,availableButtons);
        for(int i=availableButtons.Count-1;i>=0;i--)
            if(!CanFocus(availableButtons[i])) availableButtons.RemoveAt(i);
    }

    Button InitialButton()
    {
        if(promptOpen && CanFocus(WorkbenchFocus())) return WorkbenchFocus();
        if(CanFocus(preferred)) return preferred;
        if(buttonScope==hud)
        {
            foreach(var guest in guests) if(CanFocus(guest.button)) return guest.button;
            foreach(var station in stations) if(CanFocus(station.button)) return station.button;
        }
        ReadButtons();
        return availableButtons.Count==0 ? null : availableButtons[0];
    }

    void FocusOn(Button b)
    {
        current=b;
        if (b!=null && game.Phase==GamePhase.MainMenu && !secondary)
        {
            selectedChoice=null;
            foreach(var choice in choices)
                if(choice.button==b) { selectedChoice=choice; break; }
        }
        if(b!=null && navEvents!=null && !navEvents.alreadySelecting)
            navEvents.SetSelectedGameObject(b.gameObject);
    }

    Button Neighbour(Vector2 direction)
    {
        ReadButtons();
        int i=availableButtons.IndexOf(current);
        if(i<0) return InitialButton();
        int count=availableButtons.Count;
        // The title has a vertical list followed by two utility actions.
        if(game.Phase==GamePhase.MainMenu && !secondary)
            return availableButtons[(i+(direction.y>0||direction.x<0 ? count-1 : 1))%count];

        Vector2 Center(Button b)
        {
            var rect=(RectTransform)b.transform;
            return rect.TransformPoint(rect.rect.center);
        }
        float best=float.MaxValue;
        Button next=null;
        Vector2 here=Center(current);
        foreach(var candidate in availableButtons)
        {
            Vector2 offset=Center(candidate)-here;
            float forward=Vector2.Dot(offset,direction);
            if(forward<1) continue;
            float lateral=Mathf.Abs(offset.x*direction.y-offset.y*direction.x);
            float score=forward+lateral*1.5f+lateral*lateral/forward;
            if(score<best) { best=score; next=candidate; }
        }
        if(next!=null) return next;
        return availableButtons[(i+(direction.y>0||direction.x<0 ? count-1 : 1))%count];
    }

    void Navigate()
    {
        bool confirm=false, pointer=false;
        Vector2 direction=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var key=Keyboard.current;
        if(key!=null)
        {
            if(key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame) direction=Vector2.up;
            else if(key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame) direction=Vector2.down;
            else if(key.leftArrowKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame) direction=Vector2.left;
            else if(key.rightArrowKey.wasPressedThisFrame || key.dKey.wasPressedThisFrame) direction=Vector2.right;
            confirm=key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame;
        }
        pointer=Pointer.current!=null && (Pointer.current.press.wasPressedThisFrame ||
            Pointer.current.delta.ReadValue().sqrMagnitude>1);
#else
        if(Input.GetKeyDown(KeyCode.UpArrow)) direction=Vector2.up;
        if(Input.GetKeyDown(KeyCode.DownArrow)) direction=Vector2.down;
        if(Input.GetKeyDown(KeyCode.LeftArrow)) direction=Vector2.left;
        if(Input.GetKeyDown(KeyCode.RightArrow)) direction=Vector2.right;
        confirm=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space);
        pointer=Input.GetMouseButtonDown(0);
#endif
        if(pointer) keyboardMode=false;
        var root=BlocksWorldInput? sheet : hud;
        bool changed=root!=buttonScope;
        if(changed)
        {
            buttonScope=root;
            current=null;
            previousGuide=null;
        }
        if(!keyboardMode && game.Phase==GamePhase.MainMenu && !secondary && selectedChoice!=null)
            current=selectedChoice.button;
        if(confirm || direction!=Vector2.zero) keyboardMode=true;
        if(!keyboardMode || root==null) {focusBorder.gameObject.SetActive(false);return;}

        // Follow the same action as the arrow. While Nami walks, don't focus
        // the first unrelated shortcut (River) or submit a duplicate walk.
        bool guidedShift=root==hud && game.IsTutorialRun;
        Button guide=null;
        if(game.IsTutorialRun && promptOpen) guide=WorkbenchFocus();
        else if(guidedShift && practice.gameObject.activeSelf && cueActive) guide=cueTarget;
        if(CanFocus(guide) && previousGuide!=guide) FocusOn(guide);
        if(guidedShift && guide==null && current==previousGuide) current=null;
        previousGuide=guide;
        if(!CanFocus(current) && (!guidedShift || direction!=Vector2.zero))
            FocusOn(InitialButton());
        if(direction!=Vector2.zero && CanFocus(current)) FocusOn(Neighbour(direction));
        if(confirm && CanFocus(current))
        {
            var chosen=current;
            chosen.onClick.Invoke();
            if(chosen==null || !CanFocus(chosen)) current=null;
        }
        bool title=game.Phase==GamePhase.MainMenu && !secondary && selectedChoice!=null && selectedChoice.button==current;
        focusBorder.gameObject.SetActive(!title && CanFocus(current));
        if(!focusBorder.gameObject.activeSelf) return;
        ((RectTransform)current.transform).GetWorldCorners(focusCorners);
        var frame=(RectTransform)focusBorder.parent;
        Vector2 min=frame.InverseTransformPoint(focusCorners[0]);
        Vector2 max=frame.InverseTransformPoint(focusCorners[2]);
        Position(focusBorder,min.x-frame.rect.xMin-6,frame.rect.yMax-max.y-6,max.x-min.x+12,max.y-min.y+12);
    }
}
