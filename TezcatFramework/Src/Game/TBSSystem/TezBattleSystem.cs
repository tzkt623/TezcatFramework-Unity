using System;
using System.Collections.Generic;
using tezcat.Framework.Core;
using tezcat.Framework.Game;

namespace tezcat.Framework.TBS
{
    /// <summary>
    /// 回合制行动系统
    /// 
    /// BattleManager战斗管理器
    /// 用于每个单位自己对战斗流程进行管理
    /// 
    /// BattleField战场
    /// 用于整个战场系统的管理
    /// 
    /// BattleSignal战斗信号
    /// 用于战斗单位向战场发送战斗信号
    /// 
    /// 战斗流程
    /// 发送prepare信号,战场立刻回应
    /// 攻击单位执行prepare流程
    /// 1.通知自己触发技能,此时被触发的技能会继续通知自己,直到所有可能的技能被触发完毕为止.或者中途遇到中断型技能,直接中断整个流程
    /// 
    /// 
    /// 行动prepare->技能1prepare
    /// 
    /// 
    /// 
    /// 
    /// </summary>

    public enum TezBattleSignalTiming
    {
        /// <summary>
        /// 1.准备阶段
        /// 用于准备技能的数据
        /// 通知自身释放前置技能等
        /// </summary>
        Prepare = 0,

        /// <summary>
        /// 2.通知阶段
        /// 通知技能目标进行一些行为
        /// 比如抢先反击,被攻击前加buff等
        /// </summary>
        Notify = 1,

        /// <summary>
        /// 3.执行阶段
        /// </summary>
        Execute = 2,

        /// <summary>
        /// 后处理阶段
        /// </summary>
        After = 3,

        /// <summary>
        /// 4.结束阶段
        /// 做一些清理
        /// 和后续通知
        /// </summary>
        End = 4,

        Count
    }

    public enum TezBattleNotifyTiming
    {
        /// <summary>
        /// 不关心
        /// </summary>
        DontCare = -1,

        /// <summary>
        /// 通知自己
        /// </summary>
        NotifySelf = 0,

        /// <summary>
        /// 通知目标
        /// </summary>
        NotifyTarget,

        /// <summary>
        /// 通知环境
        /// </summary>
        NotifyEnvironment,

        /// <summary>
        /// 通知自定义1
        /// </summary>
        NotifyCustom001,

        Count,
    }

    public enum TezBattleStepState
    {
        Complete,
        Running,
        Waiting,
        AbortSelf,
        AbortLayer,
        AbortParent,
        Jump
    }

    public enum TezBattleStepExecutorState
    {
        Complete,
        Running,
        Waiting,
        AbortSelf,
        AbortParent,
        Jump
    }



    public class TezBattleStep
    {
        static int sID = 0;
        public int id { get; private set; } = sID++;
        public string name { get; set; }
        private int mStepCount = 0;

        private TezBattleStepState mState = TezBattleStepState.Complete;
        public TezBattleStepState state => mState;
        private LinkedList<Action<TezBattleStep>> mSteps = new LinkedList<Action<TezBattleStep>>();

        private Action mActComplete = null;
        private Action mActAbort = null;

        private TezBattleStepExecutor mParentExecutor = null;
        public TezBattleStepExecutor parentExecutor => mParentExecutor;

        private TezBattleStepExecutor mTriggeredExecutor = null;
        private TezBattleStepSystem mSystem = null;

        private bool mIsRecycled = false;

        private TezBattleStep() { }

        internal void postInit(TezBattleStepExecutor executor)
        {
            if (mSystem != null)
            {
                throw new Exception("System is already set.");
            }

            if (mParentExecutor != null)
            {
                throw new Exception("Parent executor is already set.");
            }

            mSystem = executor.system;

            if (mParentExecutor == null)
            {
                mParentExecutor = executor;
                //mParentExecutor.addStep(this);
            }

            if (mSteps.Count > 0)
            {
                mState = TezBattleStepState.Running;
            }
            else
            {
                mState = TezBattleStepState.Complete;
            }
        }

