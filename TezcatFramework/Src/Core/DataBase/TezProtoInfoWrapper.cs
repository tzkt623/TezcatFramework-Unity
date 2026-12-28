using System;
using tezcat.Framework.Utility;

namespace tezcat.Framework.Core
{
    public enum TezProtoDataSharedType
    {
        /// <summary>
        /// 共享可变
        /// </summary>
        SharedMutable = 0,
        /// <summary>
        /// 共享不可变
        /// </summary>
        SharedImmutable,
        /// <summary>
        /// 独占可变
        /// </summary>
        UniqueMutable
    }

    public static class TezProtoDataHelper
    {
        public static string getSharedTypeString(TezProtoDataSharedType sharedType)
        {
            switch (sharedType)
            {
                case TezProtoDataSharedType.SharedImmutable:
                    return "SharedImmutable";
                case TezProtoDataSharedType.SharedMutable:
                    return "SharedMutable";
                case TezProtoDataSharedType.UniqueMutable:
                    return "UniqueMutable";
            }

            throw new Exception();
        }

        public static TezProtoDataSharedType getSharedType(string sharedTypeString)
        {
            switch (sharedTypeString)
            {
                case "SharedImmutable":
                    return TezProtoDataSharedType.SharedImmutable;
                case "SharedMutable":
                    return TezProtoDataSharedType.SharedMutable;
                case "UniqueMutable":
                    return TezProtoDataSharedType.UniqueMutable;
            }

            throw new Exception();
        }
    }


