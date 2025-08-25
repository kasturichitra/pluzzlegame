
namespace FrameWork
{
    [System.Serializable]
    public abstract class StateSystem<T> : FWSystem
    {
        public override void Init() => ProcessDelegate += ProcessState;
        public override void DeInit() => ProcessDelegate -= ProcessState;
        public abstract void ProcessState(T obj);
        public delegate void StateDelegate(T obj);
        static private StateDelegate ProcessDelegate;
        static public void SetForProcessing(T state) => ProcessDelegate?.Invoke(state);
    }
}