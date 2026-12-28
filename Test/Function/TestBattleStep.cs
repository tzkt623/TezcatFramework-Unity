using System;
using System.Collections.Generic;
using System.IO;
using tezcat.Framework.Game;
using tezcat.Framework.TBS;

namespace tezcat.Framework.Test
{
    public class TestBattleFlow : TezBattleFlow
    {


        public override void prepare(TezBattleStep me)
        {
            for (int i = 0; i < 10; i++)
            {
                me.wait(TezBattleStep.Factory.create().setOnComplete(() =>
                {
                    Console.WriteLine($"Prepare step {i} completed.");
                }));
            }
        }

        public override void notify(TezBattleStep me)
        {
            for (int i = 0; i < 10; i++)
            {
                me.wait(TezBattleStep.Factory.create().setOnComplete(() =>
                {
                    Console.WriteLine($"Notify step {i} completed.");
                }));
            }
        }

        public override void execute(TezBattleStep me)
        {

        }

        public override void after(TezBattleStep me)
        {
            for (int i = 0; i < 10; i++)
            {
                me.wait(TezBattleStep.Factory.create().setOnComplete(() =>
                {
                    Console.WriteLine($"After step {i} completed.");
                }));
            }
        }

        public override void end(TezBattleStep me)
        {

        }
    }

    class TestBattleStep : TezBaseTest
    {
        TezBattleStepSystem mSystem = null;

        public TestBattleStep() : base("BattleStep")
        {

        }

        public override void init()
        {
            mSystem = new TezBattleStepSystem();

        }

        public override void run()
        {
            //             TezBattleStep step = TezBattleStep.Factory.create();
            //             step.name = "Step 1";
            // 
            //             step.addStep((me) =>
            //             {
            //             });
            // 
            //             step.addStep((me) =>
            //             {
            //                 TezBattleStep step2 = TezBattleStep.Factory.create();
            //                 step2.name = "Step 2";
            //                 step2.addStep((me2) =>
            //                 {
            //                 });
            // 
            //                 step2.addStep((me2) =>
            //                 {
            //                 });
            // 
            //                 me.wait(step2);
            //             });
            // 
            //             step.addStep((me) =>
            //             {
            //             });
            // 
            //             mSystem.addNextTurn(step);

            new TestBattleFlow().run(mSystem);

            while (Console.ReadKey().Key != ConsoleKey.Escape)
            {
                mSystem.update();
            }

        }

        protected override void onClose()
        {

        }
    }
}