        internal void setSystem(TezBattleStepSystem system)
        {
            mSystem = system;
        }

        public TezBattleStep setOnComplete(Action act)
        {
            mActComplete = act;
            return this;
        }

        public TezBattleStep setOnAbort(Action act)
        {
            mActAbort = act;
            return this;
        }

        public void setWishedState(TezBattleStepState state)
        {
            switch (mState)
            {
                //如果已经结束了,那么不允许再设置状态
                case TezBattleStepState.Complete:
                    break;
                case TezBattleStepState.AbortParent:
                case TezBattleStepState.AbortSelf:
                case TezBattleStepState.AbortLayer:
                    break;
                case TezBattleStepState.Running:
                    if (state != TezBattleStepState.Running)
                    {
                        mState = state;
                    }
                    break;
                //如果是等待状态,那么只能设置为running或者complete
                case TezBattleStepState.Waiting:
                    //                     if(state == TezBattleStepState.Running ||
                    //                         state == TezBattleStepState.Complete ||
                    //                         state == TezBattleStepState.Abort)
                    //                     {
                    //                         mState = state;
                    //                     }
                    break;
                case TezBattleStepState.Jump:
                    break;
                default:
                    break;
            }
        }

        public void wait(TezBattleStep battleStep)
        {
            if (mTriggeredExecutor == null)
            {
                mTriggeredExecutor = TezBattleStepExecutor.Factory.create();
                mTriggeredExecutor.init(this, mSystem);
                mSystem.addNextTurn(mTriggeredExecutor);
            }

            mTriggeredExecutor.addStep(battleStep);
            mState = TezBattleStepState.Waiting;
        }

        internal void resumeWhenIWasParent(TezBattleStepExecutor linkedExecutor)
        {
            if (linkedExecutor == null)
            {
                throw new Exception("Linked executor is null");
            }

            if (linkedExecutor != mTriggeredExecutor)
            {
                throw new Exception("Linked executor mismatch");
            }

            if (mParentExecutor == null)
            {
                throw new Exception("Parent executor is null");
            }

            mTriggeredExecutor = null;

            mState = TezBattleStepState.Running;
            mParentExecutor.resumeState(TezBattleStepExecutorState.Running);
            mSystem.addNextTurn(mParentExecutor);
        }

        internal void resumeWhenIWasParentAndAbort(TezBattleStepExecutor linkedExecutor)
        {
            if (linkedExecutor == null)
            {
                throw new Exception("Linked executor is null");
            }

            if (linkedExecutor != mTriggeredExecutor)
            {
                throw new Exception("Linked executor mismatch");
            }

            if (mParentExecutor == null)
            {
                throw new Exception("Parent executor is null");
            }

            mTriggeredExecutor = null;

            mState = TezBattleStepState.Running;
            mParentExecutor.resumeState(TezBattleStepExecutorState.AbortSelf);
            mSystem.addNextTurn(mParentExecutor);
        }

        public void addStep(Action<TezBattleStep> step)
        {
            mSteps.AddLast(step);
        }

        internal void onAbort()
        {
            Console.WriteLine($"{name}:[{id}] aborted.");
            mActAbort?.Invoke();

            this.clear();
            Factory.recycle(this);
        }

        internal void onAbortParent()
        {
            Console.WriteLine($"{name}:[{id}] aborted parent.");
            mActAbort?.Invoke();

            this.clear();
            Factory.recycle(this);
        }

        internal void onAbortLayer()
        {
            Console.WriteLine($"{name}:[{id}] aborted layer.");
            mActAbort?.Invoke();

            this.clear();
            Factory.recycle(this);
        }

        internal void onComplete()
        {
            Console.WriteLine($"{name}:[{id}] completed.");
            mActComplete?.Invoke();

            this.clear();
            Factory.recycle(this);
        }

