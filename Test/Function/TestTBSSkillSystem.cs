using tezcat.Framework.Core;
using tezcat.Framework.Game;
using tezcat.Framework.Game.TBSSystem;

namespace tezcat.Framework.Test
{
    class TestTBSSkillSystem : TezBaseTest
    {
        class SkillContext : ITezSkillContext
        {
            public void close()
            {

            }
        }

        class SkillTargetData : ITezSkillTargetData
        {
            public Unit unit;

            public void close()
            {
                this.unit = null;
            }
        }

        class SkillEffectData : ITezEffectData
        {
            public ITezSkillTargetData targetData { get; set; }

            public void close()
            {

            }
        }

        class NormalAttackData : ITezSkillData
        {
            public int damage;

            public TezTags tags { get; } = new TezTags();

            public void close()
            {

            }
        }

        class NormalAttackAction : TezSkillEffectAction
        {
            public NormalAttackAction(TezSkillEffect effect) : base(effect)
            {

            }

            protected override void onEnd(TezStepGroup me)
            {
                Console.WriteLine("NormalAttack onEnd");
            }

            protected override void onExecute(TezStepGroup me)
            {
                Console.WriteLine("NormalAttack onExecute");
            }
             
            protected override void onNotify(TezStepGroup me)
            {
                var group = new TezStepGroup();
                group.addStep(step =>
                {
                    Console.WriteLine("NormalAttack onNotify step1");
                    var target_data = (SkillTargetData)this.targetData;
                    target_data.unit.notify(TezSkillTriggerTiming.NotifyTarget, this);
                });

                me.wait<TezStepSequenceExecutor>(group);
            }

            protected override void onPrepare(TezStepGroup me)
            {
                Console.WriteLine("NormalAttack onPrepare");
            }
        }

        class ConterStrikeData : ITezSkillData
        {
            public int damage;

            public TezTags tags { get; } = new TezTags();

            public void close()
            {

            }
        }

        class ConterStrikeAction : TezSkillEffectAction
        {
            public ConterStrikeAction(TezSkillEffect effect) : base(effect)
            {
            }

            protected override void onEnd(TezStepGroup me)
            {
                Console.WriteLine("ConterStrike onEnd");
            }

            protected override void onExecute(TezStepGroup me)
            {
                Console.WriteLine("ConterStrike onExecute");
            }

            protected override void onNotify(TezStepGroup me)
            {
                Console.WriteLine("ConterStrike onNotify");
            }

            protected override void onPrepare(TezStepGroup me)
            {
                Console.WriteLine("ConterStrike onPrepare");
            }
        }

        class Unit
        {
            protected TezSkillSystem mSystem = new TezSkillSystem();

            public Unit(TezStepSystem2 system2)
            {
                mSystem.setSystem(system2);
            }

            public void useSkill(string name, ITezSkillTargetData targetData)
            {
                mSystem.useSkill(name, targetData);
            }

            public void notify(TezSkillTriggerTiming timing, TezSkillEffectAction action)
            {
                mSystem.notify(timing, action);
            }
        }

        class Unit1 : Unit
        {
            public Unit1(TezStepSystem2 system2) : base(system2)
            {
                var skill = new TezSkill()
                {
                    myName = "NormalAttack",
                    data = new NormalAttackData(),
                    context = new SkillContext()
                };

                var effect = new TezSkillEffect(effect => new NormalAttackAction(effect))
                {
                    effectData = new SkillEffectData()
                };
                skill.addSkillEffect(effect);

                mSystem.addSkill(skill);
            }

            public void close()
            {

            }
        }

        class Unit2 : Unit
        {
            public Unit2(TezStepSystem2 system2) : base(system2)
            {
                var skill = new TezSkill()
                {
                    myName = "ConterStrike",
                    data = new ConterStrikeData(),
                    context = new SkillContext()
                };

                var effect = new TezSkillEffect(effect => new ConterStrikeAction(effect))
                {
                    effectData = new SkillEffectData(),
                    triggerTiming = TezSkillTriggerTiming.NotifyTarget
                };
                skill.addSkillEffect(effect);

                mSystem.addSkill(skill);
            }

            public void close()
            {

            }
        }

        TezStepSystem2 mStepSystem = new TezStepSystem2();
        Unit1 mUnit1 = null;
        Unit2 mUnit2 = null;

        public TestTBSSkillSystem() : base("TBS SkillSystem")
        {

        }

        public override void init()
        {
            mUnit1 = new Unit1(mStepSystem);
            mUnit2 = new Unit2(mStepSystem);
        }

        protected override void onClose()
        {
            mUnit1.close();
            mUnit2.close();

            mUnit1 = null;
            mUnit2 = null;
        }

        public override void run()
        {
            mUnit1.useSkill("NormalAttack", new SkillTargetData()
            {
                unit = mUnit2
            });


            while (Console.ReadKey().Key != ConsoleKey.Escape)
            {
                mStepSystem.update();
            }
        }
    }
}