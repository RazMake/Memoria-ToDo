using Android.Views;
using AndroidX.RecyclerView.Widget;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Watches the touches on the list without taking any: it reports each press and move, and which way the finger has moved since it went down.</summary>
internal sealed class ListTouches(Action touched) : Java.Lang.Object, RecyclerView.IOnItemTouchListener
{
    private float _downX;
    private float _x;

    /// <summary>Whether the finger is left of where it went down.</summary>
    public bool MovesLeft => _x < _downX;

    public bool OnInterceptTouchEvent(RecyclerView recyclerView, MotionEvent motionEvent)
    {
        if (motionEvent.ActionMasked == MotionEventActions.Down)
        {
            _downX = _x = motionEvent.GetX();
            touched();
        }
        else
        {
            _x = motionEvent.GetX();
        }

        return false;
    }

    public void OnTouchEvent(RecyclerView recyclerView, MotionEvent motionEvent) => _x = motionEvent.GetX();

    public void OnRequestDisallowInterceptTouchEvent(bool disallowIntercept)
    {
    }
}
