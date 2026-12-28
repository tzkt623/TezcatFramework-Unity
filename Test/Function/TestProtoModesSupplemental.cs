using System;
using tezcat.Framework.ArchetypeECS;
using tezcat.Framework.Core;

namespace tezcat.Framework.Test
{
    public sealed class SupplementalTestProtoData : TezEntityProtoObjectData
    {
        public int baseValue;

        protected override void onInit()
        {
        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new SupplementalTestProtoData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            var data = (SupplementalTestProtoData)other;
            this.baseValue = data.baseValue;
        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.baseValue = reader.readInt("BaseValue");
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Potion>(entity);
            var component = TezWorld.instance.initComponent<ComPotion, HealthPotion>(entity);
            component.initProtoData(this);
            component.init();
        }

    }

    public sealed class SupplementalTestRuntime : TezProtoObject
    {
        public SupplementalTestProtoData Proto => (SupplementalTestProtoData)this.baseProtoData;
    }

    public class TestProtoModesSupplemental : TezBaseTest
    {
        static bool sSetup;

        public TestProtoModesSupplemental() : base("ProtoModesSupplemental")
        {
        }

        static void EnsureSetup()
        {
            if (sSetup)
            {
                return;
            }

            TezcatFramework.classFactory.register<SupplementalTestProtoData>("SupplementalTestProtoData");
            TezcatFramework.protoDB.loadConfigFile($"{Path.root}Res/SupplementalProto/ProtoConfig.json");
            TezcatFramework.protoDB.loadProtoFile($"{Path.root}Res/SupplementalProto/Item/");
            sSetup = true;
        }

        public override void init()
        {
            EnsureSetup();
        }

        public override void run()
        {
            int passed = 0;
            int failed = 0;

            void RunCase(string name, Action test)
            {
                try
                {
                    test();
                    passed++;
                    Console.WriteLine($"[OK] {name}");
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"[ER] {name}");
                    Console.WriteLine($"     {ex.Message}");
                }
            }

            RunCase("SharedImmutable config load", TestSharedImmutableConfig);
            RunCase("SharedMutable config load", TestSharedMutableConfig);
            RunCase("UniqueMutable config load", TestUniqueMutableConfig);
            RunCase("SharedImmutable Share/New rules", TestSharedImmutableRules);
            RunCase("SharedMutable Share/New rules", TestSharedMutableRules);
            RunCase("UniqueMutable Share/New rules", TestUniqueMutableRules);
            RunCase("Entity component state isolation", TestEntityComponentIsolation);
            RunCase("Entity removal releases ProtoData reference", TestEntityRemovalRefCount);
            RunCase("ProtoInfoWrapper null equality is rejected", TestProtoInfoNullEquality);
            RunCase("Switch proto respects shared reference count", TestSwitchProtoRespectsRefCount);
            RunCase("Runtime proto serialization round-trip", TestSerializationRoundTrip);

            Console.WriteLine($"Summary: {passed} passed, {failed} failed");
            if (failed > 0)
            {
                throw new Exception($"Supplemental proto tests failed: {failed}");
            }
        }

        protected override void onClose()
        {
        }

