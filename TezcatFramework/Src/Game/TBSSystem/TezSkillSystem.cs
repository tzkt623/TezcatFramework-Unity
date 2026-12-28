using System;
using System.Collections.Generic;
using tezcat.Framework.Core;

namespace tezcat.Framework.Game.TBSSystem
{
    /// <summary>
    /// 技能执行时间点
    /// </summary>
    public enum TezSkillExecuteTiming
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
        /// 4.执行结束
        /// 做一些清理
        /// 和后续通知
        /// </summary>
        End = 3,

        Count
    }

    public enum TezSkillTriggerTiming
    {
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

        /// <summary>
        /// 不关心
        /// </summary>

        Count,
    }

    public interface ITezSkillTargetData : ITezCloseable
    {

    }

    /// <summary>
    /// 技能整体数据
    /// </summary>
    public interface ITezSkillData : ITezCloseable
    {
        TezTags tags { get; }
    }

    /// <summary>
    /// 技能效果数据
    /// </summary>
    public interface ITezEffectData : ITezCloseable
    {

    }

    /// <summary>
    /// 技能共享数据
    /// </summary>
    public interface ITezSkillContext : ITezCloseable
    {

    }

    /// <summary>
    /// 技能执行器
    /// 技能效果的实际执行者
    /// </summary>
    public abstract class TezSkillEffectAction : ITezCloseable
    {
        public event Action evtFinished;

        TezSkillExecuteTiming mSkillTiming = TezSkillExecuteTiming.Prepare;
        public TezSkillExecuteTiming skillTiming => mSkillTiming;

        public TezSkillEffectAction masterAction { get; set; } = null;
        protected TezSkillEffect mSkillEffect = null;

        public ITezSkillTargetData targetData { get; set; } = null;

        public TezSkillEffectAction(TezSkillEffect effect)
        {
            mSkillEffect = effect;
        }

        public TezStepGroup buildGroup()
        {
            var group = new TezStepGroup();

            group.addStep(this.stepPrepare);
            group.addStep(this.stepNotify);
            group.addStep(this.stepExecute);
            group.addStep(this.stepEnd);

            return group;
        }

        public void stepPrepare(TezStepGroup me)
        {
            this.runPhase(me, TezSkillExecuteTiming.Prepare);
            this.onPrepare(me);
        }

        public void stepNotify(TezStepGroup me)
        {
            this.runPhase(me, TezSkillExecuteTiming.Notify);
            this.onNotify(me);
        }

        public void stepExecute(TezStepGroup me)
        {
            this.runPhase(me, TezSkillExecuteTiming.Execute);
            this.onExecute(me);
        }

        public void stepEnd(TezStepGroup me)
        {
            this.runPhase(me, TezSkillExecuteTiming.End);
            this.onEnd(me);
        }

        protected abstract void onPrepare(TezStepGroup me);
        protected abstract void onNotify(TezStepGroup me);
        protected abstract void onExecute(TezStepGroup me);
        protected abstract void onEnd(TezStepGroup me);

        protected void runPhase(TezStepGroup me, TezSkillExecuteTiming timing)
        {
            mSkillTiming = timing;
        }

        public virtual void close()
        {
            this.targetData.close();

            this.evtFinished = null;
            this.masterAction = null;
            this.targetData = null;
            mSkillEffect = null;
        }
    }

    /// <summary>
    /// 技能效果
    /// 保存技能效果数据
    /// 以及生成效果执行器
    /// </summary>
    public class TezSkillEffect
    {
        public TezSkill masterSkill { get; set; } = null;

        /// <summary>
        /// 技能关心的触发时机
        /// </summary>
        public TezSkillTriggerTiming triggerTiming = TezSkillTriggerTiming.DontCare;
        /// <summary>
        /// //技能是否正在触发中,用于防止技能重复触发
        /// </summary>
        public bool isTriggering { get; set; } = false;
        /// <summary>
        /// 私人数据
        /// </summary>
        public ITezEffectData effectData { get; set; } = null;

        //技能执行器
        private Func<TezSkillEffect, TezSkillEffectAction> mCreateAction = null;

        public TezSkillEffect(Func<TezSkillEffect, TezSkillEffectAction> createAction)
        {
            mCreateAction = createAction;
        }

        public TezSkillEffectAction createAction(TezSkillEffectAction masterAction)
        {
            if (this.isTriggering)
            {
                return null;
            }

            this.isTriggering = true;

            var action = mCreateAction(this);
            action.masterAction = masterAction;
            action.evtFinished += () =>
            {
                this.isTriggering = false;
            };

            return action;
        }

        public void close()
        {
            mCreateAction = null;
            this.masterSkill = null;
        }
    }

    /// <summary>
    /// 技能
    /// 技能里包含一个或多个技能效果
    /// 技能效果是实际技能行为的执行者
    /// </summary>
    public class TezSkill
    {
        public string myName { get; set; }

        /// <summary>
        /// 技能数据黑板,用于所有效果共享数据
        /// </summary>
        public ITezSkillContext context { get; set; } = null;
        public ITezSkillData data { get; set; } = null;

        private List<TezSkillEffect> mSkillEffects = new List<TezSkillEffect>();
        public IReadOnlyList<TezSkillEffect> effects => mSkillEffects;
        public TezSkillEffect mainEffect => mSkillEffects[0];

        public void addSkillEffect(TezSkillEffect effect)
        {
            effect.masterSkill = this;
            mSkillEffects.Add(effect);
        }

        public void close()
        {
            foreach (var item in mSkillEffects)
            {
                item.close();
            }
            mSkillEffects.Clear();

            this.context.close();
            this.data.close();

            this.context = null;
            this.data = null;
            this.myName = null;
            mSkillEffects = null;
        }
    }

    /// <summary>
    /// 技能执行流程
    /// 
    /// 准备阶段 -> 通知阶段 -> 执行阶段 -> 执行结束
    /// 通知阶段先通知自身,启动一些可响应技能
    /// 重复执行上述流程,直到没有可响应技能
    /// 
    /// </summary>
    public class TezSkillSystem
    {
        class Lisener
        {
            HashSet<TezSkillEffect> mEffects = new HashSet<TezSkillEffect>();

            public bool add(TezSkillEffect effect)
            {
                return mEffects.Add(effect);
            }

            public bool remove(TezSkillEffect effect)
            {
                return mEffects.Remove(effect);
            }

            public bool prepareEffect(object signal)
            {
                List<TezSkillEffect> temp = new List<TezSkillEffect>(mEffects.Count);
                foreach (var item in mEffects)
                {
                    if (item.isTriggering)
                    {
                        continue;
                    }

                    temp.Add(item);
                }

                if (temp.Count <= 0)
                {
                    return false;
                }

                TezStepGroup group = new TezStepGroup();
                group.addStep((me) =>
                {
                    foreach (var item in temp)
                    {
                        //var action = item.createAction(signal);
//                         if (action != null)
//                         {
//                             me.wait<TezStepSequenceExecutor>(action.buildGroup());
//                         }
                    }
                });

                return true;
            }

            public (bool, TezStepGroup)prepareEffect(TezSkillEffectAction effectAction)
            {
                List<TezSkillEffect> temp = new List<TezSkillEffect>(mEffects.Count);
                foreach (var item in mEffects)
                {
                    if(item.isTriggering)
                    {
                        continue;
                    }

                    temp.Add(item);
                }

                if(temp.Count <= 0)
                {
                    return (false, null);
                }

                TezStepGroup group = new TezStepGroup();
                group.addStep((me) =>
                {
                    foreach (var item in temp)
                    {
                        var action = item.createAction(effectAction);
                        if (action != null)
                        {
                            me.wait<TezStepSequenceExecutor>(action.buildGroup());
                        }
                    }
                });
                return (true, group);
            }
        }

        TezStepSystem2 mStepSystem = null;

        Lisener[] mEffectLiseners = new Lisener[(int)TezSkillExecuteTiming.Count];

        List<TezSkill> mSkills = new List<TezSkill>();

        public TezSkillSystem()
        {
            for (int i = 0; i < mEffectLiseners.Length; i++)
            {
                mEffectLiseners[i] = new Lisener();
            }
        }

        public void setSystem(TezStepSystem2 system)
        {
            mStepSystem = system;
        }

        public void addAction(TezSkillEffectAction action)
        {
            var group = action.buildGroup();
            group.evtFinished += onFinished;
            mStepSystem.runInNextFrame<TezStepStackExecutor>(action.buildGroup());
        }

        public void useSkill(string name, ITezSkillTargetData target)
        {
            var index = mSkills.FindIndex(skill => skill.myName == name);
            if (index < 0 || index >= mSkills.Count)
            {
                throw new Exception("Skill Index Out Of Range");
            }

            var skill = mSkills[index];
            var item = skill.mainEffect;


            var action = item.createAction(null);
            action.targetData = target;
            this.addAction(action);
        }

        public void addSkill(TezSkill skill)
        {
            if (mSkills.Contains(skill))
            {
                throw new Exception("Repeat Add");
            }

            foreach (var item in skill.effects)
            {
                if (item.triggerTiming == TezSkillTriggerTiming.DontCare)
                {
                    continue;
                }

                mEffectLiseners[(int)item.triggerTiming].add(item);
            }

            mSkills.Add(skill);
        }

        public void remove(TezSkill skill)
        {
            if (!mSkills.Remove(skill))
            {
                throw new Exception("No Skill");
            }

            foreach (var item in skill.effects)
            {
                mEffectLiseners[(int)item.triggerTiming].remove(item);
            }
        }

        public void emit(object signal)
        {
//             var lisener = mEffectLiseners[(int)signal.triggerTiming];
//             lisener.prepareEffect(signal);
        }

        public void notify(TezSkillTriggerTiming timing, TezSkillEffectAction effectAction)
        {
            var lisener = mEffectLiseners[(int)timing];
            var (has, group) = lisener.prepareEffect(effectAction);
            if(has)
            {
                mStepSystem.runInNextFrame<TezStepSequenceExecutor>(group);
            }
        }

        private void onFinished(TezStepGroupResult result)
        {
            switch (result)
            {
                case TezStepGroupResult.Success:
                    break;
                case TezStepGroupResult.Failure:
                default:
                    break;
            }
        }
    }
}