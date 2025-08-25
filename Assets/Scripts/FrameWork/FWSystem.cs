
namespace FrameWork
{
    [System.Serializable]
    public abstract class FWSystem
    {
        public abstract void Init();
        public abstract void DeInit();
        public virtual void UpdateSystem() { }
        public virtual void Reset() { }
    }

    public enum M3SystemType
    {
        Check,
        Movement,
        Matching,
    }
}