    /// <summary>
    /// 
    /// 原型对象信息包装器
    /// 
    /// 用于记录物品原型的摘要数据信息
    /// 用于对象的生成,比较,分类等
    /// 并在各个原型对象之间共享数据
    /// 
    /// </summary>
    public class TezProtoInfoWrapper
        : ITezObjectPoolItem
        , ITezSerializable
        , IEquatable<TezProtoInfoWrapper>
    {
        /// <summary>
        /// ID元数据
        /// 用于在各个Info之间共享数据
        /// 是整个iteminfo的核心数据
        /// 
        /// 在复制和共享时,此数据不会被复制
        /// 只会增加引用计数
        /// 
        /// 在产生新物品时,此数据才会被复制作为新物品的元数据
        /// 
        /// 此数据的生命周期归持有它的对象管理
        /// 当最后一个使用此数据的对象销毁时,此数据销毁
        /// 因为ProtoDB中始终有一个原型数据
        /// 所以原型数据在运行时永远不会被销毁
        /// 
        /// </summary>
        class ProtoInfo
        {
            const int UNSTACKABLE = 1;
            const int STACK_COUNT_INIT = -1;

            public Action onClear = null;

            /// <summary>
            /// 物品ID
            /// </summary>
            public TezItemID itemID = new TezItemID();

            /// <summary>
            /// 引用数量
            /// 用于记录产生了多少个共享对象
            /// </summary>
            public int refCount = -1;

            /// <summary>
            /// 物品的名称ID
            /// 并不是真实名称,因为有本地化的原因
            /// </summary>
            public string NID = null;
            /// <summary>
            /// 可堆叠数量
            /// >1 : 可堆叠物品
            /// =1 : 不可堆叠物品
            /// -1 : 初始化
            /// </summary>
            public int maxStackCount = STACK_COUNT_INIT;
            /// <summary>
            /// 共享类型
            /// </summary>
            public TezProtoDataSharedType sharedType = TezProtoDataSharedType.SharedMutable;

            /// <summary>
            /// 从另一个元数据中复制数据
            /// </summary>
            public void redefineInfo(ProtoInfo other)
            {
                this.NID = other.NID;
                this.maxStackCount = other.maxStackCount;
                this.sharedType = other.sharedType;
                this.itemID = other.itemID;
                this.refCount = 0; //重定义时引用计数定位0,必须要加入具体对象后,才会增长
                itemID.generateID();
            }

            private void clear()
            {
                this.itemID.close();
                this.onClear?.Invoke();
                this.refCount = -1;
                this.maxStackCount = STACK_COUNT_INIT;
                this.NID = null;
            }

            public bool release()
            {
                if ((--this.refCount) == 0)
                {
                    this.refCount = -1;
                    this.clear();
                    return true;
                }

                return false;
            }
        }

        private ProtoInfo mMetaProtoInfo = null;

        /// <summary>
        /// 物品ID
        /// </summary>
        public TezReadOnlyItemID itemID => new TezReadOnlyItemID(mMetaProtoInfo.itemID);

        internal void setDBID(ushort type, ushort index)
        {
            mMetaProtoInfo.itemID.setDBID(type, index);
        }

        /// <summary>
        /// 物品的名称ID
        /// 并不是真实名称,因为有本地化的原因
        /// </summary>
        public string NID
        {
            get { return mMetaProtoInfo.NID; }
            set { mMetaProtoInfo.NID = value; }
        }

        /// <summary>
        /// 堆叠数量
        /// 为了匹配物品栏系统系统
        /// 0表示没有物品
        /// 1表示有1个物品
        /// 大于1表示有多个物品
        /// 
        /// >1 : 可堆叠物品
        /// =1 : 不可堆叠物品
        /// -1 : 初始化
        /// </summary>
        public int maxStackCount => mMetaProtoInfo.maxStackCount;

        /// <summary>
        /// 是否是可自定义对象
        /// 可自定义对象保存时必须保存全部数据
        /// 不可自定义对象保存时只需要保存ItemID和数量
        /// </summary>
        public TezProtoDataSharedType sharedType => mMetaProtoInfo.sharedType;

        /// <summary>
        /// 此对象是否有效
        /// 无效对象会被对象池回收
        /// </summary>
        public bool invalid => mMetaProtoInfo == null;

        /// <summary>
        /// 引用计数
        /// </summary>
        public int refCount => mMetaProtoInfo.refCount;

        ITezObjectPool ITezObjectPoolItem.objectPool { get; set; }

        /// <summary>
        /// 从数据库中加载物品元信息
        /// </summary>
        public void init(string NID, int maxStackCount, TezProtoDataSharedType sharedType, ushort TID, ushort UID, bool generateRuntimeID = false)
        {
            mMetaProtoInfo = new ProtoInfo()
            {
                refCount = 0,
                NID = NID,
                maxStackCount = maxStackCount,
                sharedType = sharedType
            };

            mMetaProtoInfo.itemID.setDBID(TID, UID);
            if (generateRuntimeID)
            {
                mMetaProtoInfo.itemID.generateID();
            }
        }

        /// <summary>
        /// 从另一个元数据中共享数据
        /// </summary>
        internal void sharedProtoInfoFrom(TezProtoInfoWrapper itemInfo)
        {
            mMetaProtoInfo?.release();
            mMetaProtoInfo = itemInfo.mMetaProtoInfo;
            mMetaProtoInfo.refCount++;
        }

        /// <summary>
        /// 重定义原型数据
        /// </summary>
        public void redefineProtoInfo()
        {
            var old_info = mMetaProtoInfo;
            mMetaProtoInfo = new ProtoInfo();
            //复制旧的元数据
            mMetaProtoInfo.redefineInfo(old_info);
            //清除旧的元数据
            old_info.release();
        }

        public void setOnClear(Action action)
        {
            mMetaProtoInfo.onClear = action;
        }

        internal void retain()
        {
            mMetaProtoInfo.refCount++;
        }

        public TezProtoInfoWrapper share()
        {
            mMetaProtoInfo.refCount++;
            return this;
        }

        public static bool isError(TezProtoInfoWrapper info)
        {
            return info.itemID.DBID == 0;
        }

        /// <summary>
        /// 如果是数据库物品
        /// 只需要保存数据库ID和数量,不需要保存具体数据
        /// 
        /// 如果是实时生成的新物品
        /// 需要保存所有数据
        /// </summary>
        public void serialize(TezSaveController.Writer writer)
        {
            writer.enterObject(TezBuildInName.SaveChunkName.ProtoInfo);

            writer.write(TezBuildInName.ProtoInfo.TID, TezItemID.Registry.getTypeName(this.itemID.TID));
            writer.write(TezBuildInName.ProtoInfo.IID, mMetaProtoInfo.itemID.IID);

            //如果是实时生成的新物品
            //需要保存所有数据
            if (mMetaProtoInfo.itemID.RedefineID > 0)
            {
                writer.write(TezBuildInName.ProtoInfo.Name, this.NID);
                writer.write(TezBuildInName.ProtoInfo.RDID, mMetaProtoInfo.itemID.RedefineID);
                writer.write(TezBuildInName.ProtoInfo.SharedType, TezProtoDataHelper.getSharedTypeString(this.sharedType));
                writer.write(TezBuildInName.ProtoInfo.MaxStackCount, this.maxStackCount);
            }

            writer.exitObject(TezBuildInName.SaveChunkName.ProtoInfo);
        }

        public void deserialize(TezSaveController.Reader reader)
        {
            //var CID = reader.readString(TezBuildInName.CID);

            reader.enterObject(TezBuildInName.SaveChunkName.ProtoInfo);

            //如果有值,说明是实时生成的物品
            bool is_run_time_generate = reader.tryRead(TezBuildInName.ProtoInfo.RDID, out int runtime_id);

            if (!reader.tryRead(TezBuildInName.ProtoInfo.MaxStackCount, out int max_stack_count))
            {
                max_stack_count = 1;
            }

            TezProtoDataSharedType shared_type = TezProtoDataSharedType.SharedMutable;
            if (reader.tryRead(TezBuildInName.ProtoInfo.SharedType, out string shared_type_string))
            {
                shared_type = TezProtoDataHelper.getSharedType(shared_type_string);
            }

            this.init(reader.readString(TezBuildInName.ProtoInfo.Name)
                , max_stack_count
                , shared_type
                , (ushort)TezcatFramework.protoDB.getTypeID(reader.readString(TezBuildInName.ProtoInfo.TID))
                , (ushort)reader.readInt(TezBuildInName.ProtoInfo.IID)
                , is_run_time_generate);

            reader.exitObject(TezBuildInName.SaveChunkName.ProtoInfo);
        }

        bool ITezObjectPoolItem.tryRecycleThis()
        {
            if (mMetaProtoInfo.release())
            {
                mMetaProtoInfo = null;
                return true;
            }

            return false;
        }

        void ITezObjectPoolItem.onDestroyThis()
        {

        }

        public bool Equals(TezProtoInfoWrapper other)
        {
            return itemID == other.itemID;
        }

        public override bool Equals(object obj)
        {
            return this.Equals((TezProtoInfoWrapper)obj);
        }

        public override int GetHashCode()
        {
            return mMetaProtoInfo.itemID.GetHashCode();
        }

        /// <summary>
        /// 比较两个Item的DBID是否一样
        /// </summary>
        public static bool operator ==(TezProtoInfoWrapper a, TezProtoInfoWrapper b)
        {
            return a.mMetaProtoInfo.itemID == b.mMetaProtoInfo.itemID;
        }

        /// <summary>
        /// 比较两个Item的DBID是否一样
        /// </summary>
        public static bool operator !=(TezProtoInfoWrapper a, TezProtoInfoWrapper b)
        {
            return a.mMetaProtoInfo.itemID != b.mMetaProtoInfo.itemID;
        }
    }
}