        internal void onRecycle()
        {
            this.clear();
            Factory.recycle(this);
        }

        internal void onJump()
        {
            if (mSteps.Count > 0)
            {
                mStepCount++;
                mSteps.RemoveFirst();
            }

            if (mSteps.Count == 0)
            {
                mState = TezBattleStepState.Complete;
            }
            else
            {
                mState = TezBattleStepState.Running;
            }
        }

        internal void onRun()
        {
            Console.WriteLine($"{name}[{id}]:{mStepCount} running.");
            mSteps.First.Value(this);
            mSteps.RemoveFirst();
            mStepCount++;

            if (mSteps.Count == 0 && mState == TezBattleStepState.Running)
            {
                mState = TezBattleStepState.Complete;
            }
        }

        private void clear()
        {
            mSteps.Clear();
            mState = TezBattleStepState.Complete;

            mStepCount = 0;
            mParentExecutor = null;
            mTriggeredExecutor = null;
            mSystem = null;
            mActComplete = null;
            mActAbort = null;
        }

        static Queue<TezBattleStep> sPool = new Queue<TezBattleStep>();

        public static class Factory
        {
            public static TezBattleStep create()
            {
                if (sPool.Count > 0)
                {
                    var step = sPool.Dequeue();
                    step.mIsRecycled = false;
                    return step;
                }

                return new TezBattleStep();
            }

            internal static void recycle(TezBattleStep step)
            {
                if(step.mIsRecycled)
                {
                    throw new Exception("Step is already recycled.");
                }

                step.clear();
                step.mIsRecycled = true;
                sPool.Enqueue(step);
            }
        }


    }

    public class TezBattleStepExecutor
    {
        private LinkedList<TezBattleStep> mSteps = new LinkedList<TezBattleStep>();
        private TezBattleStepExecutorState mState = TezBattleStepExecutorState.Running;
        public TezBattleStepExecutorState state => mState;

        /// <summary>
        /// 如果owner是空,那么说明这个Executor是根Executor,由它发起整个流程
        /// </summary>
        public TezBattleStep parentStep { get; private set; } = null;
        public TezBattleStepSystem system { get; private set; } = null;

        private TezBattleStepExecutor()
        {

        }

        internal void init(TezBattleStep parentStep, TezBattleStepSystem system)
        {
            if (this.parentStep != null || this.system != null)
            {
                throw new Exception("Executor is already initialized.");
            }

            mState = TezBattleStepExecutorState.Running;
            this.parentStep = parentStep;
            this.system = system;
        }

        private void removeFirst()
        {
            mSteps.RemoveFirst();
            if (mState == TezBattleStepExecutorState.AbortSelf
                || mState == TezBattleStepExecutorState.AbortParent)
            {
                return;
            }

            if (mSteps.Count == 0)
            {
                mState = TezBattleStepExecutorState.Complete;
            }
            else
            {
                mState = TezBattleStepExecutorState.Running;
            }
        }

        internal void addStep(TezBattleStep step)
        {
            step.postInit(this);
            mSteps.AddLast(step);
        }

        internal void onRunning()
        {
            var currentStep = mSteps.First.Value;
            switch (currentStep.state)
            {
                case TezBattleStepState.Running:
                    currentStep.onRun();
                    this.afterRunningCheck(currentStep);
                    break;
                case TezBattleStepState.Waiting:
                    break;
                case TezBattleStepState.Complete:
                    currentStep.onComplete();
                    this.removeFirst();
                    break;
                case TezBattleStepState.AbortSelf:
                    currentStep.onAbort();
                    this.removeFirst();
                    break;
                case TezBattleStepState.AbortLayer:
                    currentStep.onAbortLayer();
                    //防止在clear中重复回收
                    this.removeFirst();
                    mState = TezBattleStepExecutorState.AbortSelf;
                    break;
                case TezBattleStepState.AbortParent:
                    currentStep.onAbortParent();
                    this.removeFirst();
                    mState = TezBattleStepExecutorState.AbortParent;
                    break;
                case TezBattleStepState.Jump:
                    currentStep.onJump();
                    break;
                default:
                    break;
            }
        }

