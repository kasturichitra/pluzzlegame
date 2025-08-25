
using System;
using UnityEngine;

namespace FrameWork
{
    public abstract class StateObjectSystem<T> : FWSystem where T : Enum
    {
        protected T objectStateFlags;
        public delegate void StateObjectDelegate(T state, object obj);
        static protected StateObjectDelegate ProcessDelegate;

        static public void SetForProcessing(T state, object obj)
        {
            //Debug.Log("Processing : " + ((MonoBehaviour)obj).gameObject.name);
            ProcessDelegate?.Invoke(state, obj);
        }
    }
}