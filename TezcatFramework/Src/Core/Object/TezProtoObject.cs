using System.Collections.Generic;
using tezcat.Framework.ArchetypeECS;

namespace tezcat.Framework.Core
{
    public class TezProtoObjectHelper
    {
        public TezWorld.Entity createEntity(TezProtoObjectData data)
        {
            var entity = TezWorld.instance.createEntity();
            return entity;
        }
    }

    /// <summary>
    /// 游戏原型对象
    /// 
    /// 用于管理原型数据 以及利用原型生成游戏对象
    /// 既然是原型对象,就说明此对象必然由某个原型生成
    /// 而不会凭空生成
    /// </summary>
    public abstract class TezProtoObject
        : TezGameObject
        , ITezProtoObject
    {
        static Queue<uint> sFreeIDs = new Queue<uint>();
        static uint sUIDGenerator = 1;

        private readonly uint mProtoObjectUID = 0;
        public uint protoObjectUID => mProtoObjectUID;
        public bool isProtoObjectValid => mProtoObjectUID > 0;

        TezProtoObjectData mProtoData = null;
        public TezProtoObjectData baseProtoData => mProtoData;
        public TezProtoInfoWrapper protoInfo => mProtoData.protoInfo;

        public TezProtoObject()
        {
            if(sFreeIDs.Count > 0)
            {
                mProtoObjectUID = sFreeIDs.Dequeue();
            }
            else
            {
                mProtoObjectUID = sUIDGenerator++;
            }
        }

        //读取原型数据到对象中
        public void initProtoData(TezProtoObjectData data)
        {
            //this.onSetProtoData(data);
            mProtoData = data;
            mProtoData.retain();
            this.onInitProtoData();
        }

        public void updateProtoData(TezProtoObjectData data)
        {
            mProtoData?.close();
            mProtoData = data;
            mProtoData.retain();
        }

        //protected abstract void onSetProtoData(TezProtoObjectData data);
        protected virtual void onInitProtoData() { }

        protected override void onClose()
        {
            base.onClose();
            sFreeIDs.Enqueue(mProtoObjectUID);
            this.baseProtoData.close();
        }

        /// <summary>
        /// 同一个原型对象
        /// </summary>
        public bool isTheSameProtoObjectOf(ITezProtoObject other)
        {
            return mProtoObjectUID == other.protoObjectUID;
        }

        /// <summary>
        /// 同一个原型数据
        /// </summary>
        public bool isTheSameProtoDataOf(ITezProtoObject other)
        {
            return this.baseProtoData.protoInfo.itemID == other.baseProtoData.protoInfo.itemID;
        }
    }
}