        private void afterRunningCheck(TezBattleStep currentStep)
        {
            switch (currentStep.state)
            {
                case TezBattleStepState.Complete:
                    currentStep.onComplete();
                    this.removeFirst();
                    break;
                case TezBattleStepState.AbortSelf:
                    currentStep.onAbort();
                    this.removeFirst();
                    break;
                case TezBattleStepState.AbortLayer:
                    currentStep.onAbortLayer();
                    //防止在clear中重复回收
                    this.removeFirst();
                    mState = TezBattleStepExecutorState.AbortSelf;
                    break;
                case TezBattleStepState.AbortParent:
                    currentStep.onAbortParent();
                    this.removeFirst();
                    mState = TezBattleStepExecutorState.AbortParent;
                    break;
                case TezBattleStepState.Jump:
                    currentStep.onJump();
                    break;
                case TezBattleStepState.Waiting:
                    mState = TezBattleStepExecutorState.Waiting;
                    break;
                default:
                    break;
            }
        }

        internal void resumeState(TezBattleStepExecutorState state)
        {
            mState = state;
        }

        internal void onWaiting()
        {
            Console.WriteLine($"Executor waiting for step to complete.");
        }

        internal void onComplete()
        {
            if (this.parentStep != null)
            {
                this.parentStep.resumeWhenIWasParent(this);
            }

            this.clear();
            Factory.recycle(this);
        }

        internal void onAbortSelf()
        {
            if (this.parentStep != null)
            {
                this.parentStep.resumeWhenIWasParent(this);
            }

            this.clear();
            Factory.recycle(this);
        }

        internal void onAbortParent()
        {
            if (this.parentStep != null)
            {
                this.parentStep.resumeWhenIWasParentAndAbort(this);
            }

            this.clear();
            Factory.recycle(this);
        }

        private void clear()
        {
            if(mSteps.Count > 0)
            {
                foreach(var step in mSteps)
                {
                    step.onRecycle();
                }
            }
            mSteps.Clear();
            this.parentStep = null;
            this.system = null;
        }

        public static class Factory
        {
            static Queue<TezBattleStepExecutor> sCache = new Queue<TezBattleStepExecutor>();

            internal static TezBattleStepExecutor create()
            {
                if (sCache.Count > 0)
                {
                    return sCache.Dequeue();
                }

                return new TezBattleStepExecutor();
            }

            internal static void recycle(TezBattleStepExecutor executor)
            {
                executor.mSteps.Clear();
                executor.parentStep = null;
                executor.system = null;
                sCache.Enqueue(executor);
            }
        }
    }

    public class TezBattleStepSystem
    {
        public static TezBattleStepSystem instance => sInstance;
        private static TezBattleStepSystem sInstance = new TezBattleStepSystem();

        List<TezBattleStepExecutor> mCache1 = new List<TezBattleStepExecutor>();
        List<TezBattleStepExecutor> mCache2 = new List<TezBattleStepExecutor>();
        List<TezBattleStepExecutor> mCache3 = new List<TezBattleStepExecutor>();

        List<TezBattleStepExecutor> mNext = null;
        List<TezBattleStepExecutor> mCurrent = null;

        public TezBattleStepSystem()
        {
            mCurrent = mCache1;
            mNext = mCache2;
        }

        internal void addNextTurn(TezBattleStepExecutor item)
        {
            mCache3.Add(item);
        }

        internal void addCurrentTurn(TezBattleStepExecutor item)
        {
            mCurrent.Add(item);
        }

