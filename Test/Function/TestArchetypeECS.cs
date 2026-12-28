using tezcat.Framework.ArchetypeECS;
using tezcat.Framework.Core;
using tezcat.Framework.Game;
using tezcat.Framework.Utility;
using static tezcat.Framework.Test.MyCategory;

namespace tezcat.Framework.Test
{
    public static class ItemClassIndexConfig
    {
        public const int Ship = 0;
    }

    class Wall : TezGameObject
    {

    }
    #region Register


    abstract class ComOrgData : TezProtoObject, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComOrgData>.ID;
        public int entityID { get; set; }
    }

    abstract class ComPotionData : TezProtoObject, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComPotionData>.ID;
        public int entityID { get; set; }
    }

    abstract class ComPotion : TezProtoObject, TezWorld.IComponent
    {
        public enum PotionType
        {
            Health,
            Magic,
        }

        public int componentID => TezWorld.ComponentID<ComPotion>.ID;
        public int entityID { get; set; }


        public PotionType potionType;
        public int value;
    }

    #endregion

    #region ArchetypeMask
    /*
     * TezWorld.ArchetypeMaskID<ProtoObject,com1,com2,com3>
     */
    class EntityMaskID_Potion : TezWorld.ArchetypeMaskID<ComPotion> { }
    class EntityMaskID_Weapon : TezWorld.ArchetypeMaskID<ComWeapon> { }
    class EntityMaskID_Armor : TezWorld.ArchetypeMaskID<ComArmor> { }
    class EntityMaskID_Unit : TezWorld.ArchetypeMaskID<ComUnit> { }

    class EntityRegistry
    {
        public static void init()
        {
            TezWorld.instance.registerArchetype<EntityMaskID_Potion>();
            TezWorld.instance.registerArchetype<EntityMaskID_Weapon>();
            TezWorld.instance.registerArchetype<EntityMaskID_Armor>();
            TezWorld.instance.registerArchetype<EntityMaskID_Unit>();

            TezWorld.instance.buildingArchetypes();
        }
    }

    #endregion


    #region Useable
    class MagicPotionData : TezEntityProtoObjectData
    {
        public int magicAdd;

        protected override void onInit()
        {

        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new MagicPotionData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            MagicPotionData data = (MagicPotionData)other;
            this.magicAdd = data.magicAdd;
        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.magicAdd = reader.readInt("MagicAdd");
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Potion>(entity);
            //TezWorld.instance.initComponent<ComPotionData, MagicPotionData>(entity, this);
            var potion = TezWorld.instance.initComponent<ComPotion, MagicPotion>(entity);
            potion.initProtoData(this);
        }
    }

    class HealthPotionData : TezEntityProtoObjectData
    {
        public TezBonusModifier healthAdd { get; private set; } = new TezBonusModifier(MyDescriptorConfig.HumanProperty.HealthCapacity);

        protected override void onInit()
        {

        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new HealthPotionData();
        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.healthAdd.setValue(reader.readInt("HealthAdd"));
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            HealthPotionData data = (HealthPotionData)other;
            this.healthAdd.setValue(data.healthAdd.value);
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Potion>(entity);

            //TezWorld.instance.initComponent<ComPotionData, HealthPotionData>(entity, this);
            var obj = TezWorld.instance.initComponent<ComPotion, HealthPotion>(entity);
            obj.initProtoData(this);
        }
    }

    abstract class Useable : TezProtoObject
    {

    }

    abstract class Potion : Useable
    {

    }

    class MagicPotion : ComPotion
    {

    }

    class HealthPotion : ComPotion
    {

    }
    #endregion

    #region Equipment
    abstract class ComWeaponData : TezEntityProtoObjectData, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComWeaponData>.ID;
        public int entityID { get; set; }

        public int attack;

        protected override void onInit()
        {

        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.attack = reader.readInt("Attack");
        }


    }

    class GunData : ComWeaponData
    {
        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new GunData
            {
                attack = this.attack
            };
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            GunData otherData = (GunData)other;
            this.attack = otherData.attack;
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Weapon>(entity);
            var com = TezWorld.instance.initComponent<ComWeapon, Gun>(entity);
            com.initProtoData(this);
        }
    }

    class AxeData : ComWeaponData
    {
        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new AxeData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            AxeData data = (AxeData)other;
            data.attack = this.attack;
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Weapon>(entity);
            //TezWorld.instance.initComponent<ComWeaponData, AxeData>(entity, this);
            TezWorld.instance.initComponent<ComWeapon, Axe>(entity).initProtoData(this);
        }
    }

    class MissleData : ComWeaponData
    {
        public string name = null;
        public int step = 0;

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new MissleData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            MissleData data = (MissleData)other;
            this.step = 0;
            this.name = data.name;
            this.attack = data.attack;
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Weapon>(entity);
            //TezWorld.instance.initComponent<ComWeaponData, MissleData>(entity, this);
            var weapon = TezWorld.instance.initComponent<ComWeapon, Missle>(entity);
            weapon.initProtoData(this);
        }
    }

    abstract class Equipment : TezProtoObject
    {

    }

    abstract class ComWeapon : TezProtoObject, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComWeapon>.ID;
        public int entityID { get; set; }

        protected override void onClose()
        {
            base.onClose();
        }

        public virtual void update()
        {

        }
    }

    class Gun : ComWeapon
    {

    }

    [TezClassFactoryRegister(name = "Axe")]
    class Axe : ComWeapon
    {

    }

    class Missle : ComWeapon
    {
        public string name = null;
        public int step = 0;
        public TezLifeMonitor target = null;
        bool stop = false;

        public override void update()
        {
            if (stop)
            {
                return;
            }

            if (this.target == null)
            {
                this.findOtherTarget();
                return;
            }

            if (this.target.isValied)
            {
                this.moveToTarget();
            }
            else
            {
                this.target.close();
                this.target = null;
            }
        }

        public void setTarget(Ship ship)
        {
            this.target = new TezLifeMonitor();
            this.target.create(ship.lifeHolder);
        }

        private void moveToTarget()
        {
            Console.WriteLine($"{name}: Move To Target......");
            step--;
            if (step == 0)
            {
                var ship = this.target.getObject<Ship>();
                TezWorld.instance.getComponent<ComUnitData, ShipData>(ship.entityID).hull.value = 0;

                Console.WriteLine($"{name} hit target!!");
                this.target.close();
                this.target = null;
                this.stop = true;
            }
        }

        private void findOtherTarget()
        {
            Console.WriteLine($"{name}: Find Other Target......");
        }

        protected override void onClose()
        {
            this.target?.close();
        }
    }


    abstract class ComArmorData : TezEntityProtoObjectData, TezWorld.IComponent
    {
        public TezValueInt armorAdd { get; private set; } = new TezValueInt(MyDescriptorConfig.Modifier.ArmorAdd);

        public int componentID => TezWorld.ComponentID<ComArmorData>.ID;
        public int entityID { get; set; }

        protected override void onInit()
        {

        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.armorAdd.value = reader.readInt("ArmorAdd");
        }
    }

    abstract class ComArmor : TezProtoObject, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComArmor>.ID;
        public int entityID { get; set; }
    }

    class ArmorPlateData : ComArmorData
    {
        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new ArmorPlateData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            ArmorPlateData data = (ArmorPlateData)other;
            this.armorAdd.value = data.armorAdd.value;
        }


        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Armor>(entity);
            //TezWorld.instance.initComponent<ComArmorData, ArmorPlateData>(entity, this);
            TezWorld.instance.initComponent<ComArmor, ArmorPlate>(entity).initProtoData(this);
        }
    }

    class ArmorPlate : ComArmor
    {

    }

    class HelmetData : ComArmorData
    {
        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Armor>(entity);
            //TezWorld.instance.initComponent<ComArmorData, HelmetData>(entity, this);
            TezWorld.instance.initComponent<ComArmor, Helmet>(entity).initProtoData(this);
        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new HelmetData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            HelmetData data = (HelmetData)other;
            this.armorAdd.value = data.armorAdd.value;
        }
    }

    class BreastplateData : ComArmorData
    {
        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Armor>(entity);
            //TezWorld.instance.initComponent<ComArmorData, BreastplateData>(entity, this);
            TezWorld.instance.initComponent<ComArmor, Breastplate>(entity).initProtoData(this);
        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new BreastplateData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            BreastplateData data = (BreastplateData)other;
            this.armorAdd.value = data.armorAdd.value;
        }
    }

    class LegData : ComArmorData
    {
        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Armor>(entity);
            //TezWorld.instance.initComponent<ComArmorData, LegData>(entity, this);
            TezWorld.instance.initComponent<ComArmor, Leg>(entity).initProtoData(this);
        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new LegData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            LegData data = (LegData)other;
            this.armorAdd.value = data.armorAdd.value;
        }
    }

    [TezPrototypeRegister("Helmet", 3)]
    class Helmet : ComArmor
    {

    }

    [TezPrototypeRegister("Breastplate", 2)]
    class Breastplate : ComArmor
    {

    }

    [TezPrototypeRegister("Leg", 1)]
    class Leg : ComArmor
    {

    }
    #endregion

    #region Unit
    abstract class ComUnitData : TezEntityProtoObjectData, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComUnitData>.ID;
        public int entityID { get; set; }

        protected override void onInit()
        {

        }
    }

    class CharacterData : ComUnitData
    {
        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new CharacterData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {

        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {

        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Unit>(entity);
            //TezWorld.instance.initComponent<ComUnitData, CharacterData>(entity, this);
            TezWorld.instance.initComponent<ComUnit, Character>(entity).initProtoData(this);
        }
    }

    class ShipData : ComUnitData
    {
        public TezValueInt hull { get; private set; } = new TezValueInt(MyDescriptorConfig.ShipValue.Hull);
        public TezValueInt armor { get; private set; } = new TezValueInt(MyDescriptorConfig.ShipValue.Armor);
        public TezValueInt shield { get; private set; } = new TezValueInt(MyDescriptorConfig.ShipValue.Shield);
        public TezValueInt power { get; private set; } = new TezValueInt(MyDescriptorConfig.ShipValue.Power);

        public TezBonusInt hullCapacity { get; private set; } = new TezBonusInt(new TezBonusModifierContainer(), MyDescriptorConfig.ShipPorperty.HullCapacity);
        public TezBonusInt armorCapacity { get; private set; } = new TezBonusInt(new TezBonusModifierContainer(), MyDescriptorConfig.ShipPorperty.ArmorCapacity);
        public TezBonusInt shieldCapacity { get; private set; } = new TezBonusInt(new TezBonusModifierContainer(), MyDescriptorConfig.ShipPorperty.ShieldCapacity);
        public TezBonusInt powerCapacity { get; private set; } = new TezBonusInt(new TezBonusModifierContainer(), MyDescriptorConfig.ShipPorperty.PowerCapacity);

        protected override void onClose()
        {
            this.hull.close();
            this.armor.close();
            this.shield.close();
            this.power.close();

            this.hullCapacity.close();
            this.armorCapacity.close();
            this.shieldCapacity.close();
            this.powerCapacity.close();

            this.hull = null;
            this.armor = null;
            this.shield = null;
            this.power = null;

            this.hullCapacity = null;
            this.armorCapacity = null;
            this.shieldCapacity = null;
            this.powerCapacity = null;

            base.onClose();
        }

        protected override TezProtoObjectData beginNewObject_JustNewProtoData()
        {
            return new ShipData();
        }

        protected override void endNewObject_CopyDataFrom(TezProtoObjectData other)
        {
            ShipData data = (ShipData)other;
            this.hull.value = data.hull.value;
            this.armor.value = data.armor.value;
            this.shield.value = data.shield.value;
            this.power.value = data.power.value;
            this.hullCapacity.baseValue = data.hullCapacity.baseValue;
            this.armorCapacity.baseValue = data.armorCapacity.baseValue;
            this.shieldCapacity.baseValue = data.shieldCapacity.baseValue;
            this.powerCapacity.baseValue = data.powerCapacity.baseValue;
        }

        protected override void onDeserialize(TezSaveController.Reader reader)
        {
            this.hullCapacity.baseValue = reader.readInt(MyDescriptorConfig.ShipPorperty.HullCapacity.name);
            this.armorCapacity.baseValue = reader.readInt(MyDescriptorConfig.ShipPorperty.ArmorCapacity.name);
            this.shieldCapacity.baseValue = reader.readInt(MyDescriptorConfig.ShipPorperty.ShieldCapacity.name);
            this.powerCapacity.baseValue = reader.readInt(MyDescriptorConfig.ShipPorperty.PowerCapacity.name);
        }

        protected override void onCreateEntity(ref TezWorld.Entity entity)
        {
            TezWorld.instance.setEntityType<EntityMaskID_Unit>(entity);
            //var data = TezWorld.instance.initComponent<ComUnitData, ShipData>(entity, this);
            var ship = TezWorld.instance.initComponent<ComUnit, Ship>(entity);
            ship.initProtoData(this);
        }

    }

    abstract class ComUnit : TezProtoObject, TezWorld.IComponent
    {
        public int componentID => TezWorld.ComponentID<ComUnit>.ID;
        public int entityID { get; set; }

        public virtual void update() { }
    }

    class Character : ComUnit
    {

    }

    [TezPrototypeRegister("Ship", ItemClassIndexConfig.Ship)]
    class Ship
        : ComUnit
        , ITezBonusSystemHolder
    {
        //Life
        public TezLifeHolder lifeHolder { get; } = new TezLifeHolder();

        //Property
        TezValueArray mValueArray = new TezValueArray();
        public TezValueArray valueArray => mValueArray;

        //Bonusable
        TezBonusValueSystem mBonusSystem = new TezBonusValueSystem();
        public TezBonusValueSystem bonusSystem => mBonusSystem;

        public ShipData shipData => (ShipData)this.baseProtoData;

        public Ship()
        {
            this.lifeHolder.create(this);
            //default value
            //             this.shipData.hullCapacity.baseValue = 5;
            //             this.shipData.armorCapacity.baseValue = 34;
            //             this.shipData.shieldCapacity.baseValue = 8;
            //             this.shipData.powerCapacity.baseValue = 50;
        }

        protected override void onInit()
        {
            base.onInit();
            this.initBonusSystem();
            this.initValue();
            this.setValue();
        }

        private void initValue()
        {
            mValueArray.init(MyDescriptorConfig.TypeID.ShipValue);
            mValueArray.set(this.shipData.hull);
            mValueArray.set(this.shipData.armor);
            mValueArray.set(this.shipData.shield);
            mValueArray.set(this.shipData.power);
        }

        public void initBonusSystem()
        {
            mBonusSystem.init();
            mBonusSystem.register(this.shipData.hullCapacity);
            mBonusSystem.register(this.shipData.armorCapacity);
            mBonusSystem.register(this.shipData.shieldCapacity);
            mBonusSystem.register(this.shipData.powerCapacity);
        }

        private void setValue()
        {
            this.shipData.hull.innerValue = this.shipData.hullCapacity.value;
            this.shipData.armor.innerValue = this.shipData.armorCapacity.value;
            this.shipData.shield.innerValue = this.shipData.shieldCapacity.value;
            this.shipData.power.innerValue = this.shipData.powerCapacity.value;
        }

        public override void update()
        {
            if (this.lifeHolder.isValied)
            {
                if (this.shipData.hull.value == 0)
                {
                    Console.WriteLine("Ship Dead");
                    this.lifeHolder.setInvalid();
                }
            }
        }

        protected override void onClose()
        {
            base.onClose();
            mBonusSystem.close();
            mValueArray.close();
            this.lifeHolder.close();

            mBonusSystem = null;
            mValueArray = null;
        }

        //         protected override TezProtoObjectData createProtoData()
        //         {
        //             return new ShipData();
        //         }
    }
    #endregion

    class TestArchetypeECS : TezBaseTest
    {
        public TestArchetypeECS() : base("ArchetypeECS")
        {

        }

        public override void init()
        {

        }

        public override void run()
        {
            List<string> checkstring = new List<string>();
            Console.WriteLine("Create HealthPotion Potion1 From ProtoDB");
            //从数据库原型中生成一个运行时原型
            var d_potion1 = TezcatFramework.protoDB.createObjectData<HealthPotionData>(0, TezProtoObjectCreateMode.New);
            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion1.protoInfo.refCount.ToString());
            }, "0");
            //用此原型建立一个entity
            var e_potion1 = d_potion1.instantiateEntity();
            TezWorld.instance.getComponent<ComPotion, HealthPotion>(e_potion1).init();

            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion1.protoInfo.refCount.ToString());
            }, "1");
            Console.WriteLine($"Potion1: {d_potion1.protoInfo.NID}, HealthAdd: {d_potion1.healthAdd.value}");
            Console.WriteLine("CopyCreate HealthPotion Potion1_1 From Potion1");
            var d_potion1_1 = d_potion1.createDataWhitMe<HealthPotionData>(TezProtoObjectCreateMode.Share);
            var e_potion1_1 = d_potion1_1.instantiateEntity();
            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion1.protoInfo.refCount.ToString());
            }, "2");
            Console.WriteLine($"Potion1_1: {d_potion1_1.protoInfo.NID}, HealthAdd: {d_potion1_1.healthAdd.value}");
            Console.WriteLine();

            //Console.WriteLine($"d_potion1 == d_potion1_1 : {d_potion1 == d_potion1_1}");
            check($"d_potion1 == d_potion1_1 : ", (list) =>
            {
                list.Add((d_potion1 == d_potion1_1).ToString());
            }, "true");
            //Console.WriteLine($"d_potion1.isTheSameProtoDataOf(d_potion1_1) : {d_potion1.isTheSameProtoDataOf(d_potion1_1)}");
            check($"d_potion1.isTheSameProtoDataOf(d_potion1_1) : ", (list) =>
            {
                list.Add(d_potion1.isTheSameProtoDataOf(d_potion1_1).ToString());
            }, "true");
            //Console.WriteLine($"d_potion1.isTheSameDataBaseIDOf(d_potion1_1) : {d_potion1.isTheSameDataBaseIDOf(d_potion1_1)}");
            check($"d_potion1.isTheSameDataBaseIDOf(d_potion1_1) : ", (list) =>
            {
                list.Add(d_potion1.isTheSameDataBaseIDOf(d_potion1_1).ToString());
            }, "true");
            //Console.WriteLine($"e_potion1 == e_potion1_1 : {e_potion1 == e_potion1_1}");
            check($"e_potion1 == e_potion1_1 : ", (list) =>
            {
                list.Add((e_potion1 == e_potion1_1).ToString());
            }, "false");
            Console.WriteLine();

            Console.WriteLine("NewCreate HealthPotion Potion2 From Potion1");
            //新的protodata
            var d_potion2 = d_potion1.createDataWhitMe<HealthPotionData>(TezProtoObjectCreateMode.New);
            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion1.protoInfo.refCount.ToString());
            }, "2");
            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion2.protoInfo.refCount.ToString());
            }, "0");
            var e_potion2 = d_potion2.instantiateEntity();
            check("ProtoDataRefCount: ", (list) =>
            {
                list.Add(d_potion2.protoInfo.refCount.ToString());
            }, "1");

            //             Console.WriteLine($"d_potion2.isTheSameProtoDataOf(d_potion1) : {d_potion2.isTheSameProtoDataOf(d_potion1)}");
            //             Console.WriteLine($"d_potion2.isTheSameDataBaseIDOf(d_potion1) : {d_potion2.isTheSameDataBaseIDOf(d_potion1)}");
            //             Console.WriteLine($"d_potion2.isTheSameProtoDataOf(d_potion2) : {d_potion2.isTheSameProtoDataOf(d_potion1_1)}");
            //             Console.WriteLine($"d_potion2.isTheSameDataBaseIDOf(d_potion2) : {d_potion2.isTheSameDataBaseIDOf(d_potion1_1)}");
            check($"d_potion2.isTheSameProtoDataOf(d_potion1) : ", (list) =>
            {
                list.Add(d_potion2.isTheSameProtoDataOf(d_potion1).ToString());
            }, "false");
            check($"d_potion2.isTheSameDataBaseIDOf(d_potion1) : ", (list) =>
            {
                list.Add(d_potion2.isTheSameDataBaseIDOf(d_potion1).ToString());
            }, "true");
            check($"d_potion2.isTheSameProtoDataOf(d_potion1_1) : ", (list) =>
            {
                list.Add(d_potion2.isTheSameProtoDataOf(d_potion1_1).ToString());
            }, "false");
            check($"d_potion2.isTheSameDataBaseIDOf(d_potion1_1) : ", (list) =>
            {
                list.Add(d_potion2.isTheSameDataBaseIDOf(d_potion1_1).ToString());
            }, "true");
            Console.WriteLine();

            TezWorld.instance.removeEntity(e_potion1);
            TezWorld.instance.removeEntity(e_potion1_1);
            TezWorld.instance.removeEntity(e_potion2);

            Console.WriteLine();
            Console.WriteLine("Create Breastplate From ProtoDB");

            var d_armor1 = TezcatFramework.protoDB.createObjectData<BreastplateData>(0, TezProtoObjectCreateMode.New);
            var e_armor1 = d_armor1.instantiateEntity();

            Console.WriteLine();
            Console.WriteLine($"Armor: {d_armor1.protoInfo.NID}, Armor: {d_armor1.armorAdd}");

            TezWorld.instance.removeEntity(e_armor1);

            var wall = new Wall();
            wall.close();
        }

        protected override void onClose()
        {

        }
    }
}