        static SupplementalTestProtoData Create(int index, TezProtoObjectCreateMode mode)
        {
            return TezcatFramework.protoDB.createObjectData<SupplementalTestProtoData>(index, mode);
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        static void AssertThrows(Action action, string message)
        {
            try
            {
                action();
            }
            catch
            {
                return;
            }

            throw new Exception(message);
        }

        static void TestSharedImmutableConfig()
        {
            var proto = Create(0, TezProtoObjectCreateMode.Share);
            Assert(proto.protoInfo.sharedType == TezProtoDataSharedType.SharedImmutable,
                $"Expected SharedImmutable, got {proto.protoInfo.sharedType}");
        }

        static void TestSharedMutableConfig()
        {
            var proto = Create(1, TezProtoObjectCreateMode.Share);
            Assert(proto.protoInfo.sharedType == TezProtoDataSharedType.SharedMutable,
                $"Expected SharedMutable, got {proto.protoInfo.sharedType}");
        }

        static void TestUniqueMutableConfig()
        {
            var proto = Create(2, TezProtoObjectCreateMode.Share);
            Assert(proto.protoInfo.sharedType == TezProtoDataSharedType.UniqueMutable,
                $"Expected UniqueMutable, got {proto.protoInfo.sharedType}");
        }

        static void TestSharedImmutableRules()
        {
            var first = Create(0, TezProtoObjectCreateMode.Share);
            var second = Create(0, TezProtoObjectCreateMode.Share);
            Assert(ReferenceEquals(first, second), "Share should return the same SharedImmutable object");
            AssertThrows(() => first.createDataWhitMe(TezProtoObjectCreateMode.New),
                "SharedImmutable New should throw");
        }

        static void TestSharedMutableRules()
        {
            var first = Create(1, TezProtoObjectCreateMode.Share);
            var second = Create(1, TezProtoObjectCreateMode.Share);
            Assert(ReferenceEquals(first, second), "Share should initially return the same SharedMutable object");

            var runtime = first.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            Assert(!ReferenceEquals(runtime, first), "New should create a runtime object");
            Assert(runtime.baseValue == first.baseValue, "New should copy baseValue");
            Assert(runtime.protoInfo.itemID.RedefineID != 0, "New runtime proto should have RedefineID");
            Assert(!runtime.isTheSameProtoDataOf(first), "New runtime proto full ID should differ");
            Assert(runtime.isTheSameDataBaseIDOf(first), "New runtime proto DBID should match");

            runtime.baseValue = 999;
            Assert(first.baseValue == 20, "Modifying runtime data must not affect shared proto");
        }

        static void TestUniqueMutableRules()
        {
            var first = Create(2, TezProtoObjectCreateMode.Share);
            var second = Create(2, TezProtoObjectCreateMode.Share);
            Assert(!ReferenceEquals(first, second), "UniqueMutable Share should create distinct objects");
            Assert(first.protoInfo.itemID.RedefineID != 0 && second.protoInfo.itemID.RedefineID != 0,
                "UniqueMutable runtime objects should have RedefineID");
            Assert(!first.isTheSameProtoDataOf(second), "UniqueMutable objects should have distinct full IDs");

            var third = first.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            Assert(!ReferenceEquals(first, third), "UniqueMutable New should create another object");
            Assert(!first.isTheSameProtoDataOf(third), "UniqueMutable New full ID should differ");

            first.baseValue = 111;
            Assert(second.baseValue == 30, "Changing one UniqueMutable object must not affect another");
        }

        static void TestEntityComponentIsolation()
        {
            var shared = Create(1, TezProtoObjectCreateMode.Share);
            var runtime = shared.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            var entity1 = runtime.instantiateEntity();
            var entity2 = runtime.instantiateEntity();

            var component1 = TezWorld.instance.getComponent<ComPotion, HealthPotion>(entity1);
            var component2 = TezWorld.instance.getComponent<ComPotion, HealthPotion>(entity2);
            Assert(!ReferenceEquals(component1, component2), "Each entity should have its own runtime component");
            Assert(ReferenceEquals(component1.baseProtoData, runtime), "Shared runtime should reference same ProtoData");
            Assert(ReferenceEquals(component2.baseProtoData, runtime), "Shared runtime should reference same ProtoData");

            component1.value = 777;
            Assert(component2.value == 0, "Changing one component must not affect another");
            Assert(runtime.baseValue == shared.baseValue, "Changing component state must not change ProtoData");

            TezWorld.instance.removeEntity(entity1);
            TezWorld.instance.removeEntity(entity2);
        }

        static void TestEntityRemovalRefCount()
        {
            var shared = Create(1, TezProtoObjectCreateMode.Share);
            var runtime = shared.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            Assert(runtime.protoInfo.refCount == 0, "New runtime proto should start with refCount 0");

            var entity1 = runtime.instantiateEntity();
            var entity2 = runtime.instantiateEntity();
            Assert(runtime.protoInfo.refCount == 2, "Two components should retain ProtoData twice");

            TezWorld.instance.removeEntity(entity1);
            Assert(runtime.protoInfo.refCount == 1, "Removing first entity should release one reference");
            TezWorld.instance.removeEntity(entity2);
            Assert(ReferenceEquals(runtime.protoInfo, null),
                "Removing last entity should release and recycle the runtime proto metadata");
        }

        static void TestProtoInfoNullEquality()
        {
            TezProtoInfoWrapper left = null;
            TezProtoInfoWrapper right = null;
            AssertThrows(() => { _ = left == right; },
                "Null ProtoInfoWrapper comparison with == should be rejected");
            AssertThrows(() => { _ = left != right; },
                "Null ProtoInfoWrapper comparison with != should be rejected");
        }

        static void TestSwitchProtoRespectsRefCount()
        {
            var shared = Create(1, TezProtoObjectCreateMode.Share);
            var runtime1 = shared.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            var runtime2 = shared.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);

            var firstObject = new SupplementalTestRuntime();
            var secondObject = new SupplementalTestRuntime();
            firstObject.initProtoData(runtime1);
            firstObject.init();
            secondObject.initProtoData(runtime1);
            secondObject.init();
            Assert(runtime1.protoInfo.refCount == 2, "Two objects should hold two references to runtime1");

            firstObject.updateProtoData(runtime2);

            Assert(runtime1.protoInfo.refCount == 1,
                "Switching one holder should decrement refCount from 2 to 1");
            Assert(!ReferenceEquals(runtime1.protoInfo, null),
                "Old ProtoData metadata must stay alive while another holder still references it");
            Assert(ReferenceEquals(secondObject.baseProtoData, runtime1),
                "Second holder should still point to the old ProtoData");
            Assert(runtime1.baseValue == 20,
                "Old ProtoData payload should remain usable while another holder references it");

            secondObject.updateProtoData(runtime2);
            Assert(ReferenceEquals(runtime1.protoInfo, null),
                "The old ProtoData metadata should be recycled when refCount reaches zero");
        }

        static void TestSerializationRoundTrip()
        {
            var shared = Create(1, TezProtoObjectCreateMode.Share);
            var runtime = shared.createDataWhitMe<SupplementalTestProtoData>(TezProtoObjectCreateMode.New);
            runtime.baseValue = 123;

            string path = System.IO.Path.Combine(AppContext.BaseDirectory, "supplemental-save.json");
            var writer = new TezSaveController.Writer();
            writer.beginWriteObject(path);
            ((ITezSaver)runtime).serialize(writer);
            writer.endWriteObject();
            writer.close();

            var loaded = new SupplementalTestProtoData();
            var reader = new TezSaveController.Reader();
            reader.beginRead(path);
            ((ITezLoader)loaded).deserialize(reader);
            reader.endRead();
            reader.close();

            Assert(loaded.baseValue == 123, "Runtime proto baseValue should round-trip");
        }
    }
}
