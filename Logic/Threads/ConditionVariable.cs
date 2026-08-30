namespace Lizard.Logic.Threads
{
    /// <summary>
    /// 
    /// 
    /// https://stackoverflow.com/questions/15657637/condition-variables-c-net/37163788#37163788
    /// 
    /// 
    /// </summary>
    public class ConditionVariable
    {
        private int waiters = 0;
        private object waitersLock = "cond_t";
        private SemaphoreSlim sema = new SemaphoreSlim(0, Int32.MaxValue);

        public ConditionVariable()
        {
        }

        /// <summary>
        /// Releases the semaphore once if any threads are waiting on it.
        /// <para></para>
        /// This is similar to pthread_cond_signal for the Linux inclined
        /// </summary>
        public void Pulse()
        {
            bool release;

            lock (waitersLock)
            {
                release = waiters > 0;
            }

            if (release)
            {
                sema.Release();
            }
        }

        /// <summary>
        /// Releases the semaphore once for every thread that is currently waiting on it.
        /// <para></para>
        /// This is similar to pthread_cond_broadcast for the Linux inclined.
        /// <para></para>
        /// <see cref="Pulse"/> only ever releases the semaphore a single time, so if more than one thread
        /// is waiting then all but one of them stay blocked until something else signals. When several
        /// threads wait on the same predicate (for example two callers of
        /// <see cref="SearchThread.WaitForThreadFinished"/> racing the end of a single search) that lost
        /// wakeup never arrives and the losers block forever, because <see cref="Wait"/> has no timeout.
        /// <para></para>
        /// Releasing more permits than there are waiters is harmless: the extras are handed out as
        /// spurious wakeups, and every caller of <see cref="Wait"/> re-checks its predicate in a loop.
        /// </summary>
        public void PulseAll()
        {
            int count;

            lock (waitersLock)
            {
                count = waiters;
            }

            if (count > 0)
            {
                sema.Release(count);
            }
        }

        /// <summary>
        /// Releases the lock on <paramref name="mutex"/>, blocks on the condition, 
        /// and finally reacquires the lock on <paramref name="mutex"/> before returning.
        /// <para></para>
        /// <paramref name="mutex"/> must be locked before it is waited on or an exception will be thrown.
        /// <para></para>
        /// This is similar to pthread_cond_wait for the Linux inclined
        /// </summary>
        public void Wait(object mutex)
        {
            lock (waitersLock)
            {
                ++waiters;
            }

            Monitor.Exit(mutex);

            sema.Wait();

            lock (waitersLock)
            {
                --waiters;
            }

            Monitor.Enter(mutex);
        }
    }

}
