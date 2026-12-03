using System;
using System.Collections.Generic;

namespace GeometryWars.MotionEngine
{
    /// <summary>Generic pool: Get() reuses a released instance when available. Tracks allocations to prove reuse.</summary>
    public sealed class ObjectPool<T> where T : class
    {
        readonly Stack<T> free = new Stack<T>();
        readonly Func<T> factory;
        readonly Action<T> reset;
        public int Created { get; private set; }
        public int Reused { get; private set; }
        public int FreeCount { get { return free.Count; } }
        public ObjectPool(Func<T> factory, Action<T> reset = null, int prewarm = 0)
        {
            this.factory = factory; this.reset = reset;
            for (int i = 0; i < prewarm; i++) { free.Push(factory()); Created++; }
        }
        public T Get()
        {
            T t;
            if (free.Count > 0) { t = free.Pop(); Reused++; } else { t = factory(); Created++; }
            if (reset != null) reset(t);
            return t;
        }
        public void Release(T t) { free.Push(t); }
    }
}