        /// <summary>
        /// 添加到下一个轮次
        /// </summary>
        public void addNextTurn(TezBattleStep battleStep)
        {
            var executor = TezBattleStepExecutor.Factory.create();
            executor.init(null, this);
            executor.addStep(battleStep);
            this.addNextTurn(executor);
        }

        private void afterRunningCheck(TezBattleStepExecutor currentExecutor)
        {
            switch (currentExecutor.state)
            {
                case TezBattleStepExecutorState.Running:
                    mNext.Add(currentExecutor);
                    break;
                case TezBattleStepExecutorState.Waiting:
                    break;
                case TezBattleStepExecutorState.AbortParent:
                    currentExecutor.onAbortParent();
                    break;
                case TezBattleStepExecutorState.AbortSelf:
                    currentExecutor.onAbortSelf();
                    break;
                case TezBattleStepExecutorState.Complete:
                    currentExecutor.onComplete();
                    break;
                default:
                    break;
            }
        }

        public void update()
        {
            if (mCache3.Count > 0)
            {
                mCurrent.AddRange(mCache3);
                mCache3.Clear();
            }

            if (mCurrent.Count > 0)
            {
                for (int i = 0; i < mCurrent.Count; i++)
                {
                    var item = mCurrent[i];
                    switch (item.state)
                    {
                        case TezBattleStepExecutorState.Running:
                            item.onRunning();
                            //mNext.Add(item);
                            this.afterRunningCheck(item);
                            break;
                        case TezBattleStepExecutorState.Waiting:
                            item.onWaiting();
                            break;
                        case TezBattleStepExecutorState.Complete:
                            item.onComplete();
                            break;
                        case TezBattleStepExecutorState.AbortSelf:
                            item.onAbortSelf();
                            break;
                        case TezBattleStepExecutorState.AbortParent:
                            item.onAbortParent();
                            break;
                        default:
                            break;
                    }
                }
                mCurrent.Clear();

                var temp = mCurrent;
                mCurrent = mNext;
                mNext = temp;
            }
            else
            {
                Console.WriteLine("No steps to execute in this turn.");
            }
        }
    }

    public abstract class TezBattleFlow
    {
        public abstract void prepare(TezBattleStep me);
        //         public abstract void notifySelf(TezBattleStep me);
        //         public abstract void notifyOther(TezBattleStep me);
        public abstract void notify(TezBattleStep me);
        public abstract void execute(TezBattleStep me);
        public abstract void after(TezBattleStep me);
        public abstract void end(TezBattleStep me);

        public void run(TezBattleStepSystem system)
        {
            var stepGroup = TezBattleStep.Factory.create();
            stepGroup.addStep(this.prepare);
            stepGroup.addStep(this.notify);
            stepGroup.addStep(this.execute);
            stepGroup.addStep(this.after);
            stepGroup.addStep(this.end);
            system.addNextTurn(stepGroup);
        }
    }


    public abstract class TezDoubleBufferingList<T>
    where T : class, TezDoubleBufferingList<T>.Item
    {
        public interface Item
        {
            bool inNextTurn { get; }
        }

        List<T> mCache1 = new List<T>();
        List<T> mCache2 = new List<T>();

        List<T> mNext = null;
        List<T> mCurrent = null;

        public TezDoubleBufferingList()
        {
            mCurrent = mCache1;
            mNext = mCache2;
        }

        public void addNextTurn(T item)
        {
            mNext.Add(item);
        }

        public void addCurrentTurn(T item)
        {
            mCurrent.Add(item);
        }

        public void update()
        {
            for (int i = 0; i < mCurrent.Count; i++)
            {
                var item = mCurrent[i];
                this.onUpdate(item);
                if (item.inNextTurn)
                {
                    mNext.Add(item);
                }
            }
            mCurrent.Clear();

            var temp = mCurrent;
            mCurrent = mNext;
            mNext = temp;
        }

        protected abstract void onUpdate(T item);
    